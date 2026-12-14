using MatchArenaApp.Entity;

namespace MatchArena.Tests.Entity;

[TestFixture]
public sealed class MatchmakingStrategyTests
{
    [Test]
    public void RankedStrategy_AfterWideningInterval_AllowsWiderSkillBand()
    {
        var strategy = new RankedStrategy();

        Assert.That(strategy.CanMatch(1000, 1150, TimeSpan.FromSeconds(10)), Is.True);
    }

    [Test]
    public void StrategyPolymorphism_RankedAndCasual_EvaluateSameQueueWithoutTypeChecks()
    {
        MatchmakingStrategy[] strategies = [new RankedStrategy(), new CasualStrategy()];
        int[] ratings = [1000, 1300];

        bool[] decisions = strategies.Select(strategy => CanQueueMatch(strategy, ratings)).ToArray();

        Assert.That(decisions, Is.EqualTo(new[] { false, true }));
    }

    [Test]
    public void RankedStrategy_WithinInitialBand_AllowsMatch()
    {
        Assert.That(new RankedStrategy().CanMatch(1000, 1100, TimeSpan.Zero), Is.True);
    }

    [Test]
    public void RankedStrategy_NegativeWait_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RankedStrategy().GetAllowedSkillDifference(TimeSpan.FromSeconds(-1)));
    }

    private static bool CanQueueMatch(MatchmakingStrategy strategy, IReadOnlyCollection<int> ratings)
        => strategy.CanMatch(ratings, TimeSpan.Zero);
}
