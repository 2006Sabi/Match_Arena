using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Entity;
using MatchArenaApp.Services.Analytics;

namespace MatchArenaApp.Services;

public interface IMatchArenaService
{
    long EnqueuePlayer(int playerId, string region);
    void DequeuePlayer(long queueId);
    MatchFormation? FormMatch(string region, MatchmakingStrategy strategy);
    void SubmitMatchResult(int matchId, int winningTeam);
    int UpdateRating(int playerId, int matchId);
    IReadOnlyList<LeaderboardEntry> GetLeaderboardSnapshot(string region, int count);
    void BanPlayer(int playerId, TimeSpan duration, string reason);
    void UnbanPlayer(int playerId);

    IReadOnlyDictionary<string, int> GetQueueDepthByRegion();
    IReadOnlyList<QueueRegionAnalytics> GetQueueAnalytics();
    int GetMatchesFormedLastMinute();
    IReadOnlyList<Player> GetPlayersByStatus(string status);
    DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null);
    IReadOnlyList<DataRow> GetSelectableRecords(IdSelectionKind kind, int? relatedPlayerId = null);

    Task EnqueuePlayerAsync(int playerId, string region, string gameMode, CancellationToken cancellationToken = default);
    Task DequeuePlayerAsync(int playerId, CancellationToken cancellationToken = default);
    Task<MatchFormation?> FormMatchAsync(string region, string gameMode, MatchmakingStrategy strategy, CancellationToken cancellationToken = default);
    Task SubmitMatchResultAsync(int matchId, MatchResult result, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(string? region, int count, CancellationToken cancellationToken = default);
    Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default);
    Task BanPlayerAsync(int playerId, TimeSpan duration, string reason, CancellationToken cancellationToken = default);
    Task UnbanPlayerAsync(int playerId, CancellationToken cancellationToken = default);
}
