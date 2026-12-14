namespace MatchArenaApp.Exceptions;

public sealed class PlayerNotFoundException : Exception
{
    public int? PlayerId { get; }

    public PlayerNotFoundException(int playerId)
        : base($"Player with ID {playerId} was not found.")
    {
        PlayerId = playerId;
    }

    public PlayerNotFoundException(string message)
        : base(message)
    {
    }

    public PlayerNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}