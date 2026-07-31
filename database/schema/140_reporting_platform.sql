/*
    Reporting platform tables (additive — does not alter core insurance tables).
    Jobs are filled via RabbitMQ worker → Reporting Integration API.
*/
USE [ApexInsurance];
GO

IF OBJECT_ID(N'dbo.ReportingCatalog', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportingCatalog]
    (
        [ReportCode]        NVARCHAR(60)    NOT NULL,
        [Name]              NVARCHAR(200)   NOT NULL,
        [Category]          NVARCHAR(80)    NOT NULL,
        [Description]       NVARCHAR(500)   NOT NULL,
        [FormatHint]        NVARCHAR(20)    NOT NULL CONSTRAINT [DF_ReportingCatalog_Format] DEFAULT (N'json'),
        [IsActive]          BIT             NOT NULL CONSTRAINT [DF_ReportingCatalog_IsActive] DEFAULT (1),
        [SortOrder]         INT             NOT NULL CONSTRAINT [DF_ReportingCatalog_Sort] DEFAULT (100),
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ReportingCatalog_Created] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ReportingCatalog] PRIMARY KEY CLUSTERED ([ReportCode])
    );
END
GO

IF OBJECT_ID(N'dbo.ReportingJobs', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportingJobs]
    (
        [ReportJobId]       BIGINT          IDENTITY(1,1) NOT NULL,
        [JobKey]            NVARCHAR(40)    NOT NULL,
        [ReportCode]        NVARCHAR(60)    NOT NULL,
        [StatusCode]        NVARCHAR(20)    NOT NULL,
        [RequestedBy]       NVARCHAR(120)   NULL,
        [CorrelationId]     NVARCHAR(80)    NULL,
        [ParametersJson]    NVARCHAR(MAX)   NULL,
        [ResultJson]        NVARCHAR(MAX)   NULL,
        [SummaryText]       NVARCHAR(1000)  NULL,
        [ErrorMessage]      NVARCHAR(1000)  NULL,
        [RabbitMessageId]   NVARCHAR(80)    NULL,
        [QueuedAtUtc]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ReportingJobs_Queued] DEFAULT (SYSUTCDATETIME()),
        [StartedAtUtc]      DATETIME2(0)    NULL,
        [CompletedAtUtc]    DATETIME2(0)    NULL,
        [AttemptCount]      INT             NOT NULL CONSTRAINT [DF_ReportingJobs_Attempts] DEFAULT (0),
        CONSTRAINT [PK_ReportingJobs] PRIMARY KEY CLUSTERED ([ReportJobId]),
        CONSTRAINT [UQ_ReportingJobs_JobKey] UNIQUE ([JobKey]),
        CONSTRAINT [FK_ReportingJobs_Catalog] FOREIGN KEY ([ReportCode]) REFERENCES [dbo].[ReportingCatalog]([ReportCode])
    );

    CREATE INDEX [IX_ReportingJobs_Status] ON [dbo].[ReportingJobs]([StatusCode], [QueuedAtUtc] DESC);
    CREATE INDEX [IX_ReportingJobs_ReportCode] ON [dbo].[ReportingJobs]([ReportCode], [QueuedAtUtc] DESC);
END
GO

IF OBJECT_ID(N'dbo.ReportingDeliveryLog', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReportingDeliveryLog]
    (
        [DeliveryId]        BIGINT          IDENTITY(1,1) NOT NULL,
        [ReportJobId]       BIGINT          NOT NULL,
        [EventCode]         NVARCHAR(40)    NOT NULL,
        [Detail]            NVARCHAR(1000)  NULL,
        [CreatedAtUtc]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_ReportingDelivery_Created] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ReportingDeliveryLog] PRIMARY KEY CLUSTERED ([DeliveryId]),
        CONSTRAINT [FK_ReportingDelivery_Jobs] FOREIGN KEY ([ReportJobId]) REFERENCES [dbo].[ReportingJobs]([ReportJobId])
    );
END
GO
