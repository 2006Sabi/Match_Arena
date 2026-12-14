USE MatchArenaDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @SamplePlayers TABLE
(
    PlayerNumber INT NOT NULL PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2(6) NOT NULL
);

INSERT INTO @SamplePlayers (PlayerNumber, Username, Region, Rating, Status, CreatedAt)
VALUES
(1,  'AveryStone',    'NA-East', 1080, 'Active', DATEADD(DAY, 0,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(2,  'MayaRivera',    'NA-East', 1117, 'Active', DATEADD(DAY, 1,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(3,  'NoahBennett',   'NA-East', 1154, 'Active', DATEADD(DAY, 2,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(4,  'ZoeCarter',     'NA-East', 1191, 'Active', DATEADD(DAY, 3,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(5,  'EthanBrooks',   'NA-East', 1228, 'Active', DATEADD(DAY, 4,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(6,  'LiamFoster',    'NA-West', 1265, 'Active', DATEADD(DAY, 5,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(7,  'IvyChen',       'NA-West', 1302, 'Active', DATEADD(DAY, 6,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(8,  'MiloReed',      'NA-West', 1339, 'Active', DATEADD(DAY, 7,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(9,  'AriaPatel',     'NA-West', 1376, 'Active', DATEADD(DAY, 8,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(10, 'TheoWright',    'NA-West', 1413, 'Active', DATEADD(DAY, 9,  CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(11, 'ElenaKovac',    'EU-West', 1450, 'Active', DATEADD(DAY, 10, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(12, 'LucasMoreau',   'EU-West', 1487, 'Active', DATEADD(DAY, 11, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(13, 'FreyaLarsen',   'EU-West', 1524, 'Active', DATEADD(DAY, 12, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(14, 'OscarMeyer',    'EU-West', 1561, 'Active', DATEADD(DAY, 13, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(15, 'NinaCosta',     'EU-West', 1598, 'Active', DATEADD(DAY, 14, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(16, 'KaiTanaka',     'Asia',    1635, 'Active', DATEADD(DAY, 15, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(17, 'AnikaRao',      'Asia',    1672, 'Active', DATEADD(DAY, 16, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(18, 'MinPark',       'Asia',    1709, 'Active', DATEADD(DAY, 17, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(19, 'RaviNair',      'Asia',    1746, 'Active', DATEADD(DAY, 18, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(20, 'HanaSato',      'Asia',    1783, 'Active', DATEADD(DAY, 19, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(21, 'SofiaSilva',    'SA',      1820, 'Active', DATEADD(DAY, 20, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(22, 'MateoRuiz',     'SA',      1857, 'Active', DATEADD(DAY, 21, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(23, 'LunaFernandez', 'SA',      1894, 'Active', DATEADD(DAY, 22, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(24, 'DiegoAlves',    'SA',      1931, 'Banned', DATEADD(DAY, 23, CONVERT(DATETIME2(6), '2025-01-01T00:00:00'))),
(25, 'CamilaSantos',  'SA',      1968, 'Active', DATEADD(DAY, 24, CONVERT(DATETIME2(6), '2025-01-01T00:00:00')));

INSERT INTO dbo.Player (Username, Region, Rating, Status, CreatedAt)
SELECT s.Username, s.Region, s.Rating, s.Status, s.CreatedAt
FROM @SamplePlayers AS s
WHERE NOT EXISTS (SELECT 1 FROM dbo.Player AS p WHERE p.Username = s.Username);

INSERT INTO dbo.MatchmakingQueue (PlayerId, Region, RatingAtJoin, JoinedAt, Status)
SELECT p.PlayerId, s.Region, s.Rating,
       DATEADD(MINUTE, -s.PlayerNumber, SYSUTCDATETIME()), 'Waiting'
FROM @SamplePlayers AS s
JOIN dbo.Player AS p ON p.Username = s.Username
WHERE s.Status <> 'Banned'
  AND NOT EXISTS
  (
      SELECT 1 FROM dbo.MatchmakingQueue AS q
      WHERE q.PlayerId = p.PlayerId AND q.Status = 'Waiting'
  );

COMMIT TRANSACTION;
GO

SELECT p.PlayerId, p.Username, p.Region, p.Rating, p.Status, p.CreatedAt,
       q.QueueEntryId, q.RatingAtJoin, q.JoinedAt, q.Status AS QueueStatus
FROM dbo.Player AS p
LEFT JOIN dbo.MatchmakingQueue AS q
    ON q.PlayerId = p.PlayerId AND q.Status = 'Waiting'
WHERE p.Username IN
(
    'AveryStone', 'MayaRivera', 'NoahBennett', 'ZoeCarter', 'EthanBrooks',
    'LiamFoster', 'IvyChen', 'MiloReed', 'AriaPatel', 'TheoWright',
    'ElenaKovac', 'LucasMoreau', 'FreyaLarsen', 'OscarMeyer', 'NinaCosta',
    'KaiTanaka', 'AnikaRao', 'MinPark', 'RaviNair', 'HanaSato',
    'SofiaSilva', 'MateoRuiz', 'LunaFernandez', 'DiegoAlves', 'CamilaSantos'
)
ORDER BY p.PlayerId;
GO
