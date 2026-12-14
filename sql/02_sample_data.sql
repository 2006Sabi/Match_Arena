USE MatchArenaDB;
GO

-- 1. Insert 12 Players
INSERT INTO dbo.Player (Username, Region, Rating, Status) VALUES
('ShadowStriker', 'NA-East', 1450, 'Online'),
('VortexQueen', 'NA-East', 1480, 'Online'),
('NeonSamurai', 'EU-West', 1620, 'InMatch'),
('FrostByte', 'EU-West', 1590, 'InMatch'),
('ApexPredator', 'ASIA-South', 1850, 'Online'),
('CyberNinja', 'ASIA-South', 1810, 'Online'),
('BlazeRunner', 'NA-West', 1200, 'Offline'),
('PhantomAce', 'NA-West', 1230, 'Online'),
('IronClad', 'SA-East', 1100, 'Offline'),
('StormBreaker', 'SA-East', 1150, 'Online'),
('NovaSpark', 'NA-East', 1460, 'InMatch'),
('ZeroCool', 'EU-West', 1605, 'Online');
GO

-- 2. Insert 12 Matches
INSERT INTO dbo.Matche (Region, FormedAt, Status) VALUES
('NA-East', DATEADD(MINUTE, -60, SYSDATETIME()), 'Completed'),
('EU-West', DATEADD(MINUTE, -55, SYSDATETIME()), 'Completed'),
('ASIA-South', DATEADD(MINUTE, -50, SYSDATETIME()), 'Completed'),
('NA-West', DATEADD(MINUTE, -45, SYSDATETIME()), 'Completed'),
('SA-East', DATEADD(MINUTE, -40, SYSDATETIME()), 'Completed'),
('NA-East', DATEADD(MINUTE, -35, SYSDATETIME()), 'Completed'),
('EU-West', DATEADD(MINUTE, -30, SYSDATETIME()), 'Completed'),
('ASIA-South', DATEADD(MINUTE, -25, SYSDATETIME()), 'Completed'),
('NA-West', DATEADD(MINUTE, -20, SYSDATETIME()), 'Completed'),
('SA-East', DATEADD(MINUTE, -15, SYSDATETIME()), 'Completed'),
('NA-East', DATEADD(MINUTE, -5, SYSDATETIME()), 'InProgress'),
('EU-West', DATEADD(MINUTE, -2, SYSDATETIME()), 'InProgress');
GO

-- 3. Insert 12 MatchParticipants
INSERT INTO dbo.MatchParticipant (MatchId, PlayerId, TeamNumber, RatingAtMatch) VALUES
(1, 1, 1, 1450), (1, 2, 2, 1480),
(2, 3, 1, 1620), (2, 4, 2, 1590),
(3, 5, 1, 1850), (3, 6, 2, 1810),
(4, 7, 1, 1200), (4, 8, 2, 1230),
(5, 9, 1, 1100), (5, 10, 2, 1150),
(11, 11, 1, 1460), (12, 12, 2, 1605);
GO

-- 4. Insert 10 MatchResults (for the 10 Completed matches)
INSERT INTO dbo.MatchResult (MatchId, WinningTeam, RecordedAt) VALUES
(1, 1, DATEADD(MINUTE, -50, SYSDATETIME())),
(2, 2, DATEADD(MINUTE, -45, SYSDATETIME())),
(3, 1, DATEADD(MINUTE, -40, SYSDATETIME())),
(4, 1, DATEADD(MINUTE, -35, SYSDATETIME())),
(5, 2, DATEADD(MINUTE, -30, SYSDATETIME())),
(6, 1, DATEADD(MINUTE, -25, SYSDATETIME())),
(7, 2, DATEADD(MINUTE, -20, SYSDATETIME())),
(8, 1, DATEADD(MINUTE, -15, SYSDATETIME())),
(9, 2, DATEADD(MINUTE, -10, SYSDATETIME())),
(10, 1, DATEADD(MINUTE, -5, SYSDATETIME()));
GO

-- 5. Insert 12 LeaderboardEntries
INSERT INTO dbo.LeaderboardEntry (PlayerId, Region, Rating, UpdatedAt) VALUES
 (1, 'NA-East', 1465, SYSDATETIME()),
 (2, 'NA-East', 1465, SYSDATETIME()),
 (3, 'EU-West', 1605, SYSDATETIME()),
 (4, 'EU-West', 1605, SYSDATETIME()),
 (5, 'ASIA-South', 1865, SYSDATETIME()),
 (6, 'ASIA-South', 1795, SYSDATETIME()),
 (7, 'NA-West', 1215, SYSDATETIME()),
 (8, 'NA-West', 1215, SYSDATETIME()),
 (9, 'SA-East', 1085, SYSDATETIME()),
 (10, 'SA-East', 1165, SYSDATETIME()),
 (11, 'NA-East', 1460, SYSDATETIME()),
 (12, 'EU-West', 1605, SYSDATETIME());
GO
INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin, Status)
SELECT p.PlayerId, p.Region, p.Rating, 'Waiting'
FROM dbo.Player AS p
WHERE p.PlayerId IN (11, 12)
  AND NOT EXISTS (SELECT 1 FROM dbo.MatchmakingQueue AS q WHERE q.PlayerId = p.PlayerId AND q.Status = 'Waiting');
GO

SELECT * FROM dbo.MatchmakingQueue;
SELECT * FROM dbo.Player;
SELECT * FROM dbo.Matche;
SELECT * FROM dbo.MatchParticipant;
SELECT * FROM dbo.LeaderboardEntry;
SELECT * FROM dbo.MatchResult;
