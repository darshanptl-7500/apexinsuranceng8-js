-- Scale-out satellite tables (generated 2026-07-18)
-- Technical debt: inconsistent naming and missing ModifiedBy on purpose
IF OBJECT_ID(N'[dbo].[AgencyBillBatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AgencyBillBatch] (
        [AgencyBillBatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_AgencyBillBatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_AgencyBillBatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_AgencyBillBatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_AgencyBillBatch_Status] ON [dbo].[AgencyBillBatch]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[AppointmentHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AppointmentHistory] (
        [AppointmentHistoryId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_AppointmentHistory_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_AppointmentHistory_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_AppointmentHistory_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_AppointmentHistory_Status] ON [dbo].[AppointmentHistory]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[BindRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BindRequest] (
        [BindRequestId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_BindRequest_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_BindRequest_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_BindRequest_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_BindRequest_Status] ON [dbo].[BindRequest]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[BlanketCoverage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BlanketCoverage] (
        [BlanketCoverageId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_BlanketCoverage_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_BlanketCoverage_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_BlanketCoverage_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_BlanketCoverage_Status] ON [dbo].[BlanketCoverage]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[BordereauxLine]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BordereauxLine] (
        [BordereauxLineId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_BordereauxLine_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_BordereauxLine_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_BordereauxLine_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_BordereauxLine_Status] ON [dbo].[BordereauxLine]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[BuildingLocation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BuildingLocation] (
        [BuildingLocationId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_BuildingLocation_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_BuildingLocation_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_BuildingLocation_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_BuildingLocation_Status] ON [dbo].[BuildingLocation]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[BusinessInterruption]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BusinessInterruption] (
        [BusinessInterruptionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_BusinessInterruption_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_BusinessInterruption_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_BusinessInterruption_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_BusinessInterruption_Status] ON [dbo].[BusinessInterruption]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CancellationNotice]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CancellationNotice] (
        [CancellationNoticeId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CancellationNotice_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CancellationNotice_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CancellationNotice_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_CancellationNotice_Status] ON [dbo].[CancellationNotice]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CertificateHolder]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CertificateHolder] (
        [CertificateHolderId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CertificateHolder_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CertificateHolder_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CertificateHolder_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_CertificateHolder_Status] ON [dbo].[CertificateHolder]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CertificateOfInsurance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CertificateOfInsurance] (
        [CertificateOfInsuranceId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CertificateOfInsurance_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CertificateOfInsurance_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CertificateOfInsurance_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_CertificateOfInsurance_Status] ON [dbo].[CertificateOfInsurance]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimantParty]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimantParty] (
        [ClaimantPartyId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimantParty_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimantParty_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimantParty_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ClaimantParty_Status] ON [dbo].[ClaimantParty]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimAssignment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimAssignment] (
        [ClaimAssignmentId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimAssignment_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimAssignment_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimAssignment_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ClaimAssignment_Status] ON [dbo].[ClaimAssignment]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimChecklist]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimChecklist] (
        [ClaimChecklistId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimChecklist_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimChecklist_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimChecklist_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClaimChecklist_Status] ON [dbo].[ClaimChecklist]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimDiaryNote]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimDiaryNote] (
        [ClaimDiaryNoteId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimDiaryNote_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimDiaryNote_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimDiaryNote_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClaimDiaryNote_Status] ON [dbo].[ClaimDiaryNote]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimDocumentLink]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimDocumentLink] (
        [ClaimDocumentLinkId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimDocumentLink_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimDocumentLink_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimDocumentLink_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ClaimDocumentLink_Status] ON [dbo].[ClaimDocumentLink]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimLitigationEvent]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimLitigationEvent] (
        [ClaimLitigationEventId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimLitigationEvent_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimLitigationEvent_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimLitigationEvent_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClaimLitigationEvent_Status] ON [dbo].[ClaimLitigationEvent]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimNote]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimNote] (
        [ClaimNoteId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimNote_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimNote_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimNote_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ClaimNote_Status] ON [dbo].[ClaimNote]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimParty]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimParty] (
        [ClaimPartyId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimParty_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimParty_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimParty_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClaimParty_Status] ON [dbo].[ClaimParty]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimReserveHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimReserveHistory] (
        [ClaimReserveHistoryId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimReserveHistory_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimReserveHistory_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimReserveHistory_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ClaimReserveHistory_Status] ON [dbo].[ClaimReserveHistory]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClaimSubrogation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClaimSubrogation] (
        [ClaimSubrogationId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClaimSubrogation_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClaimSubrogation_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClaimSubrogation_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClaimSubrogation_Status] ON [dbo].[ClaimSubrogation]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ClearanceMatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ClearanceMatch] (
        [ClearanceMatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ClearanceMatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ClearanceMatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ClearanceMatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ClearanceMatch_Status] ON [dbo].[ClearanceMatch]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CommissionAdjustment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CommissionAdjustment] (
        [CommissionAdjustmentId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CommissionAdjustment_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CommissionAdjustment_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CommissionAdjustment_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_CommissionAdjustment_Status] ON [dbo].[CommissionAdjustment]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CommissionRule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CommissionRule] (
        [CommissionRuleId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CommissionRule_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CommissionRule_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CommissionRule_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_CommissionRule_Status] ON [dbo].[CommissionRule]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ComplianceItem]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ComplianceItem] (
        [ComplianceItemId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ComplianceItem_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ComplianceItem_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ComplianceItem_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ComplianceItem_Status] ON [dbo].[ComplianceItem]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ConflictCheck]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ConflictCheck] (
        [ConflictCheckId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ConflictCheck_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ConflictCheck_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ConflictCheck_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ConflictCheck_Status] ON [dbo].[ConflictCheck]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CoverageEndorsement]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CoverageEndorsement] (
        [CoverageEndorsementId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CoverageEndorsement_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CoverageEndorsement_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CoverageEndorsement_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_CoverageEndorsement_Status] ON [dbo].[CoverageEndorsement]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CoverageSchedule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CoverageSchedule] (
        [CoverageScheduleId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CoverageSchedule_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CoverageSchedule_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CoverageSchedule_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_CoverageSchedule_Status] ON [dbo].[CoverageSchedule]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[CatastropheCode]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CatastropheCode] (
        [CatastropheCodeId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_CatastropheCode_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_CatastropheCode_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_CatastropheCode_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_CatastropheCode_Status] ON [dbo].[CatastropheCode]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[DeductibleSchedule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DeductibleSchedule] (
        [DeductibleScheduleId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_DeductibleSchedule_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_DeductibleSchedule_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_DeductibleSchedule_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_DeductibleSchedule_Status] ON [dbo].[DeductibleSchedule]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[DirectBillAccount]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DirectBillAccount] (
        [DirectBillAccountId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_DirectBillAccount_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_DirectBillAccount_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_DirectBillAccount_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_DirectBillAccount_Status] ON [dbo].[DirectBillAccount]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[DocumentIndex]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentIndex] (
        [DocumentIndexId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_DocumentIndex_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_DocumentIndex_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_DocumentIndex_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_DocumentIndex_Status] ON [dbo].[DocumentIndex]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[DocumentRetention]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentRetention] (
        [DocumentRetentionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_DocumentRetention_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_DocumentRetention_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_DocumentRetention_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_DocumentRetention_Status] ON [dbo].[DocumentRetention]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[EndorsementBatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EndorsementBatch] (
        [EndorsementBatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_EndorsementBatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_EndorsementBatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_EndorsementBatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_EndorsementBatch_Status] ON [dbo].[EndorsementBatch]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[EndorsementLine]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EndorsementLine] (
        [EndorsementLineId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_EndorsementLine_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_EndorsementLine_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_EndorsementLine_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_EndorsementLine_Status] ON [dbo].[EndorsementLine]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ExposureUnit]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ExposureUnit] (
        [ExposureUnitId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ExposureUnit_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ExposureUnit_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ExposureUnit_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ExposureUnit_Status] ON [dbo].[ExposureUnit]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[FacultativePlacement]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[FacultativePlacement] (
        [FacultativePlacementId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_FacultativePlacement_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_FacultativePlacement_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_FacultativePlacement_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_FacultativePlacement_Status] ON [dbo].[FacultativePlacement]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[FinanceCharge]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[FinanceCharge] (
        [FinanceChargeId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_FinanceCharge_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_FinanceCharge_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_FinanceCharge_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_FinanceCharge_Status] ON [dbo].[FinanceCharge]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[FraudIndicator]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[FraudIndicator] (
        [FraudIndicatorId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_FraudIndicator_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_FraudIndicator_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_FraudIndicator_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_FraudIndicator_Status] ON [dbo].[FraudIndicator]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[GlAccountMapping]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[GlAccountMapping] (
        [GlAccountMappingId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_GlAccountMapping_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_GlAccountMapping_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_GlAccountMapping_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_GlAccountMapping_Status] ON [dbo].[GlAccountMapping]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[HazardScore]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[HazardScore] (
        [HazardScoreId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_HazardScore_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_HazardScore_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_HazardScore_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_HazardScore_Status] ON [dbo].[HazardScore]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[Installment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Installment] (
        [InstallmentId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_Installment_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_Installment_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_Installment_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_Installment_Status] ON [dbo].[Installment]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[InsuredLocation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InsuredLocation] (
        [InsuredLocationId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_InsuredLocation_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_InsuredLocation_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_InsuredLocation_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_InsuredLocation_Status] ON [dbo].[InsuredLocation]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[InsuredParty]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InsuredParty] (
        [InsuredPartyId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_InsuredParty_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_InsuredParty_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_InsuredParty_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_InsuredParty_Status] ON [dbo].[InsuredParty]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[InvoiceReminder]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InvoiceReminder] (
        [InvoiceReminderId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_InvoiceReminder_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_InvoiceReminder_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_InvoiceReminder_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_InvoiceReminder_Status] ON [dbo].[InvoiceReminder]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[KycCheck]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[KycCheck] (
        [KycCheckId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_KycCheck_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_KycCheck_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_KycCheck_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_KycCheck_Status] ON [dbo].[KycCheck]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[LedgerBatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LedgerBatch] (
        [LedgerBatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_LedgerBatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_LedgerBatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_LedgerBatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_LedgerBatch_Status] ON [dbo].[LedgerBatch]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[LegalEntity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LegalEntity] (
        [LegalEntityId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_LegalEntity_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_LegalEntity_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_LegalEntity_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_LegalEntity_Status] ON [dbo].[LegalEntity]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[LimitSchedule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LimitSchedule] (
        [LimitScheduleId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_LimitSchedule_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_LimitSchedule_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_LimitSchedule_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_LimitSchedule_Status] ON [dbo].[LimitSchedule]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[LossRunRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LossRunRequest] (
        [LossRunRequestId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_LossRunRequest_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_LossRunRequest_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_LossRunRequest_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_LossRunRequest_Status] ON [dbo].[LossRunRequest]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[MailroomItem]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MailroomItem] (
        [MailroomItemId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_MailroomItem_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_MailroomItem_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_MailroomItem_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_MailroomItem_Status] ON [dbo].[MailroomItem]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ManualRateOverride]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ManualRateOverride] (
        [ManualRateOverrideId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ManualRateOverride_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ManualRateOverride_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ManualRateOverride_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ManualRateOverride_Status] ON [dbo].[ManualRateOverride]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[MedicalBillLine]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MedicalBillLine] (
        [MedicalBillLineId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_MedicalBillLine_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_MedicalBillLine_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_MedicalBillLine_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_MedicalBillLine_Status] ON [dbo].[MedicalBillLine]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[MidtermAdjustment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MidtermAdjustment] (
        [MidtermAdjustmentId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_MidtermAdjustment_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_MidtermAdjustment_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_MidtermAdjustment_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_MidtermAdjustment_Status] ON [dbo].[MidtermAdjustment]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[NaicsMapping]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[NaicsMapping] (
        [NaicsMappingId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_NaicsMapping_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_NaicsMapping_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_NaicsMapping_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_NaicsMapping_Status] ON [dbo].[NaicsMapping]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[OccupancyClass]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OccupancyClass] (
        [OccupancyClassId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_OccupancyClass_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_OccupancyClass_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_OccupancyClass_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_OccupancyClass_Status] ON [dbo].[OccupancyClass]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PaymentPlan]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PaymentPlan] (
        [PaymentPlanId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PaymentPlan_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PaymentPlan_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PaymentPlan_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_PaymentPlan_Status] ON [dbo].[PaymentPlan]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyBinder]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyBinder] (
        [PolicyBinderId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyBinder_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyBinder_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyBinder_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PolicyBinder_Status] ON [dbo].[PolicyBinder]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyCondition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyCondition] (
        [PolicyConditionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyCondition_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyCondition_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyCondition_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_PolicyCondition_Status] ON [dbo].[PolicyCondition]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyExclusion]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyExclusion] (
        [PolicyExclusionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyExclusion_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyExclusion_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyExclusion_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_PolicyExclusion_Status] ON [dbo].[PolicyExclusion]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyForm]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyForm] (
        [PolicyFormId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyForm_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyForm_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyForm_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PolicyForm_Status] ON [dbo].[PolicyForm]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyFormEdition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyFormEdition] (
        [PolicyFormEditionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyFormEdition_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyFormEdition_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyFormEdition_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_PolicyFormEdition_Status] ON [dbo].[PolicyFormEdition]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicyNote]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicyNote] (
        [PolicyNoteId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicyNote_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicyNote_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicyNote_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PolicyNote_Status] ON [dbo].[PolicyNote]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PolicySubjectivity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PolicySubjectivity] (
        [PolicySubjectivityId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PolicySubjectivity_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PolicySubjectivity_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PolicySubjectivity_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PolicySubjectivity_Status] ON [dbo].[PolicySubjectivity]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PremiumAudit]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PremiumAudit] (
        [PremiumAuditId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PremiumAudit_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PremiumAudit_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PremiumAudit_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PremiumAudit_Status] ON [dbo].[PremiumAudit]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[PremiumFinance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PremiumFinance] (
        [PremiumFinanceId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_PremiumFinance_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_PremiumFinance_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_PremiumFinance_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_PremiumFinance_Status] ON [dbo].[PremiumFinance]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ProducerAppointment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ProducerAppointment] (
        [ProducerAppointmentId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ProducerAppointment_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ProducerAppointment_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ProducerAppointment_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ProducerAppointment_Status] ON [dbo].[ProducerAppointment]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ProducerLicense]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ProducerLicense] (
        [ProducerLicenseId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ProducerLicense_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ProducerLicense_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ProducerLicense_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ProducerLicense_Status] ON [dbo].[ProducerLicense]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[QuoteComparison]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[QuoteComparison] (
        [QuoteComparisonId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_QuoteComparison_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_QuoteComparison_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_QuoteComparison_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_QuoteComparison_Status] ON [dbo].[QuoteComparison]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[QuoteOption]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[QuoteOption] (
        [QuoteOptionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_QuoteOption_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_QuoteOption_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_QuoteOption_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_QuoteOption_Status] ON [dbo].[QuoteOption]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[QuoteSubjectivity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[QuoteSubjectivity] (
        [QuoteSubjectivityId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_QuoteSubjectivity_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_QuoteSubjectivity_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_QuoteSubjectivity_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_QuoteSubjectivity_Status] ON [dbo].[QuoteSubjectivity]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RateTable]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RateTable] (
        [RateTableId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RateTable_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RateTable_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RateTable_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_RateTable_Status] ON [dbo].[RateTable]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RateTableVersion]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RateTableVersion] (
        [RateTableVersionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RateTableVersion_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RateTableVersion_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RateTableVersion_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_RateTableVersion_Status] ON [dbo].[RateTableVersion]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ReinsuranceCession]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReinsuranceCession] (
        [ReinsuranceCessionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ReinsuranceCession_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ReinsuranceCession_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ReinsuranceCession_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_ReinsuranceCession_Status] ON [dbo].[ReinsuranceCession]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ReinsuranceTreaty]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ReinsuranceTreaty] (
        [ReinsuranceTreatyId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ReinsuranceTreaty_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ReinsuranceTreaty_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ReinsuranceTreaty_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ReinsuranceTreaty_Status] ON [dbo].[ReinsuranceTreaty]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RenewalBatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RenewalBatch] (
        [RenewalBatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RenewalBatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RenewalBatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RenewalBatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_RenewalBatch_Status] ON [dbo].[RenewalBatch]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RenewalOffer]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RenewalOffer] (
        [RenewalOfferId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RenewalOffer_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RenewalOffer_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RenewalOffer_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_RenewalOffer_Status] ON [dbo].[RenewalOffer]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RiskLocation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RiskLocation] (
        [RiskLocationId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RiskLocation_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RiskLocation_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RiskLocation_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_RiskLocation_Status] ON [dbo].[RiskLocation]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[RiskSurvey]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RiskSurvey] (
        [RiskSurveyId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_RiskSurvey_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_RiskSurvey_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_RiskSurvey_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        ,
        [ModifiedDate] DATETIME2 NULL,
        [ModifiedBy] NVARCHAR(100) NULL
    );
    CREATE INDEX [IX_RiskSurvey_Status] ON [dbo].[RiskSurvey]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[SanctionHit]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SanctionHit] (
        [SanctionHitId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_SanctionHit_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_SanctionHit_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_SanctionHit_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_SanctionHit_Status] ON [dbo].[SanctionHit]([StatusCode], [IsDeleted]);
END
GO
IF OBJECT_ID(N'[dbo].[ScanBatch]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ScanBatch] (
        [ScanBatchId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ExternalKey] NVARCHAR(50) NULL,
        [Name] NVARCHAR(200) NULL,
        [StatusCode] NVARCHAR(30) NOT NULL CONSTRAINT [DF_ScanBatch_Status] DEFAULT ('NEW'),
        [Amount] DECIMAL(18,2) NULL,
        [ParentId] INT NULL,
        [IsDeleted] BIT NOT NULL CONSTRAINT [DF_ScanBatch_Del] DEFAULT (0),
        [CreatedDate] DATETIME2 NOT NULL CONSTRAINT [DF_ScanBatch_Created] DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] NVARCHAR(100) NULL
        
    );
    CREATE INDEX [IX_ScanBatch_Status] ON [dbo].[ScanBatch]([StatusCode], [IsDeleted]);
END
GO