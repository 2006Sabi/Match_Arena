using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Services.Analytics;
using MatchArenaApp.Util;

namespace MatchArenaApp.Services;

/// <summary>Console service implementation backed by SQL Server.</summary>
public sealed class MatchArenaServiceImpl : IMatchArenaService
{
    private readonly SqlMatchArenaDao _dao;

    public MatchArenaServiceImpl(DBConnection connection)
        : this(new SqlMatchArenaDao(connection))
    {
    }

    public MatchArenaServiceImpl(SqlMatchArenaDao dao)
    {
        _dao = dao ?? throw new ArgumentNullException(nameof(dao));
    }

    public long EnqueuePlayer(int playerId, string region)
        => _dao.EnqueuePlayer(playerId, region);

    public void DequeuePlayer(long queueId)
        => _dao.DequeueEntry(queueId);

    public MatchFormation? FormMatch(string region, MatchmakingStrategy strategy)
        => _dao.FormMatch(region, strategy);

    public void SubmitMatchResult(int matchId, int winningTeam)
        => _dao.SubmitResult(matchId, winningTeam);

    public int UpdateRating(int playerId, int matchId)
        => _dao.UpdateRating(playerId, matchId);

    public IReadOnlyList<LeaderboardEntry> GetLeaderboardSnapshot(string region, int count)
        => _dao.GetTopPlayersAsync(region, count).GetAwaiter().GetResult();

    public void BanPlayer(int playerId, TimeSpan duration, string reason)
    {
        if (duration <= TimeSpan.Zero && duration != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        _dao.SetBan(playerId, duration, reason);
    }

    public void UnbanPlayer(int playerId)
        => _dao.ClearBan(playerId);

    public IReadOnlyDictionary<string, int> GetQueueDepthByRegion()
        => _dao.GetQueueDepths();

    public IReadOnlyList<QueueRegionAnalytics> GetQueueAnalytics()
        => _dao.GetQueueWaits();

    public int GetMatchesFormedLastMinute()
        => _dao.GetMatchesLastMinute();

    public IReadOnlyList<Player> GetPlayersByStatus(string status)
        => _dao.GetPlayersByStatus(status);

    public DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null)
        => _dao.Browse(entity, page, pageSize, search);

    public IReadOnlyList<DataRow> GetSelectableRecords(IdSelectionKind kind, int? relatedPlayerId = null)
        => SelectableRecords.Get(this, kind, relatedPlayerId);

    public Task EnqueuePlayerAsync(int playerId, string region, string gameMode, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _dao.EnqueuePlayer(playerId, region);
        return Task.CompletedTask;
    }

    public Task DequeuePlayerAsync(int playerId, CancellationToken cancellationToken = default)
        => _dao.RemoveFromQueueAsync(playerId, cancellationToken);

    public Task<MatchFormation?> FormMatchAsync(string region, string gameMode, MatchmakingStrategy strategy, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_dao.FormMatch(region, strategy));
    }

    public Task SubmitMatchResultAsync(int matchId, MatchResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        cancellationToken.ThrowIfCancellationRequested();
        _dao.SubmitResult(matchId, result.WinningTeam);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(string? region, int count, CancellationToken cancellationToken = default)
        => _dao.GetTopPlayersAsync(region, count, cancellationToken);

    public Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default)
        => _dao.UpdateRatingAsync(playerId, matchId, cancellationToken);

    public Task BanPlayerAsync(int playerId, TimeSpan duration, string reason, CancellationToken cancellationToken = default)
    {
        if (duration <= TimeSpan.Zero && duration != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        DateTime? expiry = duration == Timeout.InfiniteTimeSpan ? null : DateTime.UtcNow.Add(duration);
        return _dao.SetPlayerBanAsync(playerId, expiry, reason, cancellationToken);
    }

    public Task UnbanPlayerAsync(int playerId, CancellationToken cancellationToken = default)
        => _dao.ClearPlayerBanAsync(playerId, cancellationToken);
}
