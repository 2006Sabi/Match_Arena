using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Exceptions;
using MatchArenaApp.Services.Analytics;

namespace MatchArenaApp.Services;

/// <summary>In-memory implementation used for local runs and load simulations.</summary>
public class InMemoryMatchArenaService : IMatchArenaService
{
    private readonly InMemoryMatchArenaDao _dao;
    private readonly Dictionary<string, object> _regionLocks = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _locksGate = new();
    private readonly Dictionary<int, (DateTime? Until, string Reason)> _bans = new();

    public InMemoryMatchArenaService()
        : this(new InMemoryMatchArenaDao())
    {
    }

    public InMemoryMatchArenaService(InMemoryMatchArenaDao dao)
    {
        _dao = dao ?? throw new ArgumentNullException(nameof(dao));
    }

    public InMemoryMatchArenaDao Dao => _dao;

    public void AddPlayer(Player player)
        => _dao.AddPlayer(player);

    public long EnqueuePlayer(int playerId, string region)
    {
        Player player = _dao.GetPlayerByIdAsync(playerId).Result
            ?? throw new PlayerNotFoundException(playerId);

        if (_bans.TryGetValue(playerId, out (DateTime? Until, string Reason) ban)
            && (ban.Until is null || ban.Until > DateTime.UtcNow))
        {
            throw new PlayerBannedException(playerId);
        }

        if (_dao.IsPlayerQueuedAsync(playerId).Result)
        {
            throw new InvalidOperationException("Player is already queued.");
        }

        _dao.AddToQueueAsync(playerId, region, "Default").GetAwaiter().GetResult();
        player.ChangeStatus("Queued");

        return _dao.QueueEntries
            .OrderByDescending(q => q.QueueEntryId)
            .First(q => q.PlayerId == playerId)
            .QueueEntryId;
    }

    public void DequeuePlayer(long queueId)
    {
        MatchmakingQueue entry = _dao.QueueEntries
            .FirstOrDefault(x => x.QueueEntryId == queueId && x.Status == "Waiting")
            ?? throw new KeyNotFoundException("Queue entry was not found.");

        entry.MarkDequeued();

        if (_dao.GetPlayerByIdAsync(entry.PlayerId).Result is { } player)
        {
            player.ChangeStatus("Active");
        }
    }

    public MatchFormation? FormMatch(string region, MatchmakingStrategy strategy)
    {
        object gate;
        lock (_locksGate)
        {
            if (!_regionLocks.TryGetValue(region, out gate!))
            {
                _regionLocks[region] = gate = new object();
            }
        }

        lock (gate)
        {
            IReadOnlyList<MatchmakingQueue> queued = _dao.GetQueueAsync(region, "Default").Result;
            var chosen = new List<MatchmakingQueue>();

            for (int i = 0; i < queued.Count && chosen.Count < 8; i++)
            {
                MatchmakingQueue candidate = queued[i];
                MatchmakingQueue[] trial = chosen.Append(candidate).ToArray();
                TimeSpan age = DateTime.UtcNow - trial.Min(x => x.JoinedAt);

                if (trial.Length == 1 || strategy.CanMatch(trial.Select(x => x.RatingAtJoin).ToArray(), age))
                {
                    chosen.Add(candidate);
                }
            }

            if (chosen.Count < 2 || chosen.Count % 2 != 0)
            {
                return null;
            }

            int matchId = _dao.NextMatchId();
            DateTime formedAt = DateTime.UtcNow;
            MatchmakingQueue[] ordered = chosen.OrderBy(x => x.RatingAtJoin).ToArray();

            MatchParticipant[] participants = ordered
                .Select((q, i) => new MatchParticipant(
                    i + 1,
                    matchId,
                    q.PlayerId,
                    (byte)(i % 2 + 1),
                    q.RatingAtJoin,
                    formedAt))
                .ToArray();

            var formation = new MatchFormation(matchId, region, formedAt, participants);
            _dao.SaveMatchFormationAsync(formation).GetAwaiter().GetResult();

            foreach (MatchParticipant participant in participants)
            {
                if (_dao.GetPlayerByIdAsync(participant.PlayerId).Result is { } player)
                {
                    player.ChangeStatus("InMatch");
                }
            }

            return formation;
        }
    }

    public void SubmitMatchResult(int matchId, int winningTeam)
    {
        if (!_dao.MatchExistsAsync(matchId).Result)
        {
            throw new KeyNotFoundException($"Match {matchId} was not found.");
        }

        if (_dao.ResultExistsAsync(matchId).Result)
        {
            throw new InvalidOperationException("A result has already been submitted.");
        }

        _dao.SaveResultAndRatingsAsync(
                matchId,
                new MatchResult(matchId, matchId, (byte)winningTeam, DateTime.UtcNow),
                new Dictionary<int, int>())
            .GetAwaiter()
            .GetResult();
    }

    public int UpdateRating(int playerId, int matchId)
        => _dao.UpdateRatingAsync(playerId, matchId).GetAwaiter().GetResult();

    public IReadOnlyList<LeaderboardEntry> GetLeaderboardSnapshot(string region, int count)
        => _dao.GetTopPlayersAsync(region, count).Result;

    public void BanPlayer(int playerId, TimeSpan duration, string reason)
    {
        Player player = _dao.GetPlayerByIdAsync(playerId).Result
            ?? throw new PlayerNotFoundException(playerId);

        DateTime? until = duration == Timeout.InfiniteTimeSpan ? null : DateTime.UtcNow.Add(duration);
        _bans[playerId] = (until, reason);
        _dao.SetBanned(playerId, true);
        player.ChangeStatus("Banned");
    }

    public void UnbanPlayer(int playerId)
    {
        Player player = _dao.GetPlayerByIdAsync(playerId).Result
            ?? throw new PlayerNotFoundException(playerId);

        _bans.Remove(playerId);
        _dao.SetBanned(playerId, false);
        player.ChangeStatus("Active");
    }

    public IReadOnlyDictionary<string, int> GetQueueDepthByRegion()
        => QueueAnalytics.GetQueueDepthByRegion(_dao.QueueEntries);

    public IReadOnlyList<QueueRegionAnalytics> GetQueueAnalytics()
        => _dao.QueueEntries
            .Where(q => q.Status == "Waiting")
            .GroupBy(q => q.Region, StringComparer.OrdinalIgnoreCase)
            .Select(g => new QueueRegionAnalytics(
                g.Key,
                TimeSpan.FromTicks((long)g.Average(q => (DateTime.UtcNow - q.JoinedAt).Ticks))))
            .ToArray();

    public int GetMatchesFormedLastMinute()
        => _dao.Matches.Count(m => m.FormedAt >= DateTime.UtcNow.AddMinutes(-1));

    public IReadOnlyList<Player> GetPlayersByStatus(string status)
        => QueueAnalytics.GetPlayersByStatus(_dao.Players, status);

    public IReadOnlyList<MatchmakingQueue> GetLongWaitingPlayers(DateTime now, TimeSpan threshold)
        => QueueAnalytics.GetLongWaitingPlayers(_dao.QueueEntries, now, threshold);

    public IReadOnlyList<Player> GetTopPlayers(int topN)
        => QueueAnalytics.GetTopPlayers(_dao.Players, topN);

    public DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null)
    {
        DataPage result = _dao.Browse(entity, page, pageSize, search);
        if (entity != BrowseEntity.Player) return result;
        DataRow[] rows = result.Rows.Select(row =>
        {
            int id = int.Parse(row.Key);
            _bans.TryGetValue(id, out var ban);
            var values = new Dictionary<string, string>(row.Values)
            {
                ["BanExpiresAt"] = ban.Until?.ToString("O") ?? "NULL",
                ["BanReason"] = ban.Reason ?? "NULL"
            };
            return new DataRow(row.Key, values, row.ViewOnly);
        }).ToArray();
        return result with { Rows = rows };
    }

    public IReadOnlyList<DataRow> GetSelectableRecords(IdSelectionKind kind, int? relatedPlayerId = null)
        => SelectableRecords.Get(this, kind, relatedPlayerId);

    public Task EnqueuePlayerAsync(int playerId, string region, string gameMode, CancellationToken cancellationToken = default)
    {
        EnqueuePlayer(playerId, region);
        return Task.CompletedTask;
    }

    public Task DequeuePlayerAsync(int playerId, CancellationToken cancellationToken = default)
    {
        _dao.RemoveFromQueueAsync(playerId, cancellationToken).GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task<MatchFormation?> FormMatchAsync(string region, string gameMode, MatchmakingStrategy strategy, CancellationToken cancellationToken = default)
        => Task.FromResult(FormMatch(region, strategy));

    public Task SubmitMatchResultAsync(int matchId, MatchResult result, CancellationToken cancellationToken = default)
    {
        SubmitMatchResult(matchId, result.WinningTeam);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(string? region, int count, CancellationToken cancellationToken = default)
        => _dao.GetTopPlayersAsync(region, count, cancellationToken);

    public Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default)
        => _dao.UpdateRatingAsync(playerId, matchId, cancellationToken);

    public Task BanPlayerAsync(int playerId, TimeSpan duration, string reason, CancellationToken cancellationToken = default)
    {
        DateTime? expiry = duration == Timeout.InfiniteTimeSpan ? null : DateTime.UtcNow.Add(duration);
        return _dao.SetPlayerBanAsync(playerId, expiry, reason, cancellationToken);
    }

    public Task UnbanPlayerAsync(int playerId, CancellationToken cancellationToken = default)
        => _dao.ClearPlayerBanAsync(playerId, cancellationToken);
}
