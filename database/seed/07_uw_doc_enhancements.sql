/*
    Underwriting enhancements: QuoteVersions, UwAuthorityLimits, seed defaults.
    Idempotent.
*/
USE [ApexInsurance];
GO

IF OBJECT_ID(N'dbo.QuoteVersions', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[QuoteVersions]
    (
        [QuoteVersionId]    INT             IDENTITY(1,1) NOT NULL,
        [QuoteId]           INT             NOT NULL,
        [VersionNumber]     INT             NOT NULL,
        [QuotedPremium]     DECIMAL(18,2)   NOT NULL,
        [StatusCode]        NVARCHAR(20)    NOT NULL,
        [ChangeDescription] NVARCHAR(500)   NULL,
        [CreatedBy]         INT             NULL,
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_QuoteVersions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_QuoteVersions] PRIMARY KEY CLUSTERED ([QuoteVersionId]),
        CONSTRAINT [FK_QuoteVersions_Quotes] FOREIGN KEY ([QuoteId]) REFERENCES [dbo].[Quotes]([QuoteId]),
        CONSTRAINT [UQ_QuoteVersions_Quote_Version] UNIQUE ([QuoteId], [VersionNumber])
    );
END
GO

IF OBJECT_ID(N'dbo.UwAuthorityLimits', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UwAuthorityLimits]
    (
        [AuthorityLimitId]  INT             IDENTITY(1,1) NOT NULL,
        [RoleCode]          NVARCHAR(30)    NOT NULL,
        [ProductId]         INT             NULL,
        [MaxPremium]        DECIMAL(18,2)   NOT NULL,
        [MaxLimit]          DECIMAL(18,2)   NULL,
        [IsActive]          BIT             NOT NULL CONSTRAINT [DF_UwAuthorityLimits_IsActive] DEFAULT (1),
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_UwAuthorityLimits_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UwAuthorityLimits] PRIMARY KEY CLUSTERED ([AuthorityLimitId])
    );
END
GO

IF OBJECT_ID(N'dbo.DocumentApprovals', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentApprovals]
    (
        [DocumentApprovalId] INT            IDENTITY(1,1) NOT NULL,
        [DocumentId]        INT             NOT NULL,
        [StatusCode]        NVARCHAR(20)    NOT NULL,
        [DecisionNotes]     NVARCHAR(1000)  NULL,
        [DecidedBy]         INT             NULL,
        [DecisionDate]      DATETIME2(0)    NULL,
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_DocumentApprovals_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_DocumentApprovals] PRIMARY KEY CLUSTERED ([DocumentApprovalId]),
        CONSTRAINT [FK_DocumentApprovals_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId])
    );
END
GO

IF OBJECT_ID(N'dbo.DocumentShares', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentShares]
    (
        [DocumentShareId]   INT             IDENTITY(1,1) NOT NULL,
        [DocumentId]        INT             NOT NULL,
        [SharedWithEmail]   NVARCHAR(256)   NOT NULL,
        [AccessLevelCode]   NVARCHAR(20)    NOT NULL CONSTRAINT [DF_DocumentShares_Access] DEFAULT (N'Read'),
        [ExpiresOn]         DATE            NULL,
        [CreatedBy]         INT             NULL,
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_DocumentShares_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_DocumentShares] PRIMARY KEY CLUSTERED ([DocumentShareId]),
        CONSTRAINT [FK_DocumentShares_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId])
    );
END
GO

-- Default authority limits
IF NOT EXISTS (SELECT 1 FROM dbo.UwAuthorityLimits WHERE RoleCode = N'UNDERWRITER')
BEGIN
    INSERT INTO dbo.UwAuthorityLimits (RoleCode, ProductId, MaxPremium, MaxLimit, IsActive)
    VALUES (N'UNDERWRITER', NULL, 100000, 1000000, 1),
           (N'ADMIN', NULL, 999999999, 999999999, 1);
END
GO

PRINT N'UW / Documents enhancement tables applied.';
GO
