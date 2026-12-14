using System;
using System.Collections.Generic;

namespace MatchArenaApp.Entity;

public abstract class MatchmakingStrategy
{
    public int InitialSkillDifference { get; }

    public int WideningAmount { get; }

    public TimeSpan WideningInterval { get; }

    public int MaximumSkillDifference { get; }

    public abstract string Name { get; }

    protected MatchmakingStrategy(
        int initialSkillDifference,
        int wideningAmount,
        TimeSpan wideningInterval,
        int maximumSkillDifference)
    {
        InitialSkillDifference = EntityValidation.Rating(
            initialSkillDifference,
            nameof(initialSkillDifference));

        if (wideningAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(wideningAmount),
                "Widening amount must be greater than zero.");
        }

        if (wideningInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(wideningInterval),
                "Widening interval must be greater than zero.");
        }

        MaximumSkillDifference = EntityValidation.Rating(
            maximumSkillDifference,
            nameof(maximumSkillDifference));

        if (MaximumSkillDifference < InitialSkillDifference)
        {
            throw new ArgumentException(
                "Maximum skill difference cannot be smaller than the initial difference.",
                nameof(maximumSkillDifference));
        }

        WideningAmount = wideningAmount;
        WideningInterval = wideningInterval;
    }

    public int GetAllowedSkillDifference(TimeSpan waitingTime)
    {
        if (waitingTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(waitingTime),
                "Waiting time cannot be negative.");
        }

        long completedIntervals =
            waitingTime.Ticks / WideningInterval.Ticks;

        long differenceToMaximum =
            MaximumSkillDifference - InitialSkillDifference;

        long intervalsToMaximum =
            (differenceToMaximum + WideningAmount - 1L) / WideningAmount;

        if (completedIntervals >= intervalsToMaximum)
        {
            return MaximumSkillDifference;
        }

        return InitialSkillDifference +
               (int)(completedIntervals * WideningAmount);
    }

    public bool CanMatch(
        int firstRating,
        int secondRating,
        TimeSpan waitingTime)
    {
        EntityValidation.Rating(firstRating, nameof(firstRating));
        EntityValidation.Rating(secondRating, nameof(secondRating));

        int allowedDifference = GetAllowedSkillDifference(waitingTime);
        long actualDifference = Math.Abs((long)firstRating - secondRating);

        return actualDifference <= allowedDifference;
    }

    public bool CanMatch(
        IReadOnlyCollection<int> ratings,
        TimeSpan waitingTime)
    {
        ArgumentNullException.ThrowIfNull(ratings);

        int allowedDifference = GetAllowedSkillDifference(waitingTime);

        if (ratings.Count < 2)
        {
            return false;
        }

        int lowestRating = int.MaxValue;
        int highestRating = int.MinValue;

        foreach (int rating in ratings)
        {
            EntityValidation.Rating(rating, nameof(ratings));

            if (rating < lowestRating)
            {
                lowestRating = rating;
            }

            if (rating > highestRating)
            {
                highestRating = rating;
            }
        }

        long actualDifference = (long)highestRating - lowestRating;
        return actualDifference <= allowedDifference;
    }
}

public sealed class RankedStrategy : MatchmakingStrategy
{
    public const int DefaultMaximumSkillDifference = 5000;

    public override string Name => "Ranked";

    public RankedStrategy()
        : this(DefaultMaximumSkillDifference)
    {
    }

    public RankedStrategy(int maximumSkillDifference)
        : base(
            initialSkillDifference: 100,
            wideningAmount: 50,
            wideningInterval: TimeSpan.FromSeconds(10),
            maximumSkillDifference: maximumSkillDifference)
    {
    }
}

public sealed class CasualStrategy : MatchmakingStrategy
{
    public const int DefaultMaximumSkillDifference = 5000;

    public override string Name => "Casual";

    public CasualStrategy()
        : this(DefaultMaximumSkillDifference)
    {
    }

    public CasualStrategy(int maximumSkillDifference)
        : base(
            initialSkillDifference: 400,
            wideningAmount: 100,
            wideningInterval: TimeSpan.FromSeconds(10),
            maximumSkillDifference: maximumSkillDifference)
    {
    }
}