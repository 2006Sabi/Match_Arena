using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;

namespace MatchArenaApp.Dao;

/// <summary>Thread-safe in-memory store used by the console demo and simulations.</summary>
public sealed class InMemoryMatchArenaDao : IMatchArenaDao
{
    private readonly ConcurrentDictionary<int, Player> _players = new();
    private readonly ConcurrentDictionary<int, bool> _banned = new();
    private readonly ConcurrentDictionary<int, DateTime?> _banExpiry = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<MatchmakingQueue>> _queues = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, MatchFormation> _matches = new();
    private readonly ConcurrentDictionary<int, MatchResult> _results = new();
    private long _queueId;
    private int _matchId;

    public void AddPlayer(Player player)
        => _players[player.PlayerId] = player;

    public Task<Player?> GetPlayerByIdAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_players.GetValueOrDefault(id));

    public Task<bool> IsPlayerBannedAsync(int id, CancellationToken ct = default)
        => Task.FromResult(
            _banned.GetValueOrDefault(id)
            && (!_banExpiry.TryGetValue(id, out DateTime? expires) || expires is null || expires > DateTime.UtcNow));

    public void SetBanned(int id, bool value)
    {
        _banned[id] = value;
        if (!value)
        {
            _banExpiry.TryRemove(id, out _);
        }
    }

    public Task<bool> IsPlayerQueuedAsync(int id, CancellationToken ct = default)
        => Task.FromResult(QueueEntries.Any(q => q.PlayerId == id && q.Status == "Waiting"));

    public Task AddToQueueAsync(int id, string region, string gameMode, CancellationToken ct = default)
    {
        Player player = _players.GetValueOrDefault(id)
            ?? throw new KeyNotFoundException($"Player with ID {id} was not found.");

        var entry = new MatchmakingQueue(
            Interlocked.Increment(ref _queueId),
            id,
            region,
            player.Rating,
            DateTime.UtcNow,
            "Waiting",
            null);

        _queues.GetOrAdd(region, _ => new ConcurrentQueue<MatchmakingQueue>()).Enqueue(entry);
        return Task.CompletedTask;
    }

    public Task RemoveFromQueueAsync(int id, CancellationToken ct = default)
    {
        foreach (ConcurrentQueue<MatchmakingQueue> queue in _queues.Values.ToArray())
        {
            foreach (MatchmakingQueue entry in queue.Where(x => x.PlayerId == id && x.Status == "Waiting"))
            {
                entry.MarkDequeued();
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MatchmakingQueue>> GetQueueAsync(string region, string gameMode, CancellationToken ct = default)
    {
        MatchmakingQueue[] result = QueueEntries
            .Where(q => q.Region.Equals(region, StringComparison.OrdinalIgnoreCase) && q.Status == "Waiting")
            .OrderBy(q => q.JoinedAt)
            .ToArray();

        return Task.FromResult<IReadOnlyList<MatchmakingQueue>>(result);
    }

    public Task SaveMatchFormationAsync(MatchFormation formation, CancellationToken ct = default)
    {
        _matches[formation.MatchId] = formation;

        foreach (MatchParticipant participant in formation.Participants)
        {
            foreach (MatchmakingQueue entry in QueueEntries.Where(q => q.PlayerId == participant.PlayerId && q.Status == "Waiting"))
            {
                entry.MarkMatched(formation.MatchId);
            }
        }

        return Task.CompletedTask;
    }

    public Task<bool> MatchExistsAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_matches.ContainsKey(id));

    public Task<bool> ResultExistsAsync(int id, CancellationToken ct = default)
        => Task.FromResult(_results.ContainsKey(id));

    public Task SaveResultAndRatingsAsync(
        int id,
        MatchResult result,
        IReadOnlyDictionary<int, int> ratings,
        CancellationToken ct = default)
    {
        _results[id] = result;

        foreach (KeyValuePair<int, int> pair in ratings)
        {
            if (_players.TryGetValue(pair.Key, out Player? player))
            {
                player.UpdateRating(pair.Value);
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(
        string? region,
        int count,
        CancellationToken ct = default)
    {
        LeaderboardEntry[] result = _players.Values
            .Where(p => region is null || p.Region.Equals(region, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.PlayerId)
            .Take(count)
            .Select((p, i) => new LeaderboardEntry(i + 1, p.PlayerId, p.Region, p.Rating, DateTime.UtcNow))
            .ToArray();

        return Task.FromResult<IReadOnlyList<LeaderboardEntry>>(result);
    }

    public Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken ct = default)
    {
        if (!_players.TryGetValue(playerId, out Player? player))
        {
            throw new KeyNotFoundException($"Player with ID {playerId} was not found.");
        }

        if (!_matches.TryGetValue(matchId, out MatchFormation? match))
        {
            throw new KeyNotFoundException($"Match {matchId} was not found.");
        }

        if (!_results.TryGetValue(matchId, out MatchResult? result))
        {
            throw new InvalidOperationException("The match result must be submitted before ratings are updated.");
        }

        MatchParticipant participant = match.Participants.FirstOrDefault(p => p.PlayerId == playerId)
            ?? throw new InvalidOperationException("Player did not participate in this match.");

        int delta = participant.TeamNumber == result.WinningTeam ? 16 : -16;
        int updated = Math.Clamp(player.Rating + delta, 0, 5000);
        player.UpdateRating(updated);

        return Task.FromResult(updated);
    }

    public Task SetPlayerBanAsync(int playerId, DateTime? expiresAt, string reason, CancellationToken ct = default)
    {
        if (!_players.TryGetValue(playerId, out Player? player))
        {
            throw new KeyNotFoundException($"Player with ID {playerId} was not found.");
        }

        _banned[playerId] = true;
        _banExpiry[playerId] = expiresAt;
        player.ChangeStatus("Banned");

        return Task.CompletedTask;
    }

    public Task ClearPlayerBanAsync(int playerId, CancellationToken ct = default)
    {
        if (!_players.TryGetValue(playerId, out Player? player))
        {
            throw new KeyNotFoundException($"Player with ID {playerId} was not found.");
        }

        _banned[playerId] = false;
        _banExpiry.TryRemove(playerId, out _);
        player.ChangeStatus("Active");

        return Task.CompletedTask;
    }

    public int NextMatchId()
        => Interlocked.Increment(ref _matchId);

    public IReadOnlyCollection<Player> Players
        => _players.Values.ToArray();

    public IReadOnlyCollection<MatchmakingQueue> QueueEntries
        => _queues.Values.ToArray().SelectMany(x => x.ToArray()).ToArray();

    public IReadOnlyCollection<MatchFormation> Matches
        => _matches.Values.ToArray();

    public IReadOnlyCollection<MatchResult> Results
        => _results.Values.ToArray();

    private string TeamNames(MatchFormation match, byte teamNumber)
        => string.Join(", ", match.Participants
            .Where(participant => participant.TeamNumber == teamNumber)
            .Select(participant => _players.GetValueOrDefault(participant.PlayerId)?.Username
                ?? $"Player#{participant.PlayerId}"));

    public DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null)
    {
        if (page < 1 || pageSize < 1) throw new ArgumentOutOfRangeException(nameof(page));
        IEnumerable<DataRow> rows = entity switch
        {
            BrowseEntity.Player => Players.OrderBy(x => x.PlayerId).Select(x => new DataRow(x.PlayerId.ToString(), new Dictionary<string, string> { ["PlayerId"] = x.PlayerId.ToString(), ["Username"] = x.Username, ["Region"] = x.Region, ["SkillRating"] = x.Rating.ToString(), ["Status"] = x.Status, ["CreatedAt"] = x.CreatedAt.ToString("O") }, false)),
            BrowseEntity.MatchmakingQueue => QueueEntries.OrderBy(x => x.QueueEntryId).Select(x => new DataRow(x.QueueEntryId.ToString(), new Dictionary<string, string> { ["QueueEntryId"] = x.QueueEntryId.ToString(), ["PlayerId"] = x.PlayerId.ToString(), ["Region"] = x.Region, ["RatingAtJoin"] = x.RatingAtJoin.ToString(), ["JoinedAt"] = x.JoinedAt.ToString("O"), ["Status"] = x.Status, ["MatchId"] = x.MatchId?.ToString() ?? "NULL" }, true)),
            BrowseEntity.Matche => Matches.OrderBy(x => x.MatchId).Select(x => new DataRow(x.MatchId.ToString(), new Dictionary<string, string> { ["MatchId"] = x.MatchId.ToString(), ["Region"] = x.Region, ["Status"] = Results.Any(r => r.MatchId == x.MatchId) ? "Completed" : "Formed", ["Team 1"] = TeamNames(x, 1), ["Team 2"] = TeamNames(x, 2), ["FormedAt"] = x.FormedAt.ToString("O") }, true)),
            BrowseEntity.MatchParticipant => Matches.SelectMany(x => x.Participants).OrderBy(x => x.MatchParticipantId).Select(x => new DataRow(x.MatchParticipantId.ToString(), new Dictionary<string, string> { ["MatchParticipantId"] = x.MatchParticipantId.ToString(), ["MatchId"] = x.MatchId.ToString(), ["PlayerId"] = x.PlayerId.ToString(), ["TeamNumber"] = x.TeamNumber.ToString(), ["RatingAtMatch"] = x.RatingAtMatch.ToString(), ["JoinedAt"] = x.JoinedAt.ToString("O") }, true)),
            BrowseEntity.MatchResult => Results.OrderBy(x => x.MatchResultId).Select(x => new DataRow(x.MatchResultId.ToString(), new Dictionary<string, string> { ["MatchResultId"] = x.MatchResultId.ToString(), ["MatchId"] = x.MatchId.ToString(), ["WinningTeam"] = x.WinningTeam.ToString(), ["RecordedAt"] = x.RecordedAt.ToString("O") }, true)),
            BrowseEntity.LeaderboardEntry => Players.OrderByDescending(x => x.Rating).ThenBy(x => x.PlayerId).Select((x, i) => new DataRow((i + 1).ToString(), new Dictionary<string, string> { ["LeaderboardEntryId"] = (i + 1).ToString(), ["PlayerId"] = x.PlayerId.ToString(), ["Region"] = x.Region, ["Rating"] = x.Rating.ToString() }, true)),
            _ => Array.Empty<DataRow>()
        };
        if (!string.IsNullOrWhiteSpace(search)) rows = rows.Where(x => x.Values.Values.Any(v => v.Contains(search, StringComparison.OrdinalIgnoreCase)));
        DataRow[] all = rows.ToArray();
        return new DataPage(all.Skip((page - 1) * pageSize).Take(pageSize).ToArray(), all.Length, page, pageSize);
    }
}
