using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Exceptions;
using MatchArenaApp.Services.Analytics;

namespace MatchArenaApp.Services;

/// <summary>Application service with DAO-backed asynchronous operations.</summary>
public sealed class MatchArenaService : IMatchArenaService
{
    private static int _nextMatchId;
    private readonly IMatchArenaDao _dao;
    private readonly InMemoryMatchArenaService _memory;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _regionLocks = new(StringComparer.OrdinalIgnoreCase);

    public MatchArenaService(IMatchArenaDao dao)
    {
        _dao = dao ?? throw new ArgumentNullException(nameof(dao));
        _memory = dao is InMemoryMatchArenaDao memory
            ? new InMemoryMatchArenaService(memory)
            : new InMemoryMatchArenaService();
    }

    // Synchronous methods retained for console compatibility.
    public long EnqueuePlayer(int playerId, string region) => _memory.EnqueuePlayer(playerId, region);
    public void DequeuePlayer(long queueId) => _memory.DequeuePlayer(queueId);
    public MatchFormation? FormMatch(string region, MatchmakingStrategy strategy) => _memory.FormMatch(region, strategy);
    public void SubmitMatchResult(int matchId, int winningTeam) => _memory.SubmitMatchResult(matchId, winningTeam);
    public int UpdateRating(int playerId, int matchId) => _memory.UpdateRating(playerId, matchId);
    public IReadOnlyList<LeaderboardEntry> GetLeaderboardSnapshot(string region, int count) => _memory.GetLeaderboardSnapshot(region, count);
    public void BanPlayer(int playerId, TimeSpan duration, string reason) => _memory.BanPlayer(playerId, duration, reason);
    public void UnbanPlayer(int playerId) => _memory.UnbanPlayer(playerId);
    public IReadOnlyDictionary<string, int> GetQueueDepthByRegion() => _memory.GetQueueDepthByRegion();
    public IReadOnlyList<QueueRegionAnalytics> GetQueueAnalytics() => _memory.GetQueueAnalytics();
    public int GetMatchesFormedLastMinute() => _memory.GetMatchesFormedLastMinute();
    public IReadOnlyList<Player> GetPlayersByStatus(string status) => _memory.GetPlayersByStatus(status);
    public DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null) => _memory.Browse(entity, page, pageSize, search);
    public IReadOnlyList<DataRow> GetSelectableRecords(IdSelectionKind kind, int? relatedPlayerId = null) => SelectableRecords.Get(this, kind, relatedPlayerId);

    public async Task EnqueuePlayerAsync(int playerId, string region, string gameMode, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentException.ThrowIfNullOrWhiteSpace(gameMode);

        Player? player = await _dao.GetPlayerByIdAsync(playerId, cancellationToken).ConfigureAwait(false);
        if (player is null)
        {
            throw new PlayerNotFoundException(playerId);
        }

        if (await _dao.IsPlayerBannedAsync(playerId, cancellationToken).ConfigureAwait(false))
        {
            throw new PlayerBannedException(playerId);
        }

        if (await _dao.IsPlayerQueuedAsync(playerId, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Player {playerId} is already queued.");
        }

        await _dao.AddToQueueAsync(playerId, region, gameMode, cancellationToken).ConfigureAwait(false);
    }

    public async Task DequeuePlayerAsync(int playerId, CancellationToken cancellationToken = default)
    {
        if (await _dao.GetPlayerByIdAsync(playerId, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new PlayerNotFoundException(playerId);
        }

        if (!await _dao.IsPlayerQueuedAsync(playerId, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Player {playerId} is not currently queued.");
        }

        await _dao.RemoveFromQueueAsync(playerId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<MatchFormation?> FormMatchAsync(
        string region,
        string gameMode,
        MatchmakingStrategy strategy,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentException.ThrowIfNullOrWhiteSpace(gameMode);
        ArgumentNullException.ThrowIfNull(strategy);

        string lockKey = $"{region}:{gameMode}";
        SemaphoreSlim gate = _regionLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<MatchmakingQueue> queue = await _dao.GetQueueAsync(region, gameMode, cancellationToken).ConfigureAwait(false);
            var selected = new List<MatchmakingQueue>();
            DateTime now = DateTime.UtcNow;

            foreach (MatchmakingQueue entry in queue)
            {
                if (selected.Count >= 8)
                {
                    break;
                }

                var trial = selected.Append(entry).ToArray();
                int[] ratings = trial.Select(x => x.RatingAtJoin).ToArray();
                TimeSpan maxWait = now - trial.Min(x => x.JoinedAt);

                if (trial.Length == 1 || strategy.CanMatch(ratings, maxWait))
                {
                    selected.Add(entry);
                }
            }

            if (selected.Count < 2 || selected.Count % 2 != 0)
            {
                return null;
            }

            int matchId = Interlocked.Increment(ref _nextMatchId);
            DateTime formedAt = DateTime.UtcNow;

            MatchParticipant[] participants = selected
                .OrderBy(x => x.RatingAtJoin)
                .Select((entry, index) => new MatchParticipant(
                    index + 1,
                    matchId,
                    entry.PlayerId,
                    (byte)(index % 2 + 1),
                    entry.RatingAtJoin,
                    formedAt))
                .ToArray();

            var formation = new MatchFormation(matchId, region, formedAt, participants);
            await _dao.SaveMatchFormationAsync(formation, cancellationToken).ConfigureAwait(false);
            return formation;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task SubmitMatchResultAsync(int matchId, MatchResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!await _dao.MatchExistsAsync(matchId, cancellationToken).ConfigureAwait(false))
        {
            throw new KeyNotFoundException($"Match {matchId} was not found.");
        }

        if (await _dao.ResultExistsAsync(matchId, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"A result has already been submitted for match {matchId}.");
        }

        await _dao.SaveResultAndRatingsAsync(matchId, result, new Dictionary<int, int>(), cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(string? region, int count, CancellationToken cancellationToken = default)
        => _dao.GetTopPlayersAsync(region, count, cancellationToken);

    public Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default)
        => _dao.UpdateRatingAsync(playerId, matchId, cancellationToken);

    public async Task BanPlayerAsync(int playerId, TimeSpan duration, string reason, CancellationToken cancellationToken = default)
    {
        if (duration <= TimeSpan.Zero && duration != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Ban duration must be positive or infinite.");
        }

        if (await _dao.GetPlayerByIdAsync(playerId, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new PlayerNotFoundException(playerId);
        }

        DateTime? expiry = duration == Timeout.InfiniteTimeSpan ? null : DateTime.UtcNow.Add(duration);
        await _dao.SetPlayerBanAsync(playerId, expiry, reason, cancellationToken).ConfigureAwait(false);
    }

    public async Task UnbanPlayerAsync(int playerId, CancellationToken cancellationToken = default)
    {
        if (await _dao.GetPlayerByIdAsync(playerId, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new PlayerNotFoundException(playerId);
        }

        await _dao.ClearPlayerBanAsync(playerId, cancellationToken).ConfigureAwait(false);
    }
}
