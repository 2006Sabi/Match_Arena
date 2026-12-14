USE MatchArenaDB;
GO

PRINT '--- 1. TESTING DEFAULT CONSTRAINTS (VALID INSERTS) ---';
IF NOT EXISTS (SELECT 1 FROM dbo.Player WHERE Username = 'DefaultTester')
    INSERT INTO dbo.Player (Username, Region) VALUES ('DefaultTester', 'NA-East');
SELECT Username, Rating, Status FROM dbo.Player WHERE Username = 'DefaultTester';

DECLARE @NewPlayerID INT = (SELECT PlayerId FROM dbo.Player WHERE Username = 'DefaultTester');
IF NOT EXISTS (SELECT 1 FROM dbo.MatchmakingQueue WHERE PlayerId = @NewPlayerID AND Status = 'Waiting')
    INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin) VALUES (@NewPlayerID, 'NA-East', 1000);
SELECT TOP 1 QueueEntryId, PlayerId, JoinedAt, Status FROM dbo.MatchmakingQueue ORDER BY QueueEntryId DESC;
GO

PRINT '--- 2. TESTING UNIQUE CONSTRAINT ON Player.Username ---';
BEGIN TRY
    INSERT INTO dbo.Player (Username, Region, Rating, Status)
    VALUES ('DefaultTester', 'NA-East', 1200, 'Online');
    PRINT 'FAIL: Duplicate username was allowed.';
END TRY
BEGIN CATCH
    PRINT 'PASS: Unique constraint rejected duplicate Username -> ' + ERROR_MESSAGE();
END CATCH;
GO

PRINT '--- 3. TESTING FOREIGN KEY CONSTRAINT ON MatchmakingQueue.PlayerID ---';
BEGIN TRY
    INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin)
    VALUES (99999, 'NA-East', 1500);
    PRINT 'FAIL: Invalid PlayerID was allowed in MatchmakingQueue.';
END TRY
BEGIN CATCH
    PRINT 'PASS: Foreign key rejected non-existent PlayerID -> ' + ERROR_MESSAGE();
END CATCH;
GO

PRINT '--- 4. TESTING FOREIGN KEY CONSTRAINT ON MatchParticipant.MatchID ---';
BEGIN TRY
    INSERT INTO dbo.MatchParticipant (MatchId, PlayerId, TeamNumber, RatingAtMatch)
    VALUES (99999, 1, 1, 1000);
    PRINT 'FAIL: Invalid MatchID was allowed in MatchParticipant.';
END TRY
BEGIN CATCH
    PRINT 'PASS: Foreign key rejected non-existent MatchID -> ' + ERROR_MESSAGE();
END CATCH;
GO

PRINT '--- 5. TESTING FOREIGN KEY CONSTRAINT ON MatchResult.MatchID ---';
BEGIN TRY
    INSERT INTO dbo.MatchResult (MatchId, WinningTeam)
    VALUES (99999, 1);
    PRINT 'FAIL: Invalid MatchID was allowed in MatchResult.';
END TRY
BEGIN CATCH
    PRINT 'PASS: Foreign key rejected non-existent MatchID -> ' + ERROR_MESSAGE();
END CATCH;
GO

PRINT '--- 6. TESTING FOREIGN KEY CONSTRAINT ON LeaderboardEntry.PlayerID ---';
BEGIN TRY
    INSERT INTO dbo.LeaderboardEntry (PlayerId, Region, Rating)
    VALUES (99999, 'NA-East', 1500);
    PRINT 'FAIL: Invalid PlayerID was allowed in LeaderboardEntry.';
END TRY
BEGIN CATCH
    PRINT 'PASS: Foreign key rejected non-existent PlayerID -> ' + ERROR_MESSAGE();
END CATCH;
GO
