/*
    Policy, underwriting, and quoting tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Submissions]
(
    [SubmissionId]      INT             IDENTITY(1,1) NOT NULL,
    [SubmissionNumber]  NVARCHAR(30)    NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [BrokerId]          INT             NULL,
    [ProductId]         INT             NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ReceivedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_Submissions_ReceivedDate] DEFAULT (SYSUTCDATETIME()),
    [TargetEffectiveDate] DATE          NULL,
    [UnderwriterId]     INT             NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Submissions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Submissions] PRIMARY KEY CLUSTERED ([SubmissionId]),
    CONSTRAINT [UQ_Submissions_SubmissionNumber] UNIQUE ([SubmissionNumber]),
    CONSTRAINT [FK_Submissions_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_Submissions_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId]),
    CONSTRAINT [FK_Submissions_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId])
);
GO

CREATE TABLE [dbo].[Quotes]
(
    [QuoteId]           INT             IDENTITY(1,1) NOT NULL,
    [QuoteNumber]       NVARCHAR(30)    NOT NULL,
    [SubmissionId]      INT             NULL,
    [CustomerId]        INT             NOT NULL,
    [BrokerId]          INT             NULL,
    [ProductId]         INT             NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [QuotedPremium]     DECIMAL(18,2)   NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NOT NULL,
    [QuoteValidUntil]   DATE            NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Quotes_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Quotes] PRIMARY KEY CLUSTERED ([QuoteId]),
    CONSTRAINT [UQ_Quotes_QuoteNumber] UNIQUE ([QuoteNumber]),
    CONSTRAINT [FK_Quotes_Submissions] FOREIGN KEY ([SubmissionId]) REFERENCES [dbo].[Submissions]([SubmissionId]),
    CONSTRAINT [FK_Quotes_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_Quotes_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId]),
    CONSTRAINT [FK_Quotes_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId])
);
GO

CREATE TABLE [dbo].[Risks]
(
    [RiskId]            INT             IDENTITY(1,1) NOT NULL,
    [SubmissionId]      INT             NULL,
    [QuoteId]           INT             NULL,
    [RiskDescription]   NVARCHAR(500)   NOT NULL,
    [RiskTypeCode]      NVARCHAR(20)    NOT NULL,
    [LocationAddress]   NVARCHAR(500)   NULL,
    [StateCode]         NVARCHAR(2)     NULL,
    [ExposureAmount]    DECIMAL(18,2)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Risks_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Risks] PRIMARY KEY CLUSTERED ([RiskId]),
    CONSTRAINT [FK_Risks_Submissions] FOREIGN KEY ([SubmissionId]) REFERENCES [dbo].[Submissions]([SubmissionId]),
    CONSTRAINT [FK_Risks_Quotes] FOREIGN KEY ([QuoteId]) REFERENCES [dbo].[Quotes]([QuoteId])
);
GO

CREATE TABLE [dbo].[RiskAssessments]
(
    [AssessmentId]      INT             IDENTITY(1,1) NOT NULL,
    [RiskId]            INT             NOT NULL,
    [AssessmentTypeCode] NVARCHAR(20)   NOT NULL,
    [Score]             DECIMAL(5,2)    NULL,
    [RatingCode]        NVARCHAR(10)    NULL,
    [AssessmentNotes]   NVARCHAR(MAX)   NULL,
    [AssessedBy]        INT             NULL,
    [AssessmentDate]    DATETIME2(0)    NOT NULL CONSTRAINT [DF_RiskAssessments_AssessmentDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_RiskAssessments] PRIMARY KEY CLUSTERED ([AssessmentId]),
    CONSTRAINT [FK_RiskAssessments_Risks] FOREIGN KEY ([RiskId]) REFERENCES [dbo].[Risks]([RiskId])
);
GO

CREATE TABLE [dbo].[UnderwritingReferrals]
(
    [ReferralId]        INT             IDENTITY(1,1) NOT NULL,
    [SubmissionId]      INT             NOT NULL,
    [ReferralReasonCode] NVARCHAR(20)   NOT NULL,
    [PriorityCode]      NVARCHAR(10)    NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [AssignedTo]        INT             NULL,
    [ReferralNotes]     NVARCHAR(MAX)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_UnderwritingReferrals_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ResolvedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_UnderwritingReferrals] PRIMARY KEY CLUSTERED ([ReferralId]),
    CONSTRAINT [FK_UnderwritingReferrals_Submissions] FOREIGN KEY ([SubmissionId]) REFERENCES [dbo].[Submissions]([SubmissionId])
);
GO

CREATE TABLE [dbo].[Policies]
(
    [PolicyId]          INT             IDENTITY(1,1) NOT NULL,
    [PolicyNumber]      NVARCHAR(30)    NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [BrokerId]          INT             NULL,
    [ProductId]         INT             NOT NULL,
    [QuoteId]           INT             NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NOT NULL,
    [CancellationDate]  DATE            NULL,
    [WrittenPremium]    DECIMAL(18,2)   NOT NULL,
    [AnnualPremium]     DECIMAL(18,2)   NOT NULL,
    [CurrencyCode]      NVARCHAR(3)     NOT NULL CONSTRAINT [DF_Policies_CurrencyCode] DEFAULT (N'USD'),
    [BillingFrequencyCode] NVARCHAR(10) NOT NULL CONSTRAINT [DF_Policies_BillingFrequencyCode] DEFAULT (N'Annual'),
    [UnderwriterId]     INT             NULL,
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Policies_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Policies_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Policies] PRIMARY KEY CLUSTERED ([PolicyId]),
    CONSTRAINT [UQ_Policies_PolicyNumber] UNIQUE ([PolicyNumber]),
    CONSTRAINT [FK_Policies_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_Policies_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId]),
    CONSTRAINT [FK_Policies_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId]),
    CONSTRAINT [FK_Policies_Quotes] FOREIGN KEY ([QuoteId]) REFERENCES [dbo].[Quotes]([QuoteId]),
    CONSTRAINT [CK_Policies_Dates] CHECK ([ExpirationDate] > [EffectiveDate])
);
GO

CREATE TABLE [dbo].[PolicyVersions]
(
    [PolicyVersionId]   INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [VersionNumber]     INT             NOT NULL,
    [VersionTypeCode]   NVARCHAR(20)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NOT NULL,
    [ChangeDescription] NVARCHAR(1000)  NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyVersions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyVersions] PRIMARY KEY CLUSTERED ([PolicyVersionId]),
    CONSTRAINT [FK_PolicyVersions_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId]),
    CONSTRAINT [UQ_PolicyVersions_Policy_Version] UNIQUE ([PolicyId], [VersionNumber])
);
GO

CREATE TABLE [dbo].[PolicyCoverages]
(
    [PolicyCoverageId]  INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [CoverageId]        INT             NOT NULL,
    [LimitAmount]       DECIMAL(18,2)   NOT NULL,
    [DeductibleAmount]  DECIMAL(18,2)   NULL,
    [PremiumAmount]     DECIMAL(18,2)   NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyCoverages_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyCoverages] PRIMARY KEY CLUSTERED ([PolicyCoverageId]),
    CONSTRAINT [FK_PolicyCoverages_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId]),
    CONSTRAINT [FK_PolicyCoverages_Coverages] FOREIGN KEY ([CoverageId]) REFERENCES [dbo].[Coverages]([CoverageId])
);
GO

CREATE TABLE [dbo].[PolicyInsureds]
(
    [PolicyInsuredId]   INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [InsuredName]       NVARCHAR(300)   NOT NULL,
    [InsuredTypeCode]   NVARCHAR(20)    NOT NULL,
    [RelationshipCode]  NVARCHAR(20)    NULL,
    [IsPrimary]         BIT             NOT NULL CONSTRAINT [DF_PolicyInsureds_IsPrimary] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyInsureds_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyInsureds] PRIMARY KEY CLUSTERED ([PolicyInsuredId]),
    CONSTRAINT [FK_PolicyInsureds_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[PolicyPremiums]
(
    [PolicyPremiumId]   INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [PremiumTypeCode]   NVARCHAR(20)    NOT NULL,
    [PremiumAmount]     DECIMAL(18,2)   NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyPremiums_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyPremiums] PRIMARY KEY CLUSTERED ([PolicyPremiumId]),
    CONSTRAINT [FK_PolicyPremiums_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[PolicyRenewals]
(
    [RenewalId]         INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [RenewalStatusCode] NVARCHAR(20)    NOT NULL,
    [RenewalEffectiveDate] DATE         NOT NULL,
    [ProposedPremium]   DECIMAL(18,2)   NULL,
    [RenewalQuoteId]    INT             NULL,
    [ProcessedDate]     DATETIME2(0)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyRenewals_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyRenewals] PRIMARY KEY CLUSTERED ([RenewalId]),
    CONSTRAINT [FK_PolicyRenewals_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[PolicyCancellations]
(
    [CancellationId]    INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [CancellationTypeCode] NVARCHAR(20) NOT NULL,
    [CancellationReasonCode] NVARCHAR(20) NOT NULL,
    [CancellationDate]  DATE            NOT NULL,
    [ReturnPremium]     DECIMAL(18,2)   NULL,
    [RequestedBy]       NVARCHAR(50)    NULL,
    [ApprovedBy]        INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyCancellations_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyCancellations] PRIMARY KEY CLUSTERED ([CancellationId]),
    CONSTRAINT [FK_PolicyCancellations_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[PolicyEndorsements]
(
    [EndorsementId]     INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [EndorsementTypeId] INT             NOT NULL,
    [EndorsementNumber] NVARCHAR(20)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [PremiumChange]     DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_PolicyEndorsements_PremiumChange] DEFAULT (0),
    [Description]       NVARCHAR(1000)  NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PolicyEndorsements_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PolicyEndorsements] PRIMARY KEY CLUSTERED ([EndorsementId]),
    CONSTRAINT [FK_PolicyEndorsements_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId]),
    CONSTRAINT [FK_PolicyEndorsements_EndorsementTypes] FOREIGN KEY ([EndorsementTypeId]) REFERENCES [dbo].[EndorsementTypes]([EndorsementTypeId])
);
GO

-- Deferred FK: BrokerCommissions -> Products
ALTER TABLE [dbo].[BrokerCommissions]
    ADD CONSTRAINT [FK_BrokerCommissions_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId]);
GO
