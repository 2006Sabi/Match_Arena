using MatchArenaApp.Entity;

namespace MatchArena.Tests.Entity;

[TestFixture]
public sealed class EntityValidationTests
{
    [Test]
    public void Player_DefaultConstructor_UsesValidDefaults()
    {
        var player = new Player();

        Assert.Multiple(() =>
        {
            Assert.That(player.Username, Is.EqualTo("NewPlayer"));
            Assert.That(player.Region, Is.EqualTo("NA-East"));
            Assert.That(player.Rating, Is.EqualTo(1000));
            Assert.That(player.Status, Is.EqualTo("Active"));
        });
    }

    [Test]
    public void Player_ParameterizedConstructor_TrimsAndStoresValues()
    {
        var player = new Player(1, "  Alice  ", " EU-West ", 1400, "active", DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.That(player.Username, Is.EqualTo("Alice"));
            Assert.That(player.Region, Is.EqualTo("EU-West"));
            Assert.That(player.Status, Is.EqualTo("Active"));
        });
    }

    [TestCase(-1)]
    [TestCase(5001)]
    public void Player_Constructor_RejectsRatingOutsideRange(int rating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Player(1, "PlayerOne", "NA-East", rating, "Active", DateTime.UtcNow));
    }

    [TestCase(0)]
    [TestCase(5000)]
    public void Player_Constructor_AcceptsRatingBoundaries(int rating)
    {
        Assert.DoesNotThrow(() =>
            new Player(1, "PlayerOne", "NA-East", rating, "Active", DateTime.UtcNow));
    }

    [Test]
    public void MatchResult_Constructor_RejectsInvalidWinningTeam()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MatchResult(1, 1, 3, DateTime.UtcNow));
    }

    [Test]
    public void MatchmakingQueue_DefaultConstructor_StartsWaiting()
    {
        var queue = new MatchmakingQueue();

        Assert.That(queue.Status, Is.EqualTo("Waiting"));
        Assert.That(queue.MatchId, Is.Null);
    }
}
