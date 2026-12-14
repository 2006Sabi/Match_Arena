
using Microsoft.Data.SqlClient;

// SSMS connects to SQL Server, so use Microsoft.Data.SqlClient rather than a MySQL provider.
// Set MATCHARENA_SQL_SERVER when the instance name differs on another machine.
var server = Environment.GetEnvironmentVariable("MATCHARENA_SQL_SERVER")
    ?? @"LAPTOP-DEE60QEQ\MSSQLSERVER01";

var connectionString = new SqlConnectionStringBuilder
{
    DataSource = server,
    InitialCatalog = "MatchArenaDB",
    IntegratedSecurity = true,
    Encrypt = true,
    TrustServerCertificate = true,
    ConnectTimeout = 15
}.ConnectionString;

try
{
    using var connection = new SqlConnection(connectionString);
    connection.Open();

    Console.WriteLine("SQL Server connected successfully!");
    Console.WriteLine($"Server: {connection.DataSource}");
    Console.WriteLine($"Database: {connection.Database}");

    DisplayReviewData(connection);
}
catch (SqlException ex)
{
    Console.Error.WriteLine($"SQL Server connection failed for '{server}'.");
    Console.Error.WriteLine(ex.Message);
    Environment.ExitCode = 1;
}

static void DisplayReviewData(SqlConnection connection)
{
    Console.WriteLine();
    Console.WriteLine("=== MatchArena sample data ===");

    DisplayQuery(
        connection,
        "Players",
        """
        SELECT TOP (12) PlayerId, Username, Region, Rating, Status
        FROM dbo.Player
        ORDER BY PlayerId;
        """,
        reader => Console.WriteLine(
            $"{reader.GetInt32(0),2} | {reader.GetString(1),-16} | " +
            $"{reader.GetString(2),-12} | Rating: {reader.GetInt32(3),4} | {reader.GetString(4)}"));

    DisplayQuery(
        connection,
        "Matches and results",
        """
        SELECT TOP (12)
            m.MatchId,
            m.Region,
            m.Status,
            COALESCE(CONVERT(varchar(10), r.WinningTeam), 'Pending') AS WinningTeam
        FROM dbo.Matche AS m
        LEFT JOIN dbo.MatchResult AS r ON r.MatchId = m.MatchId
        ORDER BY m.MatchId;
        """,
        reader => Console.WriteLine(
            $"Match {reader.GetInt32(0),2} | {reader.GetString(1),-12} | " +
            $"{reader.GetString(2),-10} | Winning team: {reader.GetString(3)}"));

    DisplayQuery(
        connection,
        "Leaderboard",
        """
        SELECT TOP (12) p.Username, l.Rating, l.UpdatedAt
        FROM dbo.LeaderboardEntry AS l
        INNER JOIN dbo.Player AS p ON p.PlayerId = l.PlayerId
        ORDER BY l.Rating DESC, p.Username;
        """,
        reader => Console.WriteLine(
            $"{reader.GetString(0),-16} | Rating: {reader.GetInt32(1),4} | " +
            $"Updated: {reader.GetDateTime(2):yyyy-MM-dd HH:mm}"));
}

static void DisplayQuery(
    SqlConnection connection,
    string title,
    string sql,
    Action<SqlDataReader> displayRow)
{
    Console.WriteLine();
    Console.WriteLine($"-- {title} --");

    using var command = new SqlCommand(sql, connection);
    using var reader = command.ExecuteReader();

    if (!reader.HasRows)
    {
        Console.WriteLine("No sample data found. Run sql/02_sample_data.sql first.");
        return;
    }

    while (reader.Read())
    {
        displayRow(reader);
    }
}
