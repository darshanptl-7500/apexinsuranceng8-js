/*
    History tables (hist schema) and audit change log
*/
USE [ApexInsurance];
GO

CREATE TABLE [audit].[ChangeLog]
(
    [ChangeLogId]       BIGINT          IDENTITY(1,1) NOT NULL,
    [SchemaName]        NVARCHAR(128)   NOT NULL,
    [TableName]         NVARCHAR(128)   NOT NULL,
    [PrimaryKeyValue]   NVARCHAR(100)   NOT NULL,
    [ChangeType]        CHAR(1)         NOT NULL,
    [ColumnName]        NVARCHAR(128)   NULL,
    [OldValue]          NVARCHAR(MAX)   NULL,
    [NewValue]          NVARCHAR(MAX)   NULL,
    [ChangedBy]         INT             NULL,
    [ChangedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ChangeLog_ChangedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ChangeLog] PRIMARY KEY CLUSTERED ([ChangeLogId]),
    CONSTRAINT [CK_ChangeLog_ChangeType] CHECK ([ChangeType] IN ('I', 'U', 'D'))
);
GO

CREATE TABLE [hist].[Customers]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [CustomerNumber]    NVARCHAR(20)    NOT NULL,
    [LegalName]         NVARCHAR(300)   NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Customers] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Policies]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [PolicyNumber]      NVARCHAR(30)    NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NOT NULL,
    [AnnualPremium]     DECIMAL(18,2)   NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Policies] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Claims]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [ClaimNumber]       NVARCHAR(30)    NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [ClaimStatusCode]   NVARCHAR(20)    NOT NULL,
    [TotalIncurred]     DECIMAL(18,2)   NOT NULL,
    [TotalPaid]         DECIMAL(18,2)   NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Claims] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Brokers]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [BrokerId]          INT             NOT NULL,
    [BrokerCode]        NVARCHAR(20)    NOT NULL,
    [LegalName]         NVARCHAR(300)   NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Brokers] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Invoices]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [InvoiceId]         INT             NOT NULL,
    [InvoiceNumber]     NVARCHAR(30)    NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [TotalAmount]       DECIMAL(18,2)   NOT NULL,
    [AmountPaid]        DECIMAL(18,2)   NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Invoices] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Users]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NOT NULL,
    [Email]             NVARCHAR(256)   NOT NULL,
    [IsActive]          BIT             NOT NULL,
    [IsLocked]          BIT             NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Users] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[Quotes]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [QuoteId]           INT             NOT NULL,
    [QuoteNumber]       NVARCHAR(30)    NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [QuotedPremium]     DECIMAL(18,2)   NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_Quotes] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO

CREATE TABLE [hist].[PolicyCoverages]
(
    [HistoryId]         BIGINT          IDENTITY(1,1) NOT NULL,
    [PolicyCoverageId]  INT             NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [CoverageId]        INT             NOT NULL,
    [LimitAmount]       DECIMAL(18,2)   NOT NULL,
    [PremiumAmount]     DECIMAL(18,2)   NOT NULL,
    [ValidFrom]         DATETIME2(0)    NOT NULL,
    [ValidTo]           DATETIME2(0)    NULL,
    [ChangedBy]         INT             NULL,
    CONSTRAINT [PK_hist_PolicyCoverages] PRIMARY KEY CLUSTERED ([HistoryId])
);
GO
