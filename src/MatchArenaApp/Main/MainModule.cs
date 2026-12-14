using MatchArenaApp.Dao;
using MatchArenaApp.Entity;
using MatchArenaApp.Exceptions;
using MatchArenaApp.Pipeline;
using MatchArenaApp.Services;
using MatchArenaApp.Services.Analytics;
using MatchArenaApp.Util;
using Microsoft.Data.SqlClient;

namespace MatchArenaApp.Main;

public static class MainModule
{
    private static readonly string[] Regions =
    {
        "NA-East",
        "NA-West",
        "EU-West",
        "Asia",
        "SA"
    };

    public static async Task RunAsync(string[]? args = null)
    {
        IMatchArenaService? service = null;
        bool inMemoryMode = args?.Any(arg =>
            string.Equals(arg, "--in-memory", StringComparison.OrdinalIgnoreCase)) == true;
        string? configuredMode = PropertyUtil.GetPropertyString("MatchArena:Mode");
        inMemoryMode |= string.Equals(configuredMode, "InMemory", StringComparison.OrdinalIgnoreCase);

        if (inMemoryMode)
        {
            service = new InMemoryMatchArenaService();
            Console.WriteLine("MatchArena is running in empty in-memory mode.");
        }
        else
        {
            try
            {
                string? connectionString = PropertyUtil.GetPropertyString("ConnectionStrings:MatchArena");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("ConnectionStrings:MatchArena is missing from appsettings.json and MATCHARENA_CONNECTION_STRING is not set.");

                int timeout = int.TryParse(PropertyUtil.GetPropertyString("MatchArena:CommandTimeoutSeconds"), out int configuredTimeout) && configuredTimeout > 0
                    ? configuredTimeout
                    : 30;
                var database = new DBConnection(connectionString, timeout);
                database.EnsureCompatibilitySchema();
                service = new MatchArenaServiceImpl(database);
                Console.WriteLine("MatchArena is running in SQL Server mode.");
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Could not connect to SQL Server: {exception.Message}");
                Console.WriteLine("SQL backed menu actions are unavailable. Option 14 retries the connection; restart with --in-memory to use local mode.");
                Console.WriteLine();
            }
        }

        while (true)
        {
            PrintMenu();
            string? choice = Console.ReadLine()?.Trim();

            if (choice == "0")
            {
                Console.WriteLine("Goodbye.");
                return;
            }

            // The simulation is in memory and can run without SQL Server.
            if (choice == "11")
            {
                await RunSimulationAsync();
                Console.WriteLine();
                continue;
            }

            if (choice == "14")
            {
                if (service is not null)
                {
                    Console.WriteLine("A data service is already active.");
                }
                else
                {
                    try
                    {
                        string? connectionString = PropertyUtil.GetPropertyString("ConnectionStrings:MatchArena");
                        if (string.IsNullOrWhiteSpace(connectionString))
                            throw new InvalidOperationException("ConnectionStrings:MatchArena is missing from appsettings.json and MATCHARENA_CONNECTION_STRING is not set.");
                        int timeout = int.TryParse(PropertyUtil.GetPropertyString("MatchArena:CommandTimeoutSeconds"), out int configuredTimeout) && configuredTimeout > 0 ? configuredTimeout : 30;
                        var database = new DBConnection(connectionString, timeout);
                        database.EnsureCompatibilitySchema();
                        service = new MatchArenaServiceImpl(database);
                        Console.WriteLine("Connected to SQL Server.");
                    }
                    catch (Exception exception)
                    {
                        Console.WriteLine($"Could not connect to SQL Server: {exception.Message}");
                    }
                }
                Console.WriteLine();
                continue;
            }

            if (service is null)
            {
                Console.WriteLine(
                    "No data service is available. Configure SQL Server and choose 14 to retry, or restart with --in-memory.");
                Console.WriteLine();
                continue;
            }

            try
            {
                switch (choice)
                {
                    case "1":
                        Enqueue(service);
                        break;
                    case "2":
                        Dequeue(service);
                        break;
                    case "3":
                        FormMatch(service);
                        break;
                    case "4":
                        SubmitResult(service);
                        break;
                    case "5":
                        UpdateRating(service);
                        break;
                    case "6":
                        ShowLeaderboard(service);
                        break;
                    case "7":
                        BanPlayer(service);
                        break;
                    case "8":
                        UnbanPlayer(service);
                        break;
                    case "9":
                        ShowDashboard(service);
                        break;
                    case "10":
                        ShowPlayersByStatus(service);
                        break;
                    case "15":
                        ShowPlayersByStatusAnalytics(service);
                        break;
                    case "16":
                        ShowQueueDepthByRegion(service);
                        break;
                    case "17":
                        ShowLongWaitingPlayers(service);
                        break;
                    case "18":
                        ShowTopPlayersAnalytics(service);
                        break;
                    case "12":
                        BrowseExistingData(service);
                        break;
                    case "13":
                        UpdateExistingData(service);
                        break;
                    default:
                        Console.WriteLine("Choose a listed option.");
                        break;
                }
            }
            catch (PlayerNotFoundException exception)
            {
                Console.WriteLine($"Player error: {exception.Message}");
            }
            catch (PlayerBannedException exception)
            {
                Console.WriteLine($"Ban error: {exception.Message}");
            }
            catch (RegionUnavailableException exception)
            {
                Console.WriteLine($"Region error: {exception.Message}");
            }
            catch (SqlException exception)
            {
                Console.WriteLine($"SQL Server error: {exception.Message}");
                if (exception.Number == 207)
                    Console.WriteLine("The database schema is missing a required application column. Restart the application so its non-destructive compatibility check can add it, or run sql/06_add_player_ban_metadata.sql in SSMS. Do not rerun sql/01_schema_ddl.sql against an existing database.");
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Error: {exception.Message}");
            }

            Console.WriteLine();
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine("==================================");
        Console.WriteLine(" MatchArena");
        Console.WriteLine("==================================");
        Console.WriteLine("1. Enqueue player");
        Console.WriteLine("2. Dequeue player");
        Console.WriteLine("3. Form match");
        Console.WriteLine("4. Submit match result");
        Console.WriteLine("5. Update player rating");
        Console.WriteLine("6. Show leaderboard");
        Console.WriteLine("7. Ban player");
        Console.WriteLine("8. Unban player");
        Console.WriteLine("9. Show dashboard");
        Console.WriteLine("10. Show players by status");
        Console.WriteLine("11. Run 2,000-player simulation");
        Console.WriteLine("12. Browse / View Existing Data");
        Console.WriteLine("13. Update Existing Data");
        Console.WriteLine("14. Retry SQL Server connection");
        Console.WriteLine("15. GetPlayersByStatus (in-memory analytics)");
        Console.WriteLine("16. GetQueueDepthByRegion (in-memory analytics)");
        Console.WriteLine("17. GetLongWaitingPlayers (in-memory analytics)");
        Console.WriteLine("18. GetTopPlayers (in-memory analytics)");
        Console.WriteLine("0. Exit");
        Console.Write("Option: ");
    }

    private static void Enqueue(IMatchArenaService service)
    {
        string? selected = SelectId(service, IdSelectionKind.EnqueuePlayer, "Player ID");
        if (selected is null) return;
        int playerId = int.Parse(selected);
        string region = SelectRegion();

        long queueId = service.EnqueuePlayer(playerId, region);

        Console.WriteLine($"Player queued. Queue entry ID: {queueId}");
    }

    private static void Dequeue(IMatchArenaService service)
    {
        string? selected = SelectId(service, IdSelectionKind.WaitingQueueEntry, "Queue entry ID");
        if (selected is null) return;
        long queueId = long.Parse(selected);

        service.DequeuePlayer(queueId);

        Console.WriteLine("Queue entry dequeued.");
    }

    private static void FormMatch(IMatchArenaService service)
    {
        string region = SelectRegion();

        Console.WriteLine("1. Ranked");
        Console.WriteLine("2. Casual");

        int choice = ReadInt("Strategy: ", 1, 2);

        MatchmakingStrategy strategy = choice == 1
            ? new RankedStrategy()
            : new CasualStrategy();

        MatchFormation? formation = service.FormMatch(region, strategy);

        if (formation is null)
        {
            Console.WriteLine("No suitable players are currently available.");
            return;
        }

        Console.WriteLine(
            $"Match {formation.MatchId} formed in {formation.Region}.");

        foreach (MatchParticipant participant in formation.Participants)
        {
            Console.WriteLine(
                $"Team {participant.TeamNumber}: Player {participant.PlayerId}, " +
                $"rating {participant.RatingAtMatch}");
        }
    }

    private static string SelectRegion()
    {
        Console.WriteLine("Available regions:");
        for (int index = 0; index < Regions.Length; index++)
        {
            Console.WriteLine($"{index + 1}. {Regions[index]}");
        }

        Console.Write("Region: ");
        string selected = Console.ReadLine()?.Trim() ?? string.Empty;

        if (int.TryParse(selected, out int choice) &&
            choice >= 1 && choice <= Regions.Length)
        {
            return Regions[choice - 1];
        }

        string? matchingRegion = Regions.FirstOrDefault(
            region => region.Equals(selected, StringComparison.OrdinalIgnoreCase));

        return matchingRegion ?? throw new RegionUnavailableException(selected);
    }

    private static void SubmitResult(IMatchArenaService service)
    {
        string? selected = SelectId(service, IdSelectionKind.MatchWithoutResult, "Match ID");
        if (selected is null) return;
        int matchId = int.Parse(selected);
        int winningTeam = ReadInt("Winning team (1 or 2): ", 1, 2);

        service.SubmitMatchResult(matchId, winningTeam);

        Console.WriteLine("Match result submitted.");
    }

    private static void UpdateRating(IMatchArenaService service)
    {
        string? selectedPlayer = SelectId(service, IdSelectionKind.PlayerForRating, "Player ID");
        if (selectedPlayer is null) return;
        int playerId = int.Parse(selectedPlayer);
        ShowSelectedPlayer(service, playerId);
        string? selectedMatch = SelectId(service, IdSelectionKind.CompletedMatchForPlayer, "Completed match ID", playerId);
        if (selectedMatch is null) return;
        int matchId = int.Parse(selectedMatch);
        if (!Confirm("Apply the rating change for this completed match?")) { Console.WriteLine("Update cancelled."); return; }

        int rating = service.UpdateRating(playerId, matchId);

        Console.WriteLine($"New rating: {rating}");
        ShowSelectedPlayer(service, playerId);
    }

    private static void ShowLeaderboard(IMatchArenaService service)
    {
        string region = SelectRegion();
        int count = ReadInt("Number of players: ", 1, 100);

        IReadOnlyList<LeaderboardEntry> entries =
            service.GetLeaderboardSnapshot(region, count);

        int rank = 1;

        foreach (LeaderboardEntry entry in entries)
        {
            Console.WriteLine(
                $"{rank}. Player {entry.PlayerId}: {entry.Rating}");
            rank++;
        }

        if (entries.Count == 0)
        {
            Console.WriteLine("No leaderboard entries found.");
        }
    }

    private static void BanPlayer(IMatchArenaService service)
    {
        string? selected = SelectId(service, IdSelectionKind.BannablePlayer, "Player ID");
        if (selected is null) return;
        int playerId = int.Parse(selected);
        ShowSelectedPlayer(service, playerId);

        Console.Write("Ban duration in seconds (-1 for permanent): ");

        if (!int.TryParse(Console.ReadLine(), out int seconds) ||
            (seconds != -1 && seconds <= 0))
        {
            throw new ArgumentException(
                "Enter a positive number of seconds or -1.");
        }

        TimeSpan duration = seconds == -1
            ? Timeout.InfiniteTimeSpan
            : TimeSpan.FromSeconds(seconds);

        string reason = ReadText("Reason: ");

        if (!Confirm("Save this ban?")) { Console.WriteLine("Ban cancelled."); return; }

        service.BanPlayer(playerId, duration, reason);

        Console.WriteLine("Player banned.");
        ShowSelectedPlayer(service, playerId);
    }

    private static void UnbanPlayer(IMatchArenaService service)
    {
        string? selected = SelectId(service, IdSelectionKind.BannedPlayer, "Player ID");
        if (selected is null) return;
        int playerId = int.Parse(selected);
        ShowSelectedPlayer(service, playerId);
        if (!Confirm("Remove this player's ban?")) { Console.WriteLine("Unban cancelled."); return; }

        service.UnbanPlayer(playerId);

        Console.WriteLine("Player unbanned.");
        ShowSelectedPlayer(service, playerId);
    }

    private static string? SelectId(IMatchArenaService service, IdSelectionKind kind, string prompt, int? relatedPlayerId = null)
    {
        Console.WriteLine(service is InMemoryMatchArenaService ? "Available records (in-memory data):" : "Available records (SQL Server data):");
        return new IdSelectionPrompt(Console.In, Console.Out).Select(service, kind, prompt, relatedPlayerId);
    }

    private static void ShowSelectedPlayer(IMatchArenaService service, int playerId)
    {
        DataPage page = service.Browse(BrowseEntity.Player, 1, 500, playerId.ToString());
        DataRow? row = page.Rows.FirstOrDefault(r => r.Key == playerId.ToString());
        if (row is null) throw new PlayerNotFoundException(playerId);
        Console.WriteLine("Current saved player values:");
        foreach (var pair in row.Values) Console.WriteLine($"  {pair.Key}: {pair.Value}");
        Console.WriteLine("Rating, status and ban state are changed only through their domain actions.");
    }

    private static bool Confirm(string prompt)
    {
        Console.Write($"{prompt} [y/N]: ");
        return string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);
    }

    private static void BrowseExistingData(IMatchArenaService service)
    {
        BrowseEntity[] entities = Enum.GetValues<BrowseEntity>();
        for (int i = 0; i < entities.Length; i++) Console.WriteLine($"{i + 1}. {entities[i]}");
        Console.WriteLine("PlayerBan is stored in Player and has no separate table.");
        int choice = ReadInt("Table: ", 1, entities.Length);
        BrowseEntity entity = entities[choice - 1];
        string search = string.Empty;
        int page = 1;
        const int size = 20;
        while (true)
        {
            DataPage result = service.Browse(entity, page, size, string.IsNullOrEmpty(search) ? null : search);
            int pages = Math.Max(1, (result.TotalCount + size - 1) / size);
            page = Math.Clamp(page, 1, pages);
            Console.WriteLine($"{entity}: total {result.TotalCount}, page {page}/{pages} (page size {size})");
            foreach (DataRow row in result.Rows)
                Console.WriteLine(string.Join(" | ", row.Values.Select(v => $"{v.Key}={v.Value}")) + (row.ViewOnly ? " [view only]" : ""));
            if (result.TotalCount == 0) Console.WriteLine("No matching records.");
            Console.Write("[N]ext, [P]revious, [S]earch, [A]ll, [Q]uit: ");
            string action = Console.ReadLine()?.Trim().ToUpperInvariant() ?? "Q";
            if (action == "N" && page < pages) page++;
            else if (action == "P" && page > 1) page--;
            else if (action == "S")
            {
                DataPage preview = service.Browse(entity, 1, 5);
                Console.WriteLine($"\nPreview of {entity} (showing up to {preview.Rows.Count} of {preview.TotalCount} records):");
                if (preview.TotalCount == 0)
                {
                    Console.WriteLine("  (No records in this table yet)");
                }
                else
                {
                    foreach (DataRow row in preview.Rows)
                        Console.WriteLine("  " + string.Join(" | ", row.Values.Select(v => $"{v.Key}={v.Value}")));
                }

                Console.Write("Search term (Enter to clear): ");
                search = Console.ReadLine()?.Trim() ?? string.Empty;
                page = 1;
            }
            else if (action == "A")
            {
                Console.WriteLine($"All rows ({result.TotalCount}):");
                for (int allPage = 1; allPage <= pages; allPage++)
                {
                    DataPage all = service.Browse(entity, allPage, 500, string.IsNullOrEmpty(search) ? null : search);
                    foreach (DataRow row in all.Rows) Console.WriteLine(string.Join(" | ", row.Values.Select(v => $"{v.Key}={v.Value}")));
                }
                return;
            }
            else return;
        }
    }

    private static void UpdateExistingData(IMatchArenaService service)
    {
        Console.WriteLine("1. Update player rating through completed match");
        Console.WriteLine("2. Ban player");
        Console.WriteLine("3. Unban player");
        int action = ReadInt("Update action: ", 1, 3);
        if (action == 1) UpdateRating(service);
        else if (action == 2) BanPlayer(service);
        else UnbanPlayer(service);
    }

    private static void ShowDashboard(IMatchArenaService service)
    {
        IReadOnlyDictionary<string, int> depths =
            service.GetQueueDepthByRegion();

        IReadOnlyList<QueueRegionAnalytics> analytics =
            service.GetQueueAnalytics();

        Dictionary<string, QueueRegionAnalytics> byRegion =
            analytics.ToDictionary(
                item => item.Region,
                StringComparer.OrdinalIgnoreCase);

        foreach (string region in Regions)
        {
            int depth = depths.TryGetValue(region, out int value)
                ? value
                : 0;

            TimeSpan averageWait =
                byRegion.TryGetValue(region, out QueueRegionAnalytics? item)
                    ? item.AverageWait
                    : TimeSpan.Zero;

            Console.WriteLine(
                $"{region}: depth {depth}, average wait " +
                $"{averageWait.TotalSeconds:F1} seconds");
        }

        Console.WriteLine(
            $"Matches formed in the last minute: " +
            $"{service.GetMatchesFormedLastMinute()}");

        foreach (string region in Regions)
        {
            Console.WriteLine($"\nTop players: {region}");

            IReadOnlyList<LeaderboardEntry> top =
                service.GetLeaderboardSnapshot(region, 10);

            foreach (LeaderboardEntry entry in top)
            {
                Console.WriteLine(
                    $"Player {entry.PlayerId}: rating {entry.Rating}");
            }
        }
    }

    private static void ShowPlayersByStatus(IMatchArenaService service)
    {
        string status = ReadText(
            "Status (Active, Queued, InMatch, Banned): ");

        IReadOnlyList<Player> players =
            service.GetPlayersByStatus(status);

        foreach (Player player in players)
        {
            Console.WriteLine(
                $"{player.PlayerId}: {player.Username}, " +
                $"{player.Region}, rating {player.Rating}");
        }

        Console.WriteLine($"Total: {players.Count}");
    }

    private static InMemoryMatchArenaService? GetInMemoryAnalyticsService(IMatchArenaService service)
    {
        if (service is InMemoryMatchArenaService inMemory)
        {
            return inMemory;
        }

        Console.WriteLine("These analytics options require in-memory mode. Restart with --in-memory.");
        return null;
    }

    private static void ShowPlayersByStatusAnalytics(IMatchArenaService service)
    {
        InMemoryMatchArenaService? inMemory = GetInMemoryAnalyticsService(service);
        if (inMemory is null) return;

        string status = ReadText("Status (Active, Queued, InMatch, Banned): ");
        IReadOnlyList<Player> players = inMemory.GetPlayersByStatus(status);

        foreach (Player player in players)
        {
            Console.WriteLine($"{player.PlayerId}: {player.Username}, {player.Region}, rating {player.Rating}");
        }

        Console.WriteLine($"Total: {players.Count}");
    }

    private static void ShowQueueDepthByRegion(IMatchArenaService service)
    {
        InMemoryMatchArenaService? inMemory = GetInMemoryAnalyticsService(service);
        if (inMemory is null) return;

        IReadOnlyDictionary<string, int> depths = inMemory.GetQueueDepthByRegion();
        foreach (string region in Regions)
        {
            Console.WriteLine($"{region}: {depths.GetValueOrDefault(region)} waiting players");
        }
    }

    private static void ShowLongWaitingPlayers(IMatchArenaService service)
    {
        InMemoryMatchArenaService? inMemory = GetInMemoryAnalyticsService(service);
        if (inMemory is null) return;

        int minutes = ReadInt("Minimum wait in minutes: ", 0, 1440);
        IReadOnlyList<MatchmakingQueue> entries =
            inMemory.GetLongWaitingPlayers(DateTime.UtcNow, TimeSpan.FromMinutes(minutes));

        foreach (MatchmakingQueue entry in entries)
        {
            Console.WriteLine($"Queue {entry.QueueEntryId}: player {entry.PlayerId}, {entry.Region}, waiting since {entry.JoinedAt:O}");
        }

        Console.WriteLine($"Total: {entries.Count}");
    }

    private static void ShowTopPlayersAnalytics(IMatchArenaService service)
    {
        InMemoryMatchArenaService? inMemory = GetInMemoryAnalyticsService(service);
        if (inMemory is null) return;

        int topN = ReadInt("Number of players: ", 1, 100);
        IReadOnlyList<Player> players = inMemory.GetTopPlayers(topN);

        for (int index = 0; index < players.Count; index++)
        {
            Player player = players[index];
            Console.WriteLine($"{index + 1}. {player.PlayerId}: {player.Username}, rating {player.Rating}");
        }

        if (players.Count == 0) Console.WriteLine("No players found.");
    }

    private static async Task RunSimulationAsync()
    {
        var inMemoryService = new InMemoryMatchArenaService();
        var pipeline = new MatchmakingPipeline(inMemoryService);

        Console.WriteLine("Running simulation...");

        SimulationResult result =
            await pipeline.RunSimulationAsync(2000, 4, 8);

        Console.WriteLine($"Players produced: {result.PlayersProduced}");
        Console.WriteLine($"Players notified: {result.PlayersNotifiedOfMatch}");
        Console.WriteLine($"Matches formed: {result.MatchesFormed}");
        Console.WriteLine(
            $"Total time: {result.TotalElapsed.TotalSeconds:F2} seconds");
        Console.WriteLine(
            $"Maximum match latency: " +
            $"{result.MaximumMatchLatency.TotalSeconds:F2} seconds");
    }

    private static string ReadText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? value = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }

            Console.WriteLine("A value is required.");
        }
    }

    private static int ReadInt(
        string prompt,
        int minimum,
        int maximum)
    {
        while (true)
        {
            Console.Write(prompt);

            if (int.TryParse(Console.ReadLine(), out int value) &&
                value >= minimum &&
                value <= maximum)
            {
                return value;
            }

            Console.WriteLine(
                $"Enter a number from {minimum} to {maximum}.");
        }
    }

}
