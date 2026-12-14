using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MatchArenaApp.Entity;
using MatchArenaApp.Exceptions;
using MatchArenaApp.Services.Analytics;
using MatchArenaApp.Util;
using Microsoft.Data.SqlClient;

namespace MatchArenaApp.Dao;

public sealed class SqlMatchArenaDao : IMatchArenaDao
{
    private readonly DBConnection _db;

    public SqlMatchArenaDao(DBConnection db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public MatchArenaApp.Services.DataPage Browse(MatchArenaApp.Services.BrowseEntity entity, int page, int pageSize, string? search = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 500) throw new ArgumentOutOfRangeException(nameof(page));
        string table = entity switch
        {
            MatchArenaApp.Services.BrowseEntity.Player => "Player",
            MatchArenaApp.Services.BrowseEntity.MatchmakingQueue => "MatchmakingQueue",
            MatchArenaApp.Services.BrowseEntity.Matche => "Matche",
            MatchArenaApp.Services.BrowseEntity.MatchParticipant => "MatchParticipant",
            MatchArenaApp.Services.BrowseEntity.MatchResult => "MatchResult",
            MatchArenaApp.Services.BrowseEntity.LeaderboardEntry => "LeaderboardEntry",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
        string order = entity switch
        {
            MatchArenaApp.Services.BrowseEntity.Player => "PlayerId",
            MatchArenaApp.Services.BrowseEntity.MatchmakingQueue => "QueueEntryId",
            MatchArenaApp.Services.BrowseEntity.Matche => "MatchId",
            MatchArenaApp.Services.BrowseEntity.MatchParticipant => "MatchParticipantId",
            MatchArenaApp.Services.BrowseEntity.MatchResult => "MatchResultId",
            _ => "LeaderboardEntryId"
        };
        string columns = entity switch
        {
            MatchArenaApp.Services.BrowseEntity.Player => "PlayerId, Username, Region, Rating, Status, BanExpiresAt, BanReason, CreatedAt",
            MatchArenaApp.Services.BrowseEntity.MatchmakingQueue => "QueueEntryId, PlayerId, Region, GameMode, RatingAtJoin, JoinedAt, Status, MatchId",
            MatchArenaApp.Services.BrowseEntity.Matche => "MatchId, Region, Status, COALESCE((SELECT STRING_AGG(p.Username, ', ') WITHIN GROUP (ORDER BY p.Username) FROM dbo.MatchParticipant AS mp JOIN dbo.Player AS p ON p.PlayerId = mp.PlayerId WHERE mp.MatchId = Matche.MatchId AND mp.TeamNumber = 1), '') AS [Team 1], COALESCE((SELECT STRING_AGG(p.Username, ', ') WITHIN GROUP (ORDER BY p.Username) FROM dbo.MatchParticipant AS mp JOIN dbo.Player AS p ON p.PlayerId = mp.PlayerId WHERE mp.MatchId = Matche.MatchId AND mp.TeamNumber = 2), '') AS [Team 2], FormedAt",
            MatchArenaApp.Services.BrowseEntity.MatchParticipant => "MatchParticipantId, MatchId, PlayerId, TeamNumber, RatingAtMatch, JoinedAt",
            MatchArenaApp.Services.BrowseEntity.MatchResult => "MatchResultId, MatchId, WinningTeam, RecordedAt",
            _ => "LeaderboardEntryId, PlayerId, Region, Rating, UpdatedAt"
        };
        string? filter = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        string predicate = entity switch
        {
            MatchArenaApp.Services.BrowseEntity.Player => "(CONVERT(nvarchar(4000), PlayerId) LIKE @like OR Username LIKE @like OR Region LIKE @like OR Status LIKE @like)",
            MatchArenaApp.Services.BrowseEntity.MatchmakingQueue => "(CONVERT(nvarchar(4000), QueueEntryId) LIKE @like OR CONVERT(nvarchar(4000), PlayerId) LIKE @like OR Region LIKE @like OR GameMode LIKE @like OR Status LIKE @like)",
            MatchArenaApp.Services.BrowseEntity.Matche => "(CONVERT(nvarchar(4000), MatchId) LIKE @like OR Region LIKE @like OR Status LIKE @like)",
            MatchArenaApp.Services.BrowseEntity.MatchParticipant => "(CONVERT(nvarchar(4000), MatchParticipantId) LIKE @like OR CONVERT(nvarchar(4000), MatchId) LIKE @like OR CONVERT(nvarchar(4000), PlayerId) LIKE @like)",
            MatchArenaApp.Services.BrowseEntity.MatchResult => "(CONVERT(nvarchar(4000), MatchResultId) LIKE @like OR CONVERT(nvarchar(4000), MatchId) LIKE @like)",
            _ => "(CONVERT(nvarchar(4000), LeaderboardEntryId) LIKE @like OR CONVERT(nvarchar(4000), PlayerId) LIKE @like OR Region LIKE @like)"
        };
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand count = connection.CreateCommand();
        count.CommandText = $"SELECT COUNT_BIG(1) FROM dbo.{table} WHERE {predicate}";
        count.Parameters.AddWithValue("@like", filter is null ? "%" : "%" + filter + "%");
        int total = checked((int)Convert.ToInt64(count.ExecuteScalar()));
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT {columns} FROM dbo.{table} WHERE {predicate} ORDER BY {order} OFFSET @offset ROWS FETCH NEXT @take ROWS ONLY";
        cmd.Parameters.AddWithValue("@like", filter is null ? "%" : "%" + filter + "%");
        cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
        cmd.Parameters.AddWithValue("@take", pageSize);
        var rows = new List<MatchArenaApp.Services.DataRow>();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var values = new Dictionary<string, string>();
            for (int i = 0; i < reader.FieldCount; i++) values[reader.GetName(i)] = reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture) ?? "";
            string key = values[order];
            rows.Add(new MatchArenaApp.Services.DataRow(key, values, entity != MatchArenaApp.Services.BrowseEntity.Player));
        }
        return new MatchArenaApp.Services.DataPage(rows, total, page, pageSize);
    }

    public async Task<Player?> GetPlayerByIdAsync(int id, CancellationToken ct = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT PlayerId, Username, Region, Rating, Status, CreatedAt FROM dbo.Player WHERE PlayerId = @id";
        cmd.Parameters.AddWithValue("@id", id);

        using SqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new Player(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.GetString(4),
            reader.GetDateTime(5));
    }

    private async Task<bool> ExistsAsync(string sql, int id, CancellationToken ct)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public Task<bool> IsPlayerBannedAsync(int id, CancellationToken ct = default)
        => ExistsAsync("SELECT COUNT(1) FROM dbo.Player WHERE PlayerId = @id AND Status = 'Banned' AND (BanExpiresAt IS NULL OR BanExpiresAt > SYSUTCDATETIME())", id, ct);

    public Task<bool> IsPlayerQueuedAsync(int id, CancellationToken ct = default)
        => ExistsAsync("SELECT COUNT(1) FROM MatchmakingQueue WHERE PlayerId = @id AND Status = 'Waiting'", id, ct);

    public async Task AddToQueueAsync(int id, string region, string gameMode, CancellationToken ct = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        // MatchArenaDB stores the player's rating at queue time, but the
        // deployed queue schema predates GameMode and supports only Default.
        cmd.CommandText = """
            INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin, Status, JoinedAt, GameMode)
            SELECT @id, @region, Rating, 'Waiting', SYSUTCDATETIME()
                   , @gameMode
            FROM dbo.Player
            WHERE PlayerId = @id
            """;
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@region", region);
        cmd.Parameters.AddWithValue("@gameMode", gameMode);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task RemoveFromQueueAsync(int id, CancellationToken ct = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE MatchmakingQueue SET Status = 'Dequeued' WHERE PlayerId = @id AND Status = 'Waiting'";
        cmd.Parameters.AddWithValue("@id", id);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<MatchmakingQueue>> GetQueueAsync(string region, string gameMode, CancellationToken ct = default)
    {
        var list = new List<MatchmakingQueue>();
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT QueueEntryId, PlayerId, Region, RatingAtJoin, JoinedAt, Status, MatchId
            FROM dbo.MatchmakingQueue
            WHERE Region = @region AND GameMode = @gameMode AND Status = 'Waiting'
            ORDER BY JoinedAt
            """;
        cmd.Parameters.AddWithValue("@region", region);
        cmd.Parameters.AddWithValue("@gameMode", gameMode);

        using SqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new MatchmakingQueue(
                reader.GetInt64(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetDateTime(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6)));
        }

        return list;
    }

    public async Task SaveMatchFormationAsync(MatchFormation formation, CancellationToken ct = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction();

        try
        {
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "INSERT INTO Matche (MatchId, Region, FormedAt, Status) VALUES (@id, @r, @at, 'Formed')";
                cmd.Parameters.AddWithValue("@id", formation.MatchId);
                cmd.Parameters.AddWithValue("@r", formation.Region);
                cmd.Parameters.AddWithValue("@at", formation.FormedAt);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            foreach (MatchParticipant participant in formation.Participants)
            {
                using SqlCommand cmd = connection.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    INSERT INTO MatchParticipant (MatchId, PlayerId, TeamNumber, RatingAtMatch, JoinedAt)
                    VALUES (@m, @p, @team, @rating, @at);

                    UPDATE MatchmakingQueue
                    SET Status = 'Matched', MatchId = @m
                    WHERE PlayerId = @p AND GameMode = 'Default' AND Status = 'Waiting';

                    UPDATE Player
                    SET Status = 'InMatch'
                    WHERE PlayerId = @p;
                    """;
                cmd.Parameters.AddWithValue("@m", formation.MatchId);
                cmd.Parameters.AddWithValue("@p", participant.PlayerId);
                cmd.Parameters.AddWithValue("@team", participant.TeamNumber);
                cmd.Parameters.AddWithValue("@rating", participant.RatingAtMatch);
                cmd.Parameters.AddWithValue("@at", participant.JoinedAt);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public Task<bool> MatchExistsAsync(int id, CancellationToken ct = default)
        => ExistsAsync("SELECT COUNT(1) FROM Matche WHERE MatchId = @id", id, ct);

    public Task<bool> ResultExistsAsync(int id, CancellationToken ct = default)
        => ExistsAsync("SELECT COUNT(1) FROM MatchResult WHERE MatchId = @id", id, ct);

    public async Task SaveResultAndRatingsAsync(
        int id,
        MatchResult result,
        IReadOnlyDictionary<int, int> ratings,
        CancellationToken ct = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction();

        try
        {
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    INSERT INTO MatchResult (MatchId, WinningTeam, RecordedAt)
                    VALUES (@id, @team, @at);

                    UPDATE Matche
                    SET Status = 'Completed'
                    WHERE MatchId = @id;

                    UPDATE p
                    SET Status = 'Active'
                    FROM dbo.Player AS p
                    INNER JOIN dbo.MatchParticipant AS mp ON mp.PlayerId = p.PlayerId
                    WHERE mp.MatchId = @id AND p.Status = 'InMatch';
                    """;
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@team", result.WinningTeam);
                cmd.Parameters.AddWithValue("@at", result.RecordedAt);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            foreach (KeyValuePair<int, int> entry in ratings)
            {
                using SqlCommand cmd = connection.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    UPDATE Player
                    SET Rating = @rating
                    WHERE PlayerId = @id;

                    UPDATE LeaderboardEntry
                    SET Rating = @rating, UpdatedAt = SYSUTCDATETIME()
                    WHERE PlayerId = @id;
                    """;
                cmd.Parameters.AddWithValue("@id", entry.Key);
                cmd.Parameters.AddWithValue("@rating", entry.Value);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(
        string? region,
        int count,
        CancellationToken ct = default)
    {
        var list = new List<LeaderboardEntry>();
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT TOP (@count) LeaderboardEntryId, PlayerId, Region, Rating, UpdatedAt
            FROM LeaderboardEntry
            WHERE (@region IS NULL OR Region = @region)
            ORDER BY Rating DESC, PlayerId
            """;
        cmd.Parameters.AddWithValue("@count", count);
        cmd.Parameters.AddWithValue("@region", (object?)region ?? DBNull.Value);

        using SqlDataReader reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new LeaderboardEntry(
                reader.GetInt64(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetDateTime(4)));
        }

        return list;
    }

    public long EnqueuePlayer(int playerId, string region)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            int rating;
            string status;
            DateTime? banExpires;

            using (SqlCommand check = connection.CreateCommand())
            {
                check.Transaction = transaction;
                check.CommandText = "SELECT Rating, Status, BanExpiresAt FROM dbo.Player WITH (UPDLOCK, HOLDLOCK) WHERE PlayerId = @id";
                check.Parameters.AddWithValue("@id", playerId);

                using SqlDataReader reader = check.ExecuteReader();
                if (!reader.Read())
                {
                    throw new PlayerNotFoundException(playerId);
                }

                rating = reader.GetInt32(0);
                status = reader.GetString(1);
                banExpires = reader.IsDBNull(2) ? null : reader.GetDateTime(2);
            }

            if (status == "Banned" && (banExpires is null || banExpires > DateTime.UtcNow))
            {
                throw new PlayerBannedException(playerId);
            }

            if (status == "Banned")
            {
                using SqlCommand clearExpiredBan = connection.CreateCommand();
                clearExpiredBan.Transaction = transaction;
                clearExpiredBan.CommandText = "UPDATE dbo.Player SET Status = 'Active', BanExpiresAt = NULL, BanReason = NULL WHERE PlayerId = @id";
                clearExpiredBan.Parameters.AddWithValue("@id", playerId);
                clearExpiredBan.ExecuteNonQuery();
            }

            using (SqlCommand exists = connection.CreateCommand())
            {
                exists.Transaction = transaction;
                exists.CommandText = "SELECT COUNT(1) FROM MatchmakingQueue WHERE PlayerId = @id AND Status = 'Waiting'";
                exists.Parameters.AddWithValue("@id", playerId);

                if (Convert.ToInt32(exists.ExecuteScalar()) > 0)
                {
                    throw new InvalidOperationException("Player is already queued.");
                }
            }

            long queueId;
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    INSERT INTO MatchmakingQueue (PlayerId, Region, RatingAtJoin, Status, JoinedAt)
                    OUTPUT INSERTED.QueueEntryId
                    VALUES (@id, @region, @rating, 'Waiting', SYSUTCDATETIME())
                    """;
                cmd.Parameters.AddWithValue("@id", playerId);
                cmd.Parameters.AddWithValue("@region", region);
                cmd.Parameters.AddWithValue("@rating", rating);
                queueId = Convert.ToInt64(cmd.ExecuteScalar());
            }

            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "UPDATE Player SET Region = @region, Status = 'Queued' WHERE PlayerId = @id";
                cmd.Parameters.AddWithValue("@region", region);
                cmd.Parameters.AddWithValue("@id", playerId);
                cmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return queueId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void DequeueEntry(long queueId)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction();

        using SqlCommand cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = """
            UPDATE MatchmakingQueue
            SET Status = 'Dequeued'
            OUTPUT INSERTED.PlayerId
            WHERE QueueEntryId = @id AND Status = 'Waiting'
            """;
        cmd.Parameters.AddWithValue("@id", queueId);

        object? player = cmd.ExecuteScalar();
        if (player is null)
        {
            throw new KeyNotFoundException("Waiting queue entry was not found.");
        }

        using SqlCommand update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = "UPDATE Player SET Status = 'Active' WHERE PlayerId = @id";
        update.Parameters.AddWithValue("@id", Convert.ToInt32(player));
        update.ExecuteNonQuery();

        transaction.Commit();
    }

    public MatchFormation? FormMatch(string region, MatchmakingStrategy strategy)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            using (SqlCommand appLock = connection.CreateCommand())
            {
                appLock.Transaction = transaction;
                appLock.CommandText = """
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock
                        @Resource = @resource,
                        @LockMode = 'Exclusive',
                        @LockOwner = 'Transaction',
                        @LockTimeout = 10000;
                    SELECT @result;
                    """;
                appLock.Parameters.AddWithValue("@resource", "MatchArena:region:" + region);

                if (Convert.ToInt32(appLock.ExecuteScalar()) < 0)
                {
                    throw new TimeoutException("Could not lock matchmaking region.");
                }
            }

            var queue = new List<MatchmakingQueue>();
            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    SELECT QueueEntryId, PlayerId, Region, RatingAtJoin, JoinedAt, Status, MatchId
                    FROM dbo.MatchmakingQueue WITH (UPDLOCK, HOLDLOCK, ROWLOCK)
                    WHERE Region = @region AND GameMode = 'Default' AND Status = 'Waiting'
                    ORDER BY JoinedAt
                    """;
                cmd.Parameters.AddWithValue("@region", region);

                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    queue.Add(new MatchmakingQueue(
                        reader.GetInt64(0),
                        reader.GetInt32(1),
                        reader.GetString(2),
                        reader.GetInt32(3),
                        reader.GetDateTime(4),
                        reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetInt32(6)));
                }
            }

            var chosen = new List<MatchmakingQueue>();
            foreach (MatchmakingQueue q in queue)
            {
                if (chosen.Count >= 8)
                {
                    break;
                }

                var trial = chosen.Append(q).ToArray();
                if (trial.Length == 1 || strategy.CanMatch(trial.Select(x => x.RatingAtJoin).ToArray(), DateTime.UtcNow - trial.Min(x => x.JoinedAt)))
                {
                    chosen.Add(q);
                }
            }

            if (chosen.Count < 2 || chosen.Count % 2 != 0)
            {
                transaction.Rollback();
                return null;
            }

            int matchId;
            DateTime formed = DateTime.UtcNow;

            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = "INSERT INTO Matche (Region, FormedAt, Status) OUTPUT INSERTED.MatchId VALUES (@region, @at, 'Formed')";
                cmd.Parameters.AddWithValue("@region", region);
                cmd.Parameters.AddWithValue("@at", formed);
                matchId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            var ordered = chosen.OrderBy(x => x.RatingAtJoin).ToArray();
            var participants = ordered
                .Select((q, i) => new MatchParticipant(i + 1, matchId, q.PlayerId, (byte)(i % 2 + 1), q.RatingAtJoin, formed))
                .ToArray();
            var formation = new MatchFormation(matchId, region, formed, participants);

            foreach (MatchParticipant p in participants)
            {
                using SqlCommand cmd = connection.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    INSERT INTO MatchParticipant (MatchId, PlayerId, TeamNumber, RatingAtMatch, JoinedAt)
                    VALUES (@match, @player, @team, @rating, @at);

                    UPDATE MatchmakingQueue
                    SET Status = 'Matched', MatchId = @match
                    WHERE PlayerId = @player AND Region = @region AND GameMode = 'Default' AND Status = 'Waiting';

                    UPDATE Player
                    SET Status = 'InMatch'
                    WHERE PlayerId = @player;
                    """;
                cmd.Parameters.AddWithValue("@match", matchId);
                cmd.Parameters.AddWithValue("@player", p.PlayerId);
                cmd.Parameters.AddWithValue("@team", p.TeamNumber);
                cmd.Parameters.AddWithValue("@rating", p.RatingAtMatch);
                cmd.Parameters.AddWithValue("@at", p.JoinedAt);
                cmd.Parameters.AddWithValue("@region", region);
                cmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return formation;
        }
        catch
        {
            try
            {
                transaction.Rollback();
            }
            catch
            {
                // Ignore secondary rollback errors
            }

            throw;
        }
    }

    public void SubmitResult(int matchId, int winningTeam)
    {
        if (winningTeam is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(nameof(winningTeam));
        }

        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction();

        try
        {
            using SqlCommand cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM Matche WITH (UPDLOCK, HOLDLOCK) WHERE MatchId = @id AND Status = 'Formed')
                BEGIN
                    THROW 50001, 'Match not found or not active.', 1;
                END

                INSERT INTO dbo.MatchResult (MatchId, WinningTeam, RecordedAt)
                VALUES (@id, @team, SYSUTCDATETIME());

                UPDATE Matche
                SET Status = 'Completed'
                WHERE MatchId = @id;

                UPDATE p
                SET Status = 'Active'
                FROM dbo.Player AS p
                INNER JOIN dbo.MatchParticipant AS mp ON mp.PlayerId = p.PlayerId
                WHERE mp.MatchId = @id AND p.Status = 'InMatch';
                """;
            cmd.Parameters.AddWithValue("@id", matchId);
            cmd.Parameters.AddWithValue("@team", winningTeam);
            cmd.ExecuteNonQuery();

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public int UpdateRating(int playerId, int matchId)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlTransaction transaction = connection.BeginTransaction();

        try
        {
            int rating;
            int team;
            int winning;

            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    SELECT p.Rating, mp.TeamNumber, mr.WinningTeam
                    FROM Player p
                    JOIN MatchParticipant mp ON mp.PlayerId = p.PlayerId
                    JOIN MatchResult mr ON mr.MatchId = mp.MatchId
                    WHERE p.PlayerId = @player AND mp.MatchId = @match
                    """;
                cmd.Parameters.AddWithValue("@player", playerId);
                cmd.Parameters.AddWithValue("@match", matchId);

                using SqlDataReader reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    throw new KeyNotFoundException("Player or completed match was not found.");
                }

                rating = reader.GetInt32(0);
                team = reader.GetByte(1);
                winning = reader.GetByte(2);
            }

            int delta = team == winning ? 16 : -16;
            int updated = Math.Clamp(rating + delta, 0, 5000);

            using (SqlCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = """
                    UPDATE Player
                    SET Rating = @rating
                    WHERE PlayerId = @player;

                    IF EXISTS (SELECT 1 FROM LeaderboardEntry WHERE PlayerId = @player)
                        UPDATE LeaderboardEntry
                        SET Rating = @rating, UpdatedAt = SYSUTCDATETIME()
                        WHERE PlayerId = @player;
                    ELSE
                        INSERT INTO LeaderboardEntry (PlayerId, Region, Rating, UpdatedAt)
                        SELECT PlayerId, Region, @rating, SYSUTCDATETIME()
                        FROM Player
                        WHERE PlayerId = @player;
                    """;
                cmd.Parameters.AddWithValue("@player", playerId);
                cmd.Parameters.AddWithValue("@rating", updated);
                cmd.ExecuteNonQuery();
            }

            transaction.Commit();
            return updated;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void SetPlayerStatus(int playerId, string status)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Player SET Status = @status WHERE PlayerId = @id";
        cmd.Parameters.AddWithValue("@status", status);
        cmd.Parameters.AddWithValue("@id", playerId);

        if (cmd.ExecuteNonQuery() == 0)
        {
            throw new PlayerNotFoundException(playerId);
        }
    }

    public void SetBan(int playerId, TimeSpan duration, string reason)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE dbo.Player
            SET Status = 'Banned',
                BanExpiresAt = @expiresAt,
                BanReason = @reason
            WHERE PlayerId = @id
            """;
        cmd.Parameters.AddWithValue("@id", playerId);
        cmd.Parameters.AddWithValue("@expiresAt", duration == Timeout.InfiniteTimeSpan
            ? DBNull.Value
            : DateTime.UtcNow.Add(duration));
        cmd.Parameters.AddWithValue("@reason", string.IsNullOrWhiteSpace(reason) ? DBNull.Value : reason.Trim());

        if (cmd.ExecuteNonQuery() == 0)
        {
            throw new PlayerNotFoundException(playerId);
        }
    }

    public void ClearBan(int playerId)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE dbo.Player SET Status = 'Active', BanExpiresAt = NULL, BanReason = NULL WHERE PlayerId = @id";
        cmd.Parameters.AddWithValue("@id", playerId);

        if (cmd.ExecuteNonQuery() == 0)
        {
            throw new PlayerNotFoundException(playerId);
        }
    }

    public Task<int> UpdateRatingAsync(int playerId, int matchId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(UpdateRating(playerId, matchId));
    }

    public Task SetPlayerBanAsync(int playerId, DateTime? expiresAt, string reason, CancellationToken cancellationToken = default)
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE dbo.Player
            SET Status = 'Banned', BanExpiresAt = @expiresAt, BanReason = @reason
            WHERE PlayerId = @id
            """;
        cmd.Parameters.AddWithValue("@id", playerId);
        cmd.Parameters.AddWithValue("@expiresAt", (object?)expiresAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@reason", string.IsNullOrWhiteSpace(reason) ? DBNull.Value : reason.Trim());

        if (cmd.ExecuteNonQuery() == 0)
        {
            throw new PlayerNotFoundException(playerId);
        }

        return Task.CompletedTask;
    }

    public Task ClearPlayerBanAsync(int playerId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ClearBan(playerId);
        return Task.CompletedTask;
    }

    public IReadOnlyDictionary<string, int> GetQueueDepths()
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Region, COUNT(1) FROM MatchmakingQueue WHERE Status = 'Waiting' GROUP BY Region";

        using SqlDataReader reader = cmd.ExecuteReader();
        var depths = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            depths[reader.GetString(0)] = reader.GetInt32(1);
        }

        return depths;
    }

    public IReadOnlyList<QueueRegionAnalytics> GetQueueWaits()
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Region, AVG(CAST(DATEDIFF_BIG(MILLISECOND, JoinedAt, SYSUTCDATETIME()) AS float))
            FROM MatchmakingQueue
            WHERE Status = 'Waiting'
            GROUP BY Region
            """;

        using SqlDataReader reader = cmd.ExecuteReader();
        var analytics = new List<QueueRegionAnalytics>();
        while (reader.Read())
        {
            analytics.Add(new QueueRegionAnalytics(
                reader.GetString(0),
                TimeSpan.FromMilliseconds(reader.GetDouble(1))));
        }

        return analytics;
    }

    public int GetMatchesLastMinute()
    {
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Matche WHERE FormedAt >= DATEADD(MINUTE, -1, SYSUTCDATETIME())";

        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public IReadOnlyList<Player> GetPlayersByStatus(string status)
    {
        var players = new List<Player>();
        using SqlConnection connection = _db.OpenConnection();
        using SqlCommand cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT PlayerId, Username, Region, Rating, Status, CreatedAt FROM Player WHERE Status = @status ORDER BY PlayerId";
        cmd.Parameters.AddWithValue("@status", status);

        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            players.Add(new Player(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetDateTime(5)));
        }

        return players;
    }
}
