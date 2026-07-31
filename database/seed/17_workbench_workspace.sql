/*
    Unified Workbench — workspace personalization tables + sample favorites/recents.
    Idempotent. Creates dbo.UserRecentItems / dbo.UserFavorites when missing.
*/
USE [ApexInsurance];
GO

IF OBJECT_ID(N'dbo.UserRecentItems', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserRecentItems]
    (
        [RecentItemId]  INT             IDENTITY(1,1) NOT NULL,
        [UserId]        INT             NOT NULL,
        [EntityType]    NVARCHAR(50)    NOT NULL,
        [EntityId]      INT             NOT NULL,
        [Title]         NVARCHAR(300)   NOT NULL,
        [Subtitle]      NVARCHAR(300)   NULL,
        [StatusCode]    NVARCHAR(50)    NULL,
        [OpenedDate]    DATETIME2(0)    NOT NULL CONSTRAINT [DF_UserRecentItems_OpenedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserRecentItems] PRIMARY KEY CLUSTERED ([RecentItemId]),
        CONSTRAINT [FK_UserRecentItems_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId])
    );
    CREATE UNIQUE NONCLUSTERED INDEX [UQ_UserRecentItems_User_Entity]
        ON [dbo].[UserRecentItems]([UserId], [EntityType], [EntityId]);
    CREATE NONCLUSTERED INDEX [IX_UserRecentItems_User_Opened]
        ON [dbo].[UserRecentItems]([UserId], [OpenedDate] DESC);
    PRINT 'Created dbo.UserRecentItems';
END
GO

IF OBJECT_ID(N'dbo.UserFavorites', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserFavorites]
    (
        [FavoriteId]    INT             IDENTITY(1,1) NOT NULL,
        [UserId]        INT             NOT NULL,
        [EntityType]    NVARCHAR(50)    NOT NULL,
        [EntityId]      INT             NOT NULL,
        [Title]         NVARCHAR(300)   NOT NULL,
        [Subtitle]      NVARCHAR(300)   NULL,
        [StatusCode]    NVARCHAR(50)    NULL,
        [SortOrder]     INT             NOT NULL CONSTRAINT [DF_UserFavorites_SortOrder] DEFAULT (0),
        [CreatedDate]   DATETIME2(0)    NOT NULL CONSTRAINT [DF_UserFavorites_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserFavorites] PRIMARY KEY CLUSTERED ([FavoriteId]),
        CONSTRAINT [FK_UserFavorites_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId])
    );
    CREATE UNIQUE NONCLUSTERED INDEX [UQ_UserFavorites_User_Entity]
        ON [dbo].[UserFavorites]([UserId], [EntityType], [EntityId]);
    CREATE NONCLUSTERED INDEX [IX_UserFavorites_User_Sort]
        ON [dbo].[UserFavorites]([UserId], [SortOrder], [CreatedDate] DESC);
    PRINT 'Created dbo.UserFavorites';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.UserFavorites WHERE Title LIKE N'UWE-SEED:%')
BEGIN
    DECLARE @u1 INT;
    SELECT TOP 1 @u1 = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY UserId;

    IF @u1 IS NULL
    BEGIN
        PRINT 'Workbench workspace seed skipped — need at least one user.';
    END
    ELSE
    BEGIN
        DECLARE @custId INT, @custTitle NVARCHAR(300), @polId INT, @polTitle NVARCHAR(300);

        SELECT TOP 1 @custId = CustomerId, @custTitle = LegalName
        FROM dbo.Customers WHERE IsDeleted = 0 ORDER BY CustomerId;

        SELECT TOP 1 @polId = PolicyId, @polTitle = PolicyNumber
        FROM dbo.Policies WHERE IsDeleted = 0 ORDER BY PolicyId;

        IF @custId IS NOT NULL
        BEGIN
            INSERT INTO dbo.UserFavorites (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, SortOrder, CreatedDate)
            VALUES (@u1, N'customer', @custId, N'UWE-SEED: ' + @custTitle, N'Customer', N'Active', 1, SYSUTCDATETIME());

            INSERT INTO dbo.UserRecentItems (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, OpenedDate)
            VALUES (@u1, N'customer', @custId, @custTitle, N'Customer', N'Active', DATEADD(HOUR, -2, SYSUTCDATETIME()));
        END

        IF @polId IS NOT NULL
        BEGIN
            INSERT INTO dbo.UserFavorites (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, SortOrder, CreatedDate)
            VALUES (@u1, N'policy', @polId, N'UWE-SEED: ' + @polTitle, N'Policy', N'Active', 2, SYSUTCDATETIME());

            INSERT INTO dbo.UserRecentItems (UserId, EntityType, EntityId, Title, Subtitle, StatusCode, OpenedDate)
            VALUES (@u1, N'policy', @polId, @polTitle, N'Policy', N'Active', DATEADD(HOUR, -1, SYSUTCDATETIME()));
        END

        PRINT 'Workbench workspace sample rows inserted.';
    END
END
ELSE
BEGIN
    PRINT 'Workbench workspace sample already present — skipped.';
END
GO
