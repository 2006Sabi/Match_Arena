using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;

namespace MatchArenaApp.Dao;

public interface IMatchArenaDao
{
    DataPage Browse(BrowseEntity entity, int page, int pageSize, string? search = null);
    Task<Player?> GetPlayerByIdAsync(
        int playerId,
        CancellationToken cancellationToken = default);

    Task<bool> IsPlayerBannedAsync(
        int playerId,
        CancellationToken cancellationToken = default);

    Task<bool> IsPlayerQueuedAsync(
        int playerId,
        CancellationToken cancellationToken = default);

    Task AddToQueueAsync(
        int playerId,
        string region,
        string gameMode,
        CancellationToken cancellationToken = default);

    Task RemoveFromQueueAsync(
        int playerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MatchmakingQueue>> GetQueueAsync(
        string region,
        string gameMode,
        CancellationToken cancellationToken = default);

    // Save the formed match and update/remove its queue entries atomically.
    Task SaveMatchFormationAsync(
        MatchFormation formation,
        CancellationToken cancellationToken = default);

    Task<bool> MatchExistsAsync(
        int matchId,
        CancellationToken cancellationToken = default);

    Task<bool> ResultExistsAsync(
        int matchId,
        CancellationToken cancellationToken = default);

    // Save the result and new ratings in one database transaction.
    Task SaveResultAndRatingsAsync(
        int matchId,
        MatchResult result,
        IReadOnlyDictionary<int, int> newRatings,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(
        string? region,
        int count,
        CancellationToken cancellationToken = default);

    Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default);

    Task SetPlayerBanAsync(int playerId, DateTime? expiresAt, string reason, CancellationToken cancellationToken = default);

    Task ClearPlayerBanAsync(int playerId, CancellationToken cancellationToken = default);
}
