/*
    Administration, reference data, and logging tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [ref].[ReferenceData]
(
    [ReferenceDataId]   INT             IDENTITY(1,1) NOT NULL,
    [CategoryCode]      NVARCHAR(50)    NOT NULL,
    [CategoryName]      NVARCHAR(200)   NOT NULL,
    [Description]       NVARCHAR(500)   NULL,
    [IsSystemManaged]   BIT             NOT NULL CONSTRAINT [DF_ReferenceData_IsSystemManaged] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ReferenceData_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ReferenceData] PRIMARY KEY CLUSTERED ([ReferenceDataId]),
    CONSTRAINT [UQ_ReferenceData_CategoryCode] UNIQUE ([CategoryCode])
);
GO

CREATE TABLE [ref].[ReferenceDataItems]
(
    [ItemId]            INT             IDENTITY(1,1) NOT NULL,
    [ReferenceDataId]   INT             NOT NULL,
    [ItemCode]          NVARCHAR(50)    NOT NULL,
    [ItemName]          NVARCHAR(200)   NOT NULL,
    [ItemValue]         NVARCHAR(500)   NULL,
    [SortOrder]         INT             NOT NULL CONSTRAINT [DF_ReferenceDataItems_SortOrder] DEFAULT (0),
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_ReferenceDataItems_IsActive] DEFAULT (1),
    [ParentItemId]      INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ReferenceDataItems_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ReferenceDataItems] PRIMARY KEY CLUSTERED ([ItemId]),
    CONSTRAINT [FK_ReferenceDataItems_ReferenceData] FOREIGN KEY ([ReferenceDataId]) REFERENCES [ref].[ReferenceData]([ReferenceDataId]),
    CONSTRAINT [UQ_ReferenceDataItems_Category_Code] UNIQUE ([ReferenceDataId], [ItemCode])
);
GO

CREATE TABLE [app].[FeatureFlags]
(
    [FeatureFlagId]     INT             IDENTITY(1,1) NOT NULL,
    [FlagKey]           NVARCHAR(100)   NOT NULL,
    [FlagName]          NVARCHAR(200)   NOT NULL,
    [IsEnabled]         BIT             NOT NULL CONSTRAINT [DF_FeatureFlags_IsEnabled] DEFAULT (0),
    [Description]       NVARCHAR(500)   NULL,
    [RolloutPercentage] INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_FeatureFlags_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_FeatureFlags] PRIMARY KEY CLUSTERED ([FeatureFlagId]),
    CONSTRAINT [UQ_FeatureFlags_FlagKey] UNIQUE ([FlagKey])
);
GO

CREATE TABLE [app].[SystemSettings]
(
    [SettingId]         INT             IDENTITY(1,1) NOT NULL,
    [SettingKey]        NVARCHAR(100)   NOT NULL,
    [SettingValue]      NVARCHAR(MAX)   NOT NULL,
    [DataTypeCode]      NVARCHAR(20)    NOT NULL,
    [CategoryCode]      NVARCHAR(50)    NULL,
    [Description]       NVARCHAR(500)   NULL,
    [IsEncrypted]       BIT             NOT NULL CONSTRAINT [DF_SystemSettings_IsEncrypted] DEFAULT (0),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_SystemSettings_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SystemSettings] PRIMARY KEY CLUSTERED ([SettingId]),
    CONSTRAINT [UQ_SystemSettings_SettingKey] UNIQUE ([SettingKey])
);
GO

CREATE TABLE [audit].[AuditLogs]
(
    [AuditLogId]        BIGINT          IDENTITY(1,1) NOT NULL,
    [TableName]         NVARCHAR(128)   NOT NULL,
    [RecordId]          INT             NOT NULL,
    [ActionCode]        NVARCHAR(10)    NOT NULL,
    [OldValues]         NVARCHAR(MAX)   NULL,
    [NewValues]         NVARCHAR(MAX)   NULL,
    [ChangedBy]         INT             NULL,
    [ChangedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_AuditLogs_ChangedDate] DEFAULT (SYSUTCDATETIME()),
    [IpAddress]         NVARCHAR(45)    NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY CLUSTERED ([AuditLogId])
);
GO

CREATE TABLE [app].[ApiLogs]
(
    [ApiLogId]          BIGINT          IDENTITY(1,1) NOT NULL,
    [RequestId]         UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_ApiLogs_RequestId] DEFAULT (NEWID()),
    [HttpMethod]        NVARCHAR(10)    NOT NULL,
    [Endpoint]          NVARCHAR(500)   NOT NULL,
    [StatusCode]        INT             NOT NULL,
    [DurationMs]        INT             NOT NULL,
    [UserId]            INT             NULL,
    [RequestBody]       NVARCHAR(MAX)   NULL,
    [ResponseBody]      NVARCHAR(MAX)   NULL,
    [IpAddress]         NVARCHAR(45)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ApiLogs_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ApiLogs] PRIMARY KEY CLUSTERED ([ApiLogId])
);
GO

CREATE TABLE [app].[SavedSearches]
(
    [SavedSearchId]     INT             IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NOT NULL,
    [SearchName]        NVARCHAR(200)   NOT NULL,
    [EntityType]        NVARCHAR(50)    NOT NULL,
    [SearchCriteria]    NVARCHAR(MAX)   NOT NULL,
    [IsDefault]         BIT             NOT NULL CONSTRAINT [DF_SavedSearches_IsDefault] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_SavedSearches_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SavedSearches] PRIMARY KEY CLUSTERED ([SavedSearchId]),
    CONSTRAINT [FK_SavedSearches_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId])
);
GO

CREATE SYNONYM [dbo].[syn_FeatureFlags] FOR [app].[FeatureFlags];
CREATE SYNONYM [dbo].[syn_SystemSettings] FOR [app].[SystemSettings];
CREATE SYNONYM [dbo].[syn_ApiLogs] FOR [app].[ApiLogs];
CREATE SYNONYM [dbo].[syn_SavedSearches] FOR [app].[SavedSearches];
GO
