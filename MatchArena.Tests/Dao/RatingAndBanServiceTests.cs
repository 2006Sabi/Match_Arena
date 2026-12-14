using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;
using Moq;

namespace MatchArena.Tests.Dao;

[TestFixture]
public sealed class RatingAndBanServiceTests
{
    [Test]
    public async Task UpdateRatingAsync_CompletedMatch_DelegatesAndPersistsOnce()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.UpdateRatingAsync(4, 23, It.IsAny<CancellationToken>())).ReturnsAsync(1016);
        var service = new MatchArenaService(dao.Object);

        int updatedRating = await service.UpdateRatingAsync(4, 23);

        Assert.That(updatedRating, Is.EqualTo(1016));
        dao.Verify(x => x.UpdateRatingAsync(4, 23, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void InMemoryUpdateRating_RequiresResultBeforeChangingRating()
    {
        var service = new InMemoryMatchArenaService();
        service.AddPlayer(CreatePlayer(1));
        service.AddPlayer(CreatePlayer(2));
        service.EnqueuePlayer(1, "NA-East");
        service.EnqueuePlayer(2, "NA-East");

        MatchFormation match = service.FormMatch("NA-East", new CasualStrategy())!;

        Assert.That(() => service.UpdateRating(1, match.MatchId),
            Throws.TypeOf<InvalidOperationException>());

        service.SubmitMatchResult(match.MatchId, 1);
        int updated = service.UpdateRating(1, match.MatchId);

        Assert.That(updated, Is.EqualTo(1016));
    }

    [Test]
    public async Task GetLeaderboardSnapshotAsync_RegionAndLimit_ReturnsDaoEntries()
    {
        var expected = new[] { new LeaderboardEntry(1, 4, "NA-East", 1500, DateTime.UtcNow) };
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetTopPlayersAsync("NA-East", 10, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var service = new MatchArenaService(dao.Object);

        IReadOnlyList<LeaderboardEntry> entries = await service.GetTopPlayersAsync("NA-East", 10);

        Assert.That(entries, Is.EqualTo(expected));
        dao.Verify(x => x.GetTopPlayersAsync("NA-East", 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task BanPlayerAsync_PermanentBan_PersistsBan()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(CreatePlayer(4));
        dao.Setup(x => x.SetPlayerBanAsync(4, null, "review", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);

        await service.BanPlayerAsync(4, Timeout.InfiniteTimeSpan, "review");

        dao.Verify(x => x.SetPlayerBanAsync(4, null, "review", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UnbanPlayerAsync_ExistingPlayer_ClearsBan()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(CreatePlayer(4));
        dao.Setup(x => x.ClearPlayerBanAsync(4, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);

        await service.UnbanPlayerAsync(4);

        dao.Verify(x => x.ClearPlayerBanAsync(4, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Player CreatePlayer(int id)
        => new(id, $"Player{id}", "NA-East", 1000, "Active", DateTime.UtcNow);
}
