namespace MatchArenaApp.Exceptions;

public sealed class PlayerBannedException : Exception
{
    public int PlayerId { get; }

    public PlayerBannedException(int playerId)
        : base($"Player with ID {playerId} is currently banned.")
    {
        PlayerId = playerId;
    }

    public PlayerBannedException(int playerId, string message)
        : base(message)
    {
        PlayerId = playerId;
    }

    public PlayerBannedException(string message) : base(message) { }

    public PlayerBannedException(string message, Exception innerException)
        : base(message, innerException) { }

    public PlayerBannedException(int playerId, string message, Exception innerException)
        : base(message, innerException) => PlayerId = playerId;
}
