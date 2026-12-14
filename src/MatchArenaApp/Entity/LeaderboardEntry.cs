using System;

namespace MatchArenaApp.Entity;

public sealed class LeaderboardEntry
{
    public long LeaderboardEntryId { get; private set; }

    public int PlayerId { get; private set; }

    public string Region { get; private set; } = string.Empty;

    public int Rating { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for a real entry.
    public LeaderboardEntry()
    {
        LeaderboardEntryId = 0;
        PlayerId = 0;
        Region = "NA-East";
        Rating = 1000;
        UpdatedAt = DateTime.UtcNow;
    }

    public LeaderboardEntry(
        long leaderboardEntryId,
        int playerId,
        string region,
        int rating,
        DateTime updatedAt)
    {
        LeaderboardEntryId = EntityValidation.IdentityId(
            leaderboardEntryId,
            nameof(leaderboardEntryId));

        PlayerId = EntityValidation.PositiveId(
            playerId,
            nameof(playerId));

        Region = EntityValidation.Region(
            region,
            nameof(region));

        Rating = EntityValidation.Rating(
            rating,
            nameof(rating));

        UpdatedAt = EntityValidation.Timestamp(
            updatedAt,
            nameof(updatedAt));
    }

    public void Refresh(
        string region,
        int rating,
        DateTime? updatedAt = null)
    {
        Region = EntityValidation.Region(
            region,
            nameof(region));

        Rating = EntityValidation.Rating(
            rating,
            nameof(rating));

        UpdatedAt = EntityValidation.Timestamp(
            updatedAt ?? DateTime.UtcNow,
            nameof(updatedAt));
    }
}