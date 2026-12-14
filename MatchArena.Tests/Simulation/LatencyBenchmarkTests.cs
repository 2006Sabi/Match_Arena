using MatchArenaApp.Dao;
using MatchArenaApp.Pipeline;
using MatchArenaApp.Services;

namespace MatchArena.Tests.Simulation;

[TestFixture]
public sealed class LatencyBenchmarkTests
{
    [Test]
    public async Task RunSimulation_TwoThousandPlayersAcrossFiveRegions_MatchesEveryoneUnderFifteenSeconds()
    {
        var pipeline = new MatchmakingPipeline(new InMemoryMatchArenaService());

        SimulationResult result = await pipeline.RunSimulationAsync(2000, 4, 8);

        Assert.Multiple(() =>
        {
            Assert.That(result.PlayersProduced, Is.EqualTo(2000));
            Assert.That(result.PlayersNotifiedOfMatch, Is.EqualTo(2000));
            Assert.That(result.MatchesFormed, Is.GreaterThan(0));
            Assert.That(result.TotalElapsed, Is.LessThan(TimeSpan.FromSeconds(15)));
        });
    }
}
