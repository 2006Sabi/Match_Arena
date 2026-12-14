using MatchArenaApp.Entity;
using MatchArenaApp.Services.Analytics;

namespace MatchArena.Tests.Dao;

[TestFixture]
public sealed class InMemoryAnalyticsTests
{
    [Test]
    public void GetPlayersByStatus_MixedStatuses_ReturnsMatchingPlayers()
    {
        Player[] players = [Player(1, "Active"), Player(2, "Queued")];

        IReadOnlyList<Player> result = QueueAnalytics.GetPlayersByStatus(players, "active");

        Assert.That(result.Select(player => player.PlayerId), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void GetPlayersByStatus_EmptyInput_ReturnsEmpty()
    {
        Assert.That(QueueAnalytics.GetPlayersByStatus(Array.Empty<Player>(), "Active"), Is.Empty);
    }

    [Test]
    public void GetQueueDepthByRegion_WaitingEntries_GroupsCaseInsensitively()
    {
        MatchmakingQueue[] entries = [Queue(1, "NA-East", "Waiting"), Queue(2, "na-east", "Waiting"), Queue(3, "EU-West", "Dequeued")];

        IReadOnlyDictionary<string, int> result = QueueAnalytics.GetQueueDepthByRegion(entries);

        Assert.That(result["NA-East"], Is.EqualTo(2));
        Assert.That(result.ContainsKey("EU-West"), Is.False);
    }

    [Test]
    public void GetQueueDepthByRegion_EmptyInput_ReturnsEmpty()
    {
        Assert.That(QueueAnalytics.GetQueueDepthByRegion(Array.Empty<MatchmakingQueue>()), Is.Empty);
    }

    [Test]
    public void GetLongWaitingPlayers_ThresholdReached_ReturnsOnlyOldWaitingEntries()
    {
        DateTime now = DateTime.UtcNow;
        MatchmakingQueue[] entries = [Queue(1, "NA-East", "Waiting", now.AddMinutes(-2)), Queue(2, "NA-East", "Waiting", now.AddSeconds(-5)), Queue(3, "NA-East", "Dequeued", now.AddMinutes(-3))];

        IReadOnlyList<MatchmakingQueue> result = QueueAnalytics.GetLongWaitingPlayers(entries, now, TimeSpan.FromMinutes(1));

        Assert.That(result.Select(entry => entry.QueueEntryId), Is.EqualTo(new long[] { 1 }));
    }

    [Test]
    public void GetLongWaitingPlayers_EmptyInput_ReturnsEmpty()
    {
        Assert.That(QueueAnalytics.GetLongWaitingPlayers(Array.Empty<MatchmakingQueue>(), DateTime.UtcNow, TimeSpan.FromMinutes(1)), Is.Empty);
    }

    [Test]
    public void GetTopPlayers_TiedRatings_UsesPlayerIdAsTieBreaker()
    {
        Player[] players = [Player(2, "Active", 1200), Player(1, "Active", 1200)];

        IReadOnlyList<Player> result = QueueAnalytics.GetTopPlayers(players, 2);

        Assert.That(result.Select(player => player.PlayerId), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void GetTopPlayers_EmptyInput_ReturnsEmpty()
    {
        Assert.That(QueueAnalytics.GetTopPlayers(Array.Empty<Player>(), 10), Is.Empty);
    }

    private static Player Player(int id, string status, int rating = 1000)
        => new(id, $"Player{id}", "NA-East", rating, status, DateTime.UtcNow);

    private static MatchmakingQueue Queue(int id, string region, string status, DateTime? joinedAt = null)
        => new(id, id, region, 1000, joinedAt ?? DateTime.UtcNow, status, null);
}
