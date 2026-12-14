using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;

namespace MatchArena.Tests.Dao;

[TestFixture]
public sealed class BrowseTests
{
    [Test]
    public void BrowsePagesAndSearchesInMemoryPlayers()
    {
        var service = new InMemoryMatchArenaService();
        for (int id = 1; id <= 25; id++)
            service.AddPlayer(new Player(id, $"player{id}", "EU-West", 1000 + id, "Active", DateTime.UtcNow));

        DataPage second = service.Browse(BrowseEntity.Player, 2, 20);
        Assert.That(second.TotalCount, Is.EqualTo(25));
        Assert.That(second.Rows, Has.Count.EqualTo(5));
        Assert.That(second.Rows[0].Key, Is.EqualTo("21"));

        DataPage match = service.Browse(BrowseEntity.Player, 1, 20, "player24");
        Assert.That(match.TotalCount, Is.EqualTo(1));
        Assert.That(match.Rows[0].Values["Username"], Is.EqualTo("player24"));
    }

    [Test]
    public void BrowseMatches_IncludesTeamUsernames()
    {
        var service = new InMemoryMatchArenaService();
        service.AddPlayer(new Player(1, "ValkyrieX", "EU-West", 1350, "Active", DateTime.UtcNow));
        service.AddPlayer(new Player(2, "NovaKnight", "EU-West", 1710, "Active", DateTime.UtcNow));
        service.EnqueuePlayer(1, "EU-West");
        service.EnqueuePlayer(2, "EU-West");

        MatchFormation formation = service.FormMatch("EU-West", new CasualStrategy())!;
        DataPage result = service.Browse(BrowseEntity.Matche, 1, 20);

        Assert.That(result.Rows, Has.Count.EqualTo(1));
        Assert.That(result.Rows[0].Values["Team 1"], Is.EqualTo("ValkyrieX"));
        Assert.That(result.Rows[0].Values["Team 2"], Is.EqualTo("NovaKnight"));
        Assert.That(result.Rows[0].Values["MatchId"], Is.EqualTo(formation.MatchId.ToString()));
    }
}
