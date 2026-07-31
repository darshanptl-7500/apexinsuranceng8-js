/*
    Claims domain tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[FnolIntake]
(
    [FnolId]            INT             IDENTITY(1,1) NOT NULL,
    [IntakeNumber]      NVARCHAR(30)    NOT NULL,
    [PolicyId]          INT             NULL,
    [PolicyNumber]      NVARCHAR(30)    NULL,
    [ReportedBy]        NVARCHAR(200)   NOT NULL,
    [ReportedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_FnolIntake_ReportedDate] DEFAULT (SYSUTCDATETIME()),
    [LossDate]          DATETIME2(0)    NOT NULL,
    [LossDescription]   NVARCHAR(MAX)   NOT NULL,
    [LossLocation]      NVARCHAR(500)   NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ChannelCode]       NVARCHAR(20)    NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_FnolIntake_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_FnolIntake] PRIMARY KEY CLUSTERED ([FnolId]),
    CONSTRAINT [UQ_FnolIntake_IntakeNumber] UNIQUE ([IntakeNumber]),
    CONSTRAINT [FK_FnolIntake_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[Claims]
(
    [ClaimId]           INT             IDENTITY(1,1) NOT NULL,
    [ClaimNumber]       NVARCHAR(30)    NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [FnolId]            INT             NULL,
    [CustomerId]        INT             NOT NULL,
    [ClaimStatusCode]   NVARCHAR(20)    NOT NULL,
    [ClaimTypeCode]     NVARCHAR(20)    NOT NULL,
    [LossDate]          DATETIME2(0)    NOT NULL,
    [ReportedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_Claims_ReportedDate] DEFAULT (SYSUTCDATETIME()),
    [ClosedDate]        DATETIME2(0)    NULL,
    [LossDescription]   NVARCHAR(MAX)   NOT NULL,
    [LossLocation]      NVARCHAR(500)   NULL,
    [AdjusterId]        INT             NULL,
    [SupervisorId]      INT             NULL,
    [TotalIncurred]     DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_Claims_TotalIncurred] DEFAULT (0),
    [TotalPaid]         DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_Claims_TotalPaid] DEFAULT (0),
    [TotalReserved]     DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_Claims_TotalReserved] DEFAULT (0),
    [IsLitigated]       BIT             NOT NULL CONSTRAINT [DF_Claims_IsLitigated] DEFAULT (0),
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Claims_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Claims_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Claims] PRIMARY KEY CLUSTERED ([ClaimId]),
    CONSTRAINT [UQ_Claims_ClaimNumber] UNIQUE ([ClaimNumber]),
    CONSTRAINT [FK_Claims_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId]),
    CONSTRAINT [FK_Claims_FnolIntake] FOREIGN KEY ([FnolId]) REFERENCES [dbo].[FnolIntake]([FnolId]),
    CONSTRAINT [FK_Claims_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId])
);
GO

CREATE TABLE [dbo].[ClaimEvents]
(
    [ClaimEventId]      BIGINT          IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [EventTypeCode]     NVARCHAR(30)    NOT NULL,
    [EventDate]         DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimEvents_EventDate] DEFAULT (SYSUTCDATETIME()),
    [EventDescription]  NVARCHAR(1000)  NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimEvents_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimEvents] PRIMARY KEY CLUSTERED ([ClaimEventId]),
    CONSTRAINT [FK_ClaimEvents_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId])
);
GO

CREATE TABLE [dbo].[ClaimReserves]
(
    [ReserveId]         INT             IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [ReserveTypeCode]   NVARCHAR(20)    NOT NULL,
    [ReserveAmount]     DECIMAL(18,2)   NOT NULL,
    [PreviousAmount]    DECIMAL(18,2)   NULL,
    [ReasonCode]        NVARCHAR(20)    NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimReserves_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimReserves] PRIMARY KEY CLUSTERED ([ReserveId]),
    CONSTRAINT [FK_ClaimReserves_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId]),
    CONSTRAINT [CK_ClaimReserves_Amount] CHECK ([ReserveAmount] >= 0)
);
GO

CREATE TABLE [dbo].[ClaimPayments]
(
    [PaymentId]         INT             IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [PayeeName]         NVARCHAR(300)   NOT NULL,
    [PaymentTypeCode]   NVARCHAR(20)    NOT NULL,
    [PaymentAmount]     DECIMAL(18,2)   NOT NULL,
    [PaymentDate]       DATE            NOT NULL,
    [CheckNumber]       NVARCHAR(30)    NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ApprovedBy]        INT             NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimPayments_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimPayments] PRIMARY KEY CLUSTERED ([PaymentId]),
    CONSTRAINT [FK_ClaimPayments_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId]),
    CONSTRAINT [CK_ClaimPayments_Amount] CHECK ([PaymentAmount] > 0)
);
GO

CREATE TABLE [dbo].[ClaimRecoveries]
(
    [RecoveryId]        INT             IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [RecoveryTypeCode]  NVARCHAR(20)    NOT NULL,
    [RecoveryAmount]    DECIMAL(18,2)   NOT NULL,
    [RecoveryDate]      DATE            NOT NULL,
    [SourceDescription] NVARCHAR(500)   NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimRecoveries_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimRecoveries] PRIMARY KEY CLUSTERED ([RecoveryId]),
    CONSTRAINT [FK_ClaimRecoveries_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId])
);
GO

CREATE TABLE [dbo].[ClaimLitigation]
(
    [LitigationId]      INT             IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [CaseNumber]        NVARCHAR(50)    NULL,
    [CourtName]         NVARCHAR(200)   NULL,
    [AttorneyName]      NVARCHAR(200)   NULL,
    [LitigationStatusCode] NVARCHAR(20) NOT NULL,
    [FiledDate]         DATE            NULL,
    [TrialDate]         DATE            NULL,
    [SettlementAmount]  DECIMAL(18,2)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimLitigation_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimLitigation] PRIMARY KEY CLUSTERED ([LitigationId]),
    CONSTRAINT [FK_ClaimLitigation_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId])
);
GO

CREATE TABLE [dbo].[ClaimFraudReviews]
(
    [FraudReviewId]     INT             IDENTITY(1,1) NOT NULL,
    [ClaimId]           INT             NOT NULL,
    [ReviewStatusCode]  NVARCHAR(20)    NOT NULL,
    [RiskScore]         DECIMAL(5,2)    NULL,
    [ReviewNotes]       NVARCHAR(MAX)   NULL,
    [ReviewedBy]        INT             NULL,
    [ReviewDate]        DATETIME2(0)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ClaimFraudReviews_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ClaimFraudReviews] PRIMARY KEY CLUSTERED ([FraudReviewId]),
    CONSTRAINT [FK_ClaimFraudReviews_Claims] FOREIGN KEY ([ClaimId]) REFERENCES [dbo].[Claims]([ClaimId])
);
GO
