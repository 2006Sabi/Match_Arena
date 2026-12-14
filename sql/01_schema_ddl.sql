IF DB_ID(N'MatchArenaDB') IS NULL
BEGIN
    CREATE DATABASE MatchArenaDB;
END;
GO

USE MatchArenaDB;
GO

-- This schema matches the C# entities and SqlMatchArenaDao column names.
-- Run this script only for a new/demo database; it recreates the tables.
DROP TABLE IF EXISTS dbo.MatchResult;
DROP TABLE IF EXISTS dbo.MatchParticipant;
DROP TABLE IF EXISTS dbo.MatchmakingQueue;
DROP TABLE IF EXISTS dbo.LeaderboardEntry;
DROP TABLE IF EXISTS dbo.Matche;
DROP TABLE IF EXISTS dbo.Player;
GO

CREATE TABLE dbo.Player
(
    PlayerId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Player PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL CONSTRAINT UQ_Player_Username UNIQUE,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL CONSTRAINT CK_Player_Rating CHECK (Rating BETWEEN 0 AND 5000) CONSTRAINT DF_Player_Rating DEFAULT 1000,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Player_Status DEFAULT 'Active',
    CreatedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Player_CreatedAt DEFAULT SYSUTCDATETIME(),
    BanExpiresAt DATETIME2(6) NULL,
    BanReason NVARCHAR(4000) NULL
);
GO

CREATE TABLE dbo.Matche
(
    MatchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Matche PRIMARY KEY,
    Region NVARCHAR(20) NOT NULL,
    FormedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Matche_FormedAt DEFAULT SYSUTCDATETIME(),
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Matche_Status DEFAULT 'Formed'
);
GO

CREATE TABLE dbo.MatchmakingQueue
(
    QueueEntryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MatchmakingQueue PRIMARY KEY,
    PlayerId INT NOT NULL,
    Region NVARCHAR(20) NOT NULL,
    RatingAtJoin INT NOT NULL CONSTRAINT CK_Queue_Rating CHECK (RatingAtJoin BETWEEN 0 AND 5000),
    JoinedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Queue_JoinedAt DEFAULT SYSUTCDATETIME(),
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Queue_Status DEFAULT 'Waiting',
    MatchId INT NULL,
    GameMode NVARCHAR(30) NOT NULL CONSTRAINT DF_Queue_GameMode DEFAULT 'Default',
    CONSTRAINT FK_Queue_Player FOREIGN KEY (PlayerId) REFERENCES dbo.Player(PlayerId),
    CONSTRAINT FK_Queue_Match FOREIGN KEY (MatchId) REFERENCES dbo.Matche(MatchId)
);
GO

CREATE UNIQUE INDEX UX_Queue_Player_Waiting ON dbo.MatchmakingQueue(PlayerId) WHERE Status = 'Waiting';
CREATE INDEX IX_Queue_Region_Status_JoinedAt ON dbo.MatchmakingQueue(Region, Status, JoinedAt);
GO

CREATE TABLE dbo.MatchParticipant
(
    MatchParticipantId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MatchParticipant PRIMARY KEY,
    MatchId INT NOT NULL,
    PlayerId INT NOT NULL,
    TeamNumber TINYINT NOT NULL CONSTRAINT CK_Participant_Team CHECK (TeamNumber IN (1, 2)),
    RatingAtMatch INT NOT NULL CONSTRAINT CK_Participant_Rating CHECK (RatingAtMatch BETWEEN 0 AND 5000),
    JoinedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Participant_JoinedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Participant_Match FOREIGN KEY (MatchId) REFERENCES dbo.Matche(MatchId),
    CONSTRAINT FK_Participant_Player FOREIGN KEY (PlayerId) REFERENCES dbo.Player(PlayerId),
    CONSTRAINT UQ_Participant_Match_Player UNIQUE (MatchId, PlayerId)
);
GO

CREATE TABLE dbo.MatchResult
(
    MatchResultId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MatchResult PRIMARY KEY,
    MatchId INT NOT NULL CONSTRAINT UQ_MatchResult_Match UNIQUE,
    WinningTeam TINYINT NOT NULL CONSTRAINT CK_Result_Team CHECK (WinningTeam IN (1, 2)),
    RecordedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Result_RecordedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Result_Match FOREIGN KEY (MatchId) REFERENCES dbo.Matche(MatchId)
);
GO

CREATE TABLE dbo.LeaderboardEntry
(
    LeaderboardEntryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LeaderboardEntry PRIMARY KEY,
    PlayerId INT NOT NULL CONSTRAINT UQ_Leaderboard_Player UNIQUE,
    Region NVARCHAR(20) NOT NULL,
    Rating INT NOT NULL CONSTRAINT CK_Leaderboard_Rating CHECK (Rating BETWEEN 0 AND 5000),
    UpdatedAt DATETIME2(6) NOT NULL CONSTRAINT DF_Leaderboard_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Leaderboard_Player FOREIGN KEY (PlayerId) REFERENCES dbo.Player(PlayerId)
);
GO
