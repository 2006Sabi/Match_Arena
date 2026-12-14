using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;
using Moq;

namespace MatchArena.Tests.Dao;

[TestFixture]
public sealed class MatchmakingServiceTests
{
    [Test]
    public void FormMatch_EnoughCompatiblePlayers_CreatesBalancedTeams()
    {
        var service = CreateQueuedService(4, 1000);

        MatchFormation? match = service.FormMatch("NA-East", new RankedStrategy());

        Assert.That(match, Is.Not.Null);
        Assert.That(match!.Team1, Has.Count.EqualTo(match.Team2.Count));
        Assert.That(match.Participants, Has.Count.EqualTo(4));
    }

    [Test]
    public void FormMatch_InsufficientCompatiblePlayers_LeavesQueueUnchanged()
    {
        var service = CreateQueuedService(1, 1000);
        service.AddPlayer(CreatePlayer(2, 1800));
        service.EnqueuePlayer(2, "NA-East");
        int before = service.Dao.QueueEntries.Count(entry => entry.Status == "Waiting");

        MatchFormation? match = service.FormMatch("NA-East", new RankedStrategy());

        int after = service.Dao.QueueEntries.Count(entry => entry.Status == "Waiting");
        Assert.That(match, Is.Null);
        Assert.That(after, Is.EqualTo(before));
    }

    [Test]
    public async Task EnqueuePlayerAsync_ValidPlayer_AddsPlayerToQueue()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(CreatePlayer(7));
        dao.Setup(x => x.IsPlayerBannedAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        dao.Setup(x => x.IsPlayerQueuedAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        dao.Setup(x => x.AddToQueueAsync(7, "NA-East", "Ranked", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);

        await service.EnqueuePlayerAsync(7, "NA-East", "Ranked");

        dao.Verify(x => x.GetPlayerByIdAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        dao.Verify(x => x.IsPlayerBannedAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        dao.Verify(x => x.IsPlayerQueuedAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        dao.Verify(x => x.AddToQueueAsync(7, "NA-East", "Ranked", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DequeuePlayerAsync_QueuedPlayer_RemovesPlayerFromQueue()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(CreatePlayer(7));
        dao.Setup(x => x.IsPlayerQueuedAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        dao.Setup(x => x.RemoveFromQueueAsync(7, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);

        await service.DequeuePlayerAsync(7);

        dao.Verify(x => x.RemoveFromQueueAsync(7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SubmitMatchResultAsync_ValidMatch_SavesResultOnce()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.MatchExistsAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        dao.Setup(x => x.ResultExistsAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        dao.Setup(x => x.SaveResultAndRatingsAsync(12, It.Is<MatchResult>(r => r.MatchId == 12), It.IsAny<IReadOnlyDictionary<int, int>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);
        var result = new MatchResult(1, 12, 1, DateTime.UtcNow);

        await service.SubmitMatchResultAsync(12, result);

        dao.Verify(x => x.SaveResultAndRatingsAsync(12, result, It.IsAny<IReadOnlyDictionary<int, int>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static InMemoryMatchArenaService CreateQueuedService(int count, int rating)
    {
        var service = new InMemoryMatchArenaService();
        for (int id = 1; id <= count; id++)
        {
            service.AddPlayer(CreatePlayer(id, rating));
            service.EnqueuePlayer(id, "NA-East");
        }
        return service;
    }

    private static Player CreatePlayer(int id, int rating = 1000)
        => new(id, $"Player{id}", "NA-East", rating, "Active", DateTime.UtcNow);
}
