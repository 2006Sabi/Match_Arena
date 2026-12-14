using System;

namespace MatchArenaApp.Entity;

public sealed class MatchResult
{
    public long MatchResultId { get; private set; }

    public int MatchId { get; private set; }

    public byte WinningTeam { get; private set; }

    public DateTime RecordedAt { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for a real result.
    public MatchResult()
    {
        MatchResultId = 0;
        MatchId = 0;
        WinningTeam = 1;
        RecordedAt = DateTime.UtcNow;
    }

    public MatchResult(
        long matchResultId,
        int matchId,
        byte winningTeam,
        DateTime recordedAt)
    {
        MatchResultId = EntityValidation.IdentityId(
            matchResultId,
            nameof(matchResultId));

        MatchId = EntityValidation.PositiveId(
            matchId,
            nameof(matchId));

        WinningTeam = EntityValidation.TeamNumber(
            winningTeam,
            nameof(winningTeam));

        RecordedAt = EntityValidation.Timestamp(
            recordedAt,
            nameof(recordedAt));
    }
}