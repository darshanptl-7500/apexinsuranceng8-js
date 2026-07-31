/*
    Notification & messaging tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[NotificationTemplates]
(
    [TemplateId]        INT             IDENTITY(1,1) NOT NULL,
    [TemplateCode]      NVARCHAR(50)    NOT NULL,
    [TemplateName]      NVARCHAR(200)   NOT NULL,
    [ChannelCode]       NVARCHAR(20)    NOT NULL,
    [Subject]           NVARCHAR(500)   NULL,
    [BodyTemplate]      NVARCHAR(MAX)   NOT NULL,
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_NotificationTemplates_IsActive] DEFAULT (1),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_NotificationTemplates_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_NotificationTemplates] PRIMARY KEY CLUSTERED ([TemplateId]),
    CONSTRAINT [UQ_NotificationTemplates_TemplateCode] UNIQUE ([TemplateCode])
);
GO

CREATE TABLE [dbo].[Notifications]
(
    [NotificationId]    BIGINT          IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NULL,
    [CustomerId]        INT             NULL,
    [TemplateId]        INT             NULL,
    [ChannelCode]       NVARCHAR(20)    NOT NULL,
    [Subject]           NVARCHAR(500)   NULL,
    [Body]              NVARCHAR(MAX)   NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [SentDate]          DATETIME2(0)    NULL,
    [ReadDate]          DATETIME2(0)    NULL,
    [EntityType]        NVARCHAR(50)    NULL,
    [EntityId]          INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Notifications_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Notifications] PRIMARY KEY CLUSTERED ([NotificationId]),
    CONSTRAINT [FK_Notifications_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId]),
    CONSTRAINT [FK_Notifications_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_Notifications_Templates] FOREIGN KEY ([TemplateId]) REFERENCES [dbo].[NotificationTemplates]([TemplateId])
);
GO

CREATE TABLE [dbo].[EmailQueue]
(
    [EmailQueueId]      BIGINT          IDENTITY(1,1) NOT NULL,
    [ToAddress]         NVARCHAR(500)   NOT NULL,
    [CcAddress]         NVARCHAR(500)   NULL,
    [BccAddress]        NVARCHAR(500)   NULL,
    [FromAddress]       NVARCHAR(256)   NOT NULL,
    [Subject]           NVARCHAR(500)   NOT NULL,
    [Body]              NVARCHAR(MAX)   NOT NULL,
    [IsHtml]            BIT             NOT NULL CONSTRAINT [DF_EmailQueue_IsHtml] DEFAULT (1),
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [Priority]          INT             NOT NULL CONSTRAINT [DF_EmailQueue_Priority] DEFAULT (5),
    [RetryCount]        INT             NOT NULL CONSTRAINT [DF_EmailQueue_RetryCount] DEFAULT (0),
    [ScheduledDate]     DATETIME2(0)    NULL,
    [SentDate]          DATETIME2(0)    NULL,
    [ErrorMessage]      NVARCHAR(1000)  NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_EmailQueue_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_EmailQueue] PRIMARY KEY CLUSTERED ([EmailQueueId])
);
GO

CREATE TABLE [dbo].[SmsQueue]
(
    [SmsQueueId]        BIGINT          IDENTITY(1,1) NOT NULL,
    [ToPhoneNumber]     NVARCHAR(30)    NOT NULL,
    [MessageBody]       NVARCHAR(1600)  NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [RetryCount]        INT             NOT NULL CONSTRAINT [DF_SmsQueue_RetryCount] DEFAULT (0),
    [ScheduledDate]     DATETIME2(0)    NULL,
    [SentDate]          DATETIME2(0)    NULL,
    [ErrorMessage]      NVARCHAR(500)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_SmsQueue_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SmsQueue] PRIMARY KEY CLUSTERED ([SmsQueueId])
);
GO
