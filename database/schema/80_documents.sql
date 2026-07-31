/*
    Document management tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Documents]
(
    [DocumentId]        INT             IDENTITY(1,1) NOT NULL,
    [DocumentTypeCode]  NVARCHAR(30)    NOT NULL,
    [Title]             NVARCHAR(500)   NOT NULL,
    [FileName]          NVARCHAR(260)   NOT NULL,
    [MimeType]          NVARCHAR(100)   NOT NULL,
    [FileSizeBytes]     BIGINT          NOT NULL,
    [StoragePath]       NVARCHAR(1000)  NOT NULL,
    [Checksum]          NVARCHAR(64)    NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Documents_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Documents_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Documents] PRIMARY KEY CLUSTERED ([DocumentId])
);
GO

CREATE TABLE [dbo].[DocumentVersions]
(
    [DocumentVersionId] INT             IDENTITY(1,1) NOT NULL,
    [DocumentId]        INT             NOT NULL,
    [VersionNumber]     INT             NOT NULL,
    [FileName]          NVARCHAR(260)   NOT NULL,
    [StoragePath]       NVARCHAR(1000)  NOT NULL,
    [FileSizeBytes]     BIGINT          NOT NULL,
    [UploadedBy]        INT             NULL,
    [UploadedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_DocumentVersions_UploadedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DocumentVersions] PRIMARY KEY CLUSTERED ([DocumentVersionId]),
    CONSTRAINT [FK_DocumentVersions_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId]),
    CONSTRAINT [UQ_DocumentVersions_Doc_Version] UNIQUE ([DocumentId], [VersionNumber])
);
GO

CREATE TABLE [dbo].[DocumentMetadata]
(
    [MetadataId]        INT             IDENTITY(1,1) NOT NULL,
    [DocumentId]        INT             NOT NULL,
    [MetadataKey]       NVARCHAR(100)   NOT NULL,
    [MetadataValue]     NVARCHAR(MAX)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_DocumentMetadata_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DocumentMetadata] PRIMARY KEY CLUSTERED ([MetadataId]),
    CONSTRAINT [FK_DocumentMetadata_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId])
);
GO

CREATE TABLE [dbo].[DocumentLinks]
(
    [DocumentLinkId]    INT             IDENTITY(1,1) NOT NULL,
    [DocumentId]        INT             NOT NULL,
    [EntityType]        NVARCHAR(50)    NOT NULL,
    [EntityId]          INT             NOT NULL,
    [LinkTypeCode]      NVARCHAR(20)    NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_DocumentLinks_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DocumentLinks] PRIMARY KEY CLUSTERED ([DocumentLinkId]),
    CONSTRAINT [FK_DocumentLinks_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId])
);
GO

CREATE TABLE [dbo].[OcrJobs]
(
    [OcrJobId]          INT             IDENTITY(1,1) NOT NULL,
    [DocumentId]        INT             NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [StartedDate]       DATETIME2(0)    NULL,
    [CompletedDate]     DATETIME2(0)    NULL,
    [ExtractedText]     NVARCHAR(MAX)   NULL,
    [ConfidenceScore]   DECIMAL(5,2)    NULL,
    [ErrorMessage]      NVARCHAR(1000)  NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_OcrJobs_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_OcrJobs] PRIMARY KEY CLUSTERED ([OcrJobId]),
    CONSTRAINT [FK_OcrJobs_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId])
);
GO

-- Deferred FK: BrokerAgreements -> Documents
ALTER TABLE [dbo].[BrokerAgreements]
    ADD CONSTRAINT [FK_BrokerAgreements_Documents] FOREIGN KEY ([DocumentId]) REFERENCES [dbo].[Documents]([DocumentId]);
GO
