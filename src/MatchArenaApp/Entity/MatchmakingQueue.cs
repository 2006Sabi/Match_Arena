using System;

namespace MatchArenaApp.Entity;

public sealed class MatchmakingQueue
{
    public long QueueEntryId { get; private set; }

    public int PlayerId { get; private set; }

    public string Region { get; private set; } = string.Empty;

    public int RatingAtJoin { get; private set; }

    public DateTime JoinedAt { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public int? MatchId { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for a real entry.
    public MatchmakingQueue()
    {
        QueueEntryId = 0;
        PlayerId = 0;
        Region = "NA-East";
        RatingAtJoin = 1000;
        JoinedAt = DateTime.UtcNow;
        Status = "Waiting";
        MatchId = null;
    }

    public MatchmakingQueue(
        long queueEntryId,
        int playerId,
        string region,
        int ratingAtJoin,
        DateTime joinedAt,
        string status,
        int? matchId)
    {
        QueueEntryId = EntityValidation.IdentityId(
            queueEntryId,
            nameof(queueEntryId));

        PlayerId = EntityValidation.PositiveId(
            playerId,
            nameof(playerId));

        Region = EntityValidation.Region(
            region,
            nameof(region));

        RatingAtJoin = EntityValidation.Rating(
            ratingAtJoin,
            nameof(ratingAtJoin));

        JoinedAt = EntityValidation.Timestamp(
            joinedAt,
            nameof(joinedAt));

        Status = EntityValidation.ValidateQueueStatus(
            status,
            nameof(status));

        MatchId = matchId.HasValue
            ? EntityValidation.PositiveId(matchId.Value, nameof(matchId))
            : null;

        ValidateMatchLink();
    }

    public void MarkMatched(int matchId)
    {
        EnsureWaiting();

        MatchId = EntityValidation.PositiveId(
            matchId,
            nameof(matchId));

        Status = "Matched";
    }

    public void MarkDequeued()
    {
        EnsureWaiting();

        Status = "Dequeued";
        MatchId = null;
    }

    public void MarkExpired()
    {
        EnsureWaiting();

        Status = "Expired";
        MatchId = null;
    }

    private void EnsureWaiting()
    {
        if (Status != "Waiting")
        {
            throw new InvalidOperationException(
                "Only a waiting queue entry can be changed.");
        }
    }

    private void ValidateMatchLink()
    {
        if (Status == "Matched" && MatchId is null)
        {
            throw new ArgumentException(
                "A matched queue entry must have a MatchId.");
        }

        if (Status != "Matched" && MatchId is not null)
        {
            throw new ArgumentException(
                "Only a matched queue entry can have a MatchId.");
        }
    }
}