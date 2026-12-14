namespace MatchArenaApp.Exceptions;

public sealed class RegionUnavailableException : Exception
{
    public RegionUnavailableException(string region)
        : base($"Region unavailable: '{region}'. Choose one of the listed regions.")
    {
    }
}
