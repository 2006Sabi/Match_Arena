using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Exceptions;
using MatchArenaApp.Services;
using Moq;

namespace MatchArena.Tests.Exceptions;

[TestFixture]
public sealed class CustomExceptionTests
{
    [Test]
    public void EnqueuePlayerAsync_BannedPlayer_ThrowsPlayerBannedException()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(Player(5));
        dao.Setup(x => x.IsPlayerBannedAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = new MatchArenaService(dao.Object);

        Assert.ThrowsAsync<PlayerBannedException>(() => service.EnqueuePlayerAsync(5, "NA-East", "Ranked"));
    }

    [Test]
    public void EnqueuePlayerAsync_MissingPlayer_ThrowsExactPlayerNotFoundMessage()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(404, It.IsAny<CancellationToken>())).ReturnsAsync((Player?)null);
        var service = new MatchArenaService(dao.Object);

        PlayerNotFoundException exception = Assert.ThrowsAsync<PlayerNotFoundException>(() => service.EnqueuePlayerAsync(404, "NA-East", "Ranked"))!;

        Assert.That(exception.Message, Is.EqualTo("Player with ID 404 was not found."));
    }

    [Test]
    public async Task EnqueuePlayerAsync_ValidPlayer_DoesNotThrowCustomException()
    {
        var dao = new Mock<IMatchArenaDao>(MockBehavior.Strict);
        dao.Setup(x => x.GetPlayerByIdAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(Player(6));
        dao.Setup(x => x.IsPlayerBannedAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        dao.Setup(x => x.IsPlayerQueuedAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        dao.Setup(x => x.AddToQueueAsync(6, "NA-East", "Ranked", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var service = new MatchArenaService(dao.Object);

        Assert.DoesNotThrowAsync(() => service.EnqueuePlayerAsync(6, "NA-East", "Ranked"));
        await Task.CompletedTask;
    }

    [Test]
    public void PlayerNotFoundException_MessageAndInnerException_ArePreserved()
    {
        var inner = new InvalidOperationException("root cause");

        var exception = new PlayerNotFoundException("missing", inner);

        Assert.That(exception.Message, Is.EqualTo("missing"));
        Assert.That(exception.InnerException, Is.SameAs(inner));
    }

    [Test]
    public void PlayerBannedException_MessageAndInnerException_ArePreserved()
    {
        var inner = new InvalidOperationException("root cause");

        var exception = new PlayerBannedException("banned", inner);

        Assert.That(exception.Message, Is.EqualTo("banned"));
        Assert.That(exception.InnerException, Is.SameAs(inner));
    }

    private static Player Player(int id) => new(id, $"Player{id}", "NA-East", 1000, "Active", DateTime.UtcNow);
}
