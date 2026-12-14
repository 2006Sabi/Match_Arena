USE MatchArenaDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Case-study sample data for the existing MatchArenaDB schema.
-- This script uses the project's live column names: Rating, TeamNumber,
-- RatingAtJoin, RatingAtMatch, and the *Id key columns.
-- Run once on the target database. It is safe to rerun the player and
-- waiting-row sections, but the historical rows are intentionally inserted
-- as a fresh demonstration dataset.

DECLARE @Players TABLE
(
    PlayerNumber INT NOT NULL PRIMARY KEY,
    PlayerId INT NOT NULL,
    Username NVARCHAR(50) NOT NULL,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL
);

DECLARE @PlayerSeed TABLE
(
    PlayerNumber INT NOT NULL PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL,
    Status NVARCHAR(20) NOT NULL
);

INSERT INTO @PlayerSeed VALUES
(1, 'ShadowViper', 'NA', 1450, 'Active'),
(2, 'NeonPulse', 'NA', 1480, 'Active'),
(3, 'FrostByte', 'NA', 1420, 'Active'),
(4, 'ApexHunter', 'NA', 1510, 'Active'),
(5, 'KuroBlade', 'APAC', 1620, 'Active'),
(6, 'ZenithStrike', 'APAC', 1590, 'Active'),
(7, 'SolarFlare', 'EU', 1320, 'Active'),
(8, 'ValkyrieX', 'EU', 1350, 'Active'),
(9, 'TitanCore', 'LATAM', 1180, 'Active'),
(10, 'RogueWave', 'MEA', 1250, 'Active'),
(11, 'GlitchZero', 'NA', 1100, 'Banned'),
(12, 'NovaKnight', 'EU', 1710, 'Active');

INSERT INTO dbo.Player (Username, Region, Rating, Status)
SELECT s.Username, s.Region, s.Rating, s.Status
FROM @PlayerSeed AS s
WHERE NOT EXISTS
(
    SELECT 1 FROM dbo.Player AS p WHERE p.Username = s.Username
);

INSERT INTO @Players (PlayerNumber, PlayerId, Username, Region, Rating)
SELECT s.PlayerNumber, p.PlayerId, s.Username, s.Region, s.Rating
FROM @PlayerSeed AS s
JOIN dbo.Player AS p ON p.Username = s.Username;

-- Five currently waiting players.
INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin, JoinedAt, Status)
SELECT p.PlayerId, p.Region, p.Rating,
       DATEADD(SECOND, -45 + (p.PlayerNumber * 3), SYSUTCDATETIME()),
       'Waiting'
FROM @Players AS p
WHERE p.PlayerNumber IN (1, 2, 3, 5, 6)
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.MatchmakingQueue AS q
      WHERE q.PlayerId = p.PlayerId AND q.Status = 'Waiting'
  );

DECLARE @FirstMatchId INT = CONVERT(INT, IDENT_CURRENT('dbo.Matche')) + 1;

-- Ten matches: two in progress and eight completed.
INSERT INTO dbo.Matche (Region, FormedAt, Status) VALUES
('EU', DATEADD(MINUTE, -5, SYSUTCDATETIME()), 'Formed'),
('NA', DATEADD(MINUTE, -3, SYSUTCDATETIME()), 'Formed'),
('NA', DATEADD(MINUTE, -20, SYSUTCDATETIME()), 'Completed'),
('APAC', DATEADD(MINUTE, -35, SYSUTCDATETIME()), 'Completed'),
('EU', DATEADD(MINUTE, -50, SYSUTCDATETIME()), 'Completed'),
('LATAM', DATEADD(MINUTE, -65, SYSUTCDATETIME()), 'Completed'),
('MEA', DATEADD(MINUTE, -80, SYSUTCDATETIME()), 'Completed'),
('NA', DATEADD(MINUTE, -95, SYSUTCDATETIME()), 'Completed'),
('APAC', DATEADD(MINUTE, -110, SYSUTCDATETIME()), 'Completed'),
('EU', DATEADD(MINUTE, -125, SYSUTCDATETIME()), 'Completed');

DECLARE @Matches TABLE (MatchNumber INT PRIMARY KEY, MatchId INT NOT NULL);
INSERT INTO @Matches (MatchNumber, MatchId)
SELECT ROW_NUMBER() OVER (ORDER BY MatchId), MatchId
FROM dbo.Matche
WHERE MatchId >= @FirstMatchId;

-- Two hundred historical matched queue rows. Each row links to one of the
-- completed matches because the live schema requires MatchId for Matched rows.
;WITH Nums AS
(
    SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects AS a
    CROSS JOIN sys.all_objects AS b
), OrderedPlayers AS
(
    SELECT PlayerId, PlayerNumber,
           ROW_NUMBER() OVER (ORDER BY PlayerNumber) AS rn
    FROM @Players
)
INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin, JoinedAt, Status, MatchId)
SELECT p.PlayerId,
       CASE ((n.n - 1) % 5)
           WHEN 0 THEN 'NA'
           WHEN 1 THEN 'EU'
           WHEN 2 THEN 'APAC'
           WHEN 3 THEN 'LATAM'
           ELSE 'MEA'
       END,
       1200 + ((n.n * 17) % 500),
       DATEADD(MINUTE, -n.n, SYSUTCDATETIME()),
       'Matched',
       m.MatchId
FROM Nums AS n
JOIN OrderedPlayers AS p ON p.rn = ((n.n - 1) % 10) + 1
JOIN @Matches AS m ON m.MatchNumber = ((n.n - 1) % 8) + 3;

-- Two participants per match.
INSERT INTO dbo.MatchParticipant (MatchId, PlayerId, TeamNumber, RatingAtMatch, JoinedAt)
SELECT m.MatchId, p.PlayerId, v.TeamNumber, p.Rating, DATEADD(MINUTE, -m.MatchNumber, SYSUTCDATETIME())
FROM (VALUES
    (1, 8, 1), (1, 12, 2), (2, 3, 1), (2, 4, 2),
    (3, 1, 1), (3, 2, 2), (4, 5, 1), (4, 6, 2),
    (5, 7, 1), (5, 8, 2), (6, 9, 1), (6, 1, 2),
    (7, 10, 1), (7, 2, 2), (8, 3, 1), (8, 4, 2),
    (9, 5, 1), (9, 12, 2), (10, 6, 1), (10, 7, 2)
) AS v(MatchNumber, PlayerNumber, TeamNumber)
JOIN @Matches AS m ON m.MatchNumber = v.MatchNumber
JOIN @Players AS p ON p.PlayerNumber = v.PlayerNumber;

-- One result per completed match. The original data had duplicate results
-- for matches 3 and 4, which violates the application's result rules.
INSERT INTO dbo.MatchResult (MatchId, WinningTeam, RecordedAt)
SELECT m.MatchId, v.WinningTeam, DATEADD(MINUTE, -v.MinutesAgo, SYSUTCDATETIME())
FROM (VALUES
    (3, 1, 12), (4, 2, 28), (5, 1, 42), (6, 1, 58),
    (7, 2, 72), (8, 1, 88), (9, 2, 102), (10, 1, 118)
) AS v(MatchNumber, WinningTeam, MinutesAgo)
JOIN @Matches AS m ON m.MatchNumber = v.MatchNumber;

INSERT INTO dbo.LeaderboardEntry (PlayerId, Region, Rating, UpdatedAt)
SELECT p.PlayerId, p.Region, p.Rating, SYSUTCDATETIME()
FROM @Players AS p
WHERE p.PlayerNumber IN (12, 5, 6, 4, 2, 1, 3, 8, 7, 10)
  AND NOT EXISTS
  (
      SELECT 1 FROM dbo.LeaderboardEntry AS l WHERE l.PlayerId = p.PlayerId
  );

SELECT 'Case-study sample data inserted' AS Result,
       (SELECT COUNT(*) FROM @Players) AS Players,
       (SELECT COUNT(*) FROM @Matches) AS Matches,
       (SELECT COUNT(*) FROM dbo.MatchParticipant WHERE MatchId >= @FirstMatchId) AS Participants,
       (SELECT COUNT(*) FROM dbo.MatchResult WHERE MatchId >= @FirstMatchId) AS Results;
GO
