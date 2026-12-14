USE MatchArenaDB;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Players TABLE
(
    Username NVARCHAR(50) NOT NULL PRIMARY KEY,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    QueueStatus NVARCHAR(20) NULL
);

INSERT INTO @Players VALUES
('ShadowViper', 'Asia', 1500, 'Active', 'Waiting'),
('NeonPulse', 'Asia', 1520, 'Active', 'Waiting'),
('FrostByte', 'Asia', 1490, 'Active', NULL),
('ApexHunter', 'Asia', 1510, 'Active', NULL),
('KuroBlade', 'NA-East', 1620, 'Active', 'Waiting'),
('ZenithStrike', 'NA-East', 1590, 'Active', 'Waiting'),
('SolarFlare', 'NA-West', 1320, 'Active', NULL),
('ValkyrieX', 'EU-West', 1350, 'Active', NULL),
('TitanCore', 'SA', 1180, 'Active', NULL),
('RogueWave', 'SA', 1250, 'Active', NULL),
('GlitchZero', 'Asia', 1100, 'Banned', NULL),
('NovaKnight', 'EU-West', 1710, 'Active', NULL);

UPDATE p
SET p.Region = s.Region,
    p.Rating = s.Rating,
    p.Status = s.Status
FROM dbo.Player AS p
JOIN @Players AS s ON s.Username = p.Username;

UPDATE q
SET q.Region = s.Region,
    q.RatingAtJoin = s.Rating
FROM dbo.MatchmakingQueue AS q
JOIN dbo.Player AS p ON p.PlayerId = q.PlayerId
JOIN @Players AS s ON s.Username = p.Username
WHERE q.Status = 'Waiting'
  AND s.QueueStatus = 'Waiting';

INSERT INTO dbo.MatchmakingQueue
    (PlayerId, Region, RatingAtJoin, JoinedAt, Status)
SELECT p.PlayerId, s.Region, s.Rating,
       DATEADD(SECOND,
           CASE s.Username
               WHEN 'ShadowViper' THEN -45
               WHEN 'NeonPulse' THEN -30
               WHEN 'KuroBlade' THEN -25
               ELSE -15
           END,
           SYSUTCDATETIME()),
       'Waiting'
FROM dbo.Player AS p
JOIN @Players AS s ON s.Username = p.Username
WHERE s.QueueStatus = 'Waiting'
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.MatchmakingQueue AS q
      WHERE q.PlayerId = p.PlayerId AND q.Status = 'Waiting'
  );

COMMIT TRANSACTION;

SELECT p.PlayerId, p.Username, p.Region, p.Rating, p.Status,
       q.QueueEntryId, q.RatingAtJoin, q.JoinedAt, q.Status AS QueueStatus
FROM dbo.Player AS p
LEFT JOIN dbo.MatchmakingQueue AS q
    ON q.PlayerId = p.PlayerId AND q.Status = 'Waiting'
WHERE p.Username IN
(
    'ShadowViper', 'NeonPulse', 'FrostByte', 'ApexHunter',
    'KuroBlade', 'ZenithStrike', 'SolarFlare', 'ValkyrieX',
    'TitanCore', 'RogueWave', 'GlitchZero', 'NovaKnight'
)
ORDER BY p.PlayerId;
GO
