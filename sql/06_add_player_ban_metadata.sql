USE MatchArenaDB;
GO

IF OBJECT_ID(N'dbo.Player', N'U') IS NULL
    THROW 50000, 'The dbo.Player table was not found in MatchArenaDB.', 1;
GO

IF OBJECT_ID(N'dbo.MatchmakingQueue', N'U') IS NULL
    THROW 50000, 'The dbo.MatchmakingQueue table was not found in MatchArenaDB.', 1;
GO

IF COL_LENGTH('dbo.Player', 'BanExpiresAt') IS NULL
    ALTER TABLE dbo.Player ADD BanExpiresAt DATETIME2(6) NULL;

IF COL_LENGTH('dbo.Player', 'BanReason') IS NULL
    ALTER TABLE dbo.Player ADD BanReason NVARCHAR(4000) NULL;

IF COL_LENGTH('dbo.MatchmakingQueue', 'GameMode') IS NULL
    ALTER TABLE dbo.MatchmakingQueue
    ADD GameMode NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Queue_GameMode DEFAULT N'Default' WITH VALUES;
GO

SELECT
    OBJECT_NAME(c.object_id) AS TableName,
    c.name AS ColumnName,
    t.name AS DataType,
    c.max_length AS MaxLengthBytes,
    c.is_nullable AS IsNullable
FROM sys.columns AS c
JOIN sys.types AS t ON t.user_type_id = c.user_type_id
WHERE (c.object_id = OBJECT_ID(N'dbo.Player')
       AND c.name IN (N'BanExpiresAt', N'BanReason'))
   OR (c.object_id = OBJECT_ID(N'dbo.MatchmakingQueue')
       AND c.name = N'GameMode');
