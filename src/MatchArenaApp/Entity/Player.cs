using System;

namespace MatchArenaApp.Entity;

public sealed class Player
{
    public int PlayerId { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string Region { get; private set; } = string.Empty;

    public int Rating { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for real data.
    public Player()
    {
        PlayerId = 0;
        Username = "NewPlayer";
        Region = "NA-East";
        Rating = 1000;
        Status = "Active";
        CreatedAt = DateTime.UtcNow;
    }

    public Player(
        int playerId,
        string username,
        string region,
        int rating,
        string status,
        DateTime createdAt)
    {
        PlayerId = EntityValidation.IdentityId(
            playerId,
            nameof(playerId));

        Username = EntityValidation.Username(
            username,
            nameof(username));

        Region = EntityValidation.Region(
            region,
            nameof(region));

        Rating = EntityValidation.Rating(
            rating,
            nameof(rating));

        Status = EntityValidation.ValidatePlayerStatus(
            status,
            nameof(status));

        CreatedAt = EntityValidation.Timestamp(
            createdAt,
            nameof(createdAt));
    }

    public void ChangeUsername(string username)
    {
        Username = EntityValidation.Username(
            username,
            nameof(username));
    }

    public void ChangeRegion(string region)
    {
        Region = EntityValidation.Region(
            region,
            nameof(region));
    }

    public void UpdateRating(int rating)
    {
        Rating = EntityValidation.Rating(
            rating,
            nameof(rating));
    }

    public void ChangeStatus(string status)
    {
        Status = EntityValidation.ValidatePlayerStatus(
            status,
            nameof(status));
    }
}