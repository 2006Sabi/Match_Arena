using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace MatchArenaApp.Util;

public sealed class DBConnection
{
    private readonly string _connectionString;

    public int CommandTimeoutSeconds { get; }

    public DBConnection()
    {
        (string connectionString, int timeout) = ReadSettings();

        _connectionString = connectionString;
        CommandTimeoutSeconds = timeout;
    }

    public DBConnection(
        string connectionString,
        int commandTimeoutSeconds = 30)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException(
                "Connection string cannot be empty.",
                nameof(connectionString));
        }

        if (commandTimeoutSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(commandTimeoutSeconds));
        }

        _connectionString = connectionString;
        CommandTimeoutSeconds = commandTimeoutSeconds;
    }

    public SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(_connectionString);

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Applies non-destructive compatibility changes required by the current
    /// application version. This is safe to call every time the app starts.
    /// </summary>
    public void EnsureCompatibilitySchema()
    {
        using SqlConnection connection = OpenConnection();
        using SqlCommand command = connection.CreateCommand();
        command.CommandTimeout = CommandTimeoutSeconds;
        command.CommandText = """
            IF OBJECT_ID(N'dbo.Player', N'U') IS NULL
                THROW 50000, 'The dbo.Player table was not found in the configured MatchArena database.', 1;

            IF OBJECT_ID(N'dbo.MatchmakingQueue', N'U') IS NULL
                THROW 50000, 'The dbo.MatchmakingQueue table was not found in the configured MatchArena database.', 1;

            IF COL_LENGTH(N'dbo.Player', N'BanExpiresAt') IS NULL
                ALTER TABLE dbo.Player ADD BanExpiresAt DATETIME2(6) NULL;

            IF COL_LENGTH(N'dbo.Player', N'BanReason') IS NULL
                ALTER TABLE dbo.Player ADD BanReason NVARCHAR(4000) NULL;

            IF COL_LENGTH(N'dbo.MatchmakingQueue', N'GameMode') IS NULL
                ALTER TABLE dbo.MatchmakingQueue
                ADD GameMode NVARCHAR(30) NOT NULL
                    CONSTRAINT DF_Queue_GameMode DEFAULT N'Default' WITH VALUES;
            """;
        command.ExecuteNonQuery();
    }

    public static SqlConnection GetConnection() => new DBConnection().OpenConnection();

    private static (string ConnectionString, int Timeout) ReadSettings()
    {
        string? connectionString =
            Environment.GetEnvironmentVariable(
                "MATCHARENA_CONNECTION_STRING");

        int timeout = 30;

        string[] settingsPaths =
        {
            Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json")
        };

        foreach (string path in settingsPaths.Distinct(
                     StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path))
            {
                continue;
            }

            using JsonDocument document =
                JsonDocument.Parse(File.ReadAllText(path));

            JsonElement root = document.RootElement;

            if (root.TryGetProperty("MatchArena", out JsonElement matchArena) &&
                matchArena.TryGetProperty(
                    "CommandTimeoutSeconds",
                    out JsonElement timeoutElement) &&
                timeoutElement.TryGetInt32(out int configuredTimeout) &&
                configuredTimeout > 0)
            {
                timeout = configuredTimeout;
            }

            if (string.IsNullOrWhiteSpace(connectionString) &&
                root.TryGetProperty(
                    "ConnectionStrings",
                    out JsonElement connectionStrings) &&
                connectionStrings.TryGetProperty(
                    "MatchArena",
                    out JsonElement connectionElement))
            {
                connectionString = connectionElement.GetString();
            }

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string not found. Add ConnectionStrings:MatchArena " +
                "to appsettings.json or set MATCHARENA_CONNECTION_STRING.");
        }

        return (connectionString, timeout);
    }
}
