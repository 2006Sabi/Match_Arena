using System;

namespace MatchArenaApp.Entity;

public sealed class MatchParticipant
{
    public long MatchParticipantId { get; private set; }

    public int MatchId { get; private set; }

    public int PlayerId { get; private set; }

    public byte TeamNumber { get; private set; }

    public int RatingAtMatch { get; private set; }

    public DateTime JoinedAt { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for a real participant.
    public MatchParticipant()
    {
        MatchParticipantId = 0;
        MatchId = 0;
        PlayerId = 0;
        TeamNumber = 1;
        RatingAtMatch = 1000;
        JoinedAt = DateTime.UtcNow;
    }

    public MatchParticipant(
        long matchParticipantId,
        int matchId,
        int playerId,
        byte teamNumber,
        int ratingAtMatch,
        DateTime joinedAt)
    {
        MatchParticipantId = EntityValidation.IdentityId(
            matchParticipantId,
            nameof(matchParticipantId));

        MatchId = EntityValidation.PositiveId(
            matchId,
            nameof(matchId));

        PlayerId = EntityValidation.PositiveId(
            playerId,
            nameof(playerId));

        TeamNumber = EntityValidation.TeamNumber(
            teamNumber,
            nameof(teamNumber));

        RatingAtMatch = EntityValidation.Rating(
            ratingAtMatch,
            nameof(ratingAtMatch));

        JoinedAt = EntityValidation.Timestamp(
            joinedAt,
            nameof(joinedAt));
    }
}