using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;

namespace MatchArena.Tests.Simulation;

[TestFixture]
public sealed class ConcurrencyTests
{
    [Test]
    public async Task FormMatch_ConcurrentSameRegionCalls_NeverDoubleAssignPlayers()
    {
        var service = new InMemoryMatchArenaService();
        for (int id = 1; id <= 8; id++)
        {
            service.AddPlayer(new Player(id, $"Player{id}", "NA-East", 1000, "Active", DateTime.UtcNow));
            service.EnqueuePlayer(id, "NA-East");
        }

        Task<MatchFormation?>[] attempts = Enumerable.Range(0, 4)
            .Select(_ => Task.Run(() => service.FormMatch("NA-East", new RankedStrategy())))
            .ToArray();
        MatchFormation?[] matches = await Task.WhenAll(attempts);
        int[] assignedPlayers = matches.Where(match => match is not null)
            .SelectMany(match => match!.Participants)
            .Select(participant => participant.PlayerId)
            .ToArray();

        Assert.That(assignedPlayers.Distinct().Count(), Is.EqualTo(assignedPlayers.Length));
    }
}
