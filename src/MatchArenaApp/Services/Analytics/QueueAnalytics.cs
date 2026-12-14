namespace MatchArenaApp.Services.Analytics;

public sealed record QueueRegionAnalytics(string Region, TimeSpan AverageWait);

public static class QueueAnalytics
{
    public static IReadOnlyList<MatchArenaApp.Entity.Player> GetPlayersByStatus(
        IEnumerable<MatchArenaApp.Entity.Player> players,
        string status)
    {
        ArgumentNullException.ThrowIfNull(players);
        if (string.IsNullOrWhiteSpace(status))
        {
            return Array.Empty<MatchArenaApp.Entity.Player>();
        }

        return players
            .Where(p => p is not null && string.Equals(p.Status, status, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public static IReadOnlyDictionary<string, int> GetQueueDepthByRegion(
        IEnumerable<MatchArenaApp.Entity.MatchmakingQueue> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return entries
            .Where(q => q is not null && string.Equals(q.Status, "Waiting", StringComparison.OrdinalIgnoreCase))
            .GroupBy(q => q.Region ?? "Unknown", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<MatchArenaApp.Entity.MatchmakingQueue> GetLongWaitingPlayers(
        IEnumerable<MatchArenaApp.Entity.MatchmakingQueue> entries,
        DateTime now,
        TimeSpan threshold)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return entries
            .Where(q => q is not null
                && string.Equals(q.Status, "Waiting", StringComparison.OrdinalIgnoreCase)
                && now - q.JoinedAt >= threshold)
            .ToArray();
    }

    public static IReadOnlyList<MatchArenaApp.Entity.Player> GetTopPlayers(
        IEnumerable<MatchArenaApp.Entity.Player> players,
        int topN)
    {
        ArgumentNullException.ThrowIfNull(players);

        if (topN <= 0)
        {
            return Array.Empty<MatchArenaApp.Entity.Player>();
        }

        return players
            .Where(p => p is not null)
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.PlayerId)
            .Take(topN)
            .ToArray();
    }
}