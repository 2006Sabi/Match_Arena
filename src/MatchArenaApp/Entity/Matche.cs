using System;

namespace MatchArenaApp.Entity;

public sealed class Matche
{
    public int MatchId { get; private set; }

    public string Region { get; private set; } = string.Empty;

    public DateTime FormedAt { get; private set; }

    public string Status { get; private set; } = string.Empty;

    // Placeholder constructor. Use the parameterized constructor for a real match.
    public Matche()
    {
        MatchId = 0;
        Region = "NA-East";
        FormedAt = DateTime.UtcNow;
        Status = "Formed";
    }

    public Matche(
        int matchId,
        string region,
        DateTime formedAt,
        string status)
    {
        MatchId = EntityValidation.IdentityId(
            matchId,
            nameof(matchId));

        Region = EntityValidation.Region(
            region,
            nameof(region));

        FormedAt = EntityValidation.Timestamp(
            formedAt,
            nameof(formedAt));

        Status = EntityValidation.ValidateMatchStatus(
            status,
            nameof(status));
    }

    public void MarkCompleted()
    {
        if (Status == "Cancelled")
        {
            throw new InvalidOperationException(
                "A cancelled match cannot be completed.");
        }

        Status = "Completed";
    }

    public void Cancel()
    {
        if (Status == "Completed")
        {
            throw new InvalidOperationException(
                "A completed match cannot be cancelled.");
        }

        Status = "Cancelled";
    }
}