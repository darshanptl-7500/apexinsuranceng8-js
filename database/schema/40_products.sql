/*
    Product & rating tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Products]
(
    [ProductId]         INT             IDENTITY(1,1) NOT NULL,
    [ProductCode]       NVARCHAR(20)    NOT NULL,
    [ProductName]       NVARCHAR(200)   NOT NULL,
    [LineOfBusinessCode] NVARCHAR(20)   NOT NULL,
    [ProductTypeCode]   NVARCHAR(20)    NOT NULL,
    [Description]       NVARCHAR(1000)  NULL,
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_Products_IsActive] DEFAULT (1),
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Products_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY CLUSTERED ([ProductId]),
    CONSTRAINT [UQ_Products_ProductCode] UNIQUE ([ProductCode])
);
GO

CREATE TABLE [dbo].[ProductVersions]
(
    [ProductVersionId]  INT             IDENTITY(1,1) NOT NULL,
    [ProductId]         INT             NOT NULL,
    [VersionNumber]     NVARCHAR(20)    NOT NULL,
    [VersionName]       NVARCHAR(200)   NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [RatingManualRef]   NVARCHAR(100)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ProductVersions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ProductVersions] PRIMARY KEY CLUSTERED ([ProductVersionId]),
    CONSTRAINT [FK_ProductVersions_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId]),
    CONSTRAINT [UQ_ProductVersions_Product_Version] UNIQUE ([ProductId], [VersionNumber])
);
GO

CREATE TABLE [dbo].[Coverages]
(
    [CoverageId]        INT             IDENTITY(1,1) NOT NULL,
    [ProductId]         INT             NOT NULL,
    [CoverageCode]      NVARCHAR(20)    NOT NULL,
    [CoverageName]      NVARCHAR(200)   NOT NULL,
    [CoverageTypeCode]  NVARCHAR(20)    NOT NULL,
    [IsMandatory]       BIT             NOT NULL CONSTRAINT [DF_Coverages_IsMandatory] DEFAULT (0),
    [SortOrder]         INT             NOT NULL CONSTRAINT [DF_Coverages_SortOrder] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Coverages_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Coverages] PRIMARY KEY CLUSTERED ([CoverageId]),
    CONSTRAINT [FK_Coverages_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId]),
    CONSTRAINT [UQ_Coverages_Product_Code] UNIQUE ([ProductId], [CoverageCode])
);
GO

CREATE TABLE [dbo].[CoverageLimits]
(
    [CoverageLimitId]   INT             IDENTITY(1,1) NOT NULL,
    [CoverageId]        INT             NOT NULL,
    [LimitTypeCode]     NVARCHAR(20)    NOT NULL,
    [LimitAmount]       DECIMAL(18,2)   NOT NULL,
    [IsDefault]         BIT             NOT NULL CONSTRAINT [DF_CoverageLimits_IsDefault] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_CoverageLimits_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CoverageLimits] PRIMARY KEY CLUSTERED ([CoverageLimitId]),
    CONSTRAINT [FK_CoverageLimits_Coverages] FOREIGN KEY ([CoverageId]) REFERENCES [dbo].[Coverages]([CoverageId]),
    CONSTRAINT [CK_CoverageLimits_LimitAmount] CHECK ([LimitAmount] > 0)
);
GO

CREATE TABLE [dbo].[Deductibles]
(
    [DeductibleId]      INT             IDENTITY(1,1) NOT NULL,
    [CoverageId]        INT             NOT NULL,
    [DeductibleTypeCode] NVARCHAR(20)   NOT NULL,
    [DeductibleAmount]  DECIMAL(18,2)   NOT NULL,
    [IsDefault]         BIT             NOT NULL CONSTRAINT [DF_Deductibles_IsDefault] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Deductibles_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Deductibles] PRIMARY KEY CLUSTERED ([DeductibleId]),
    CONSTRAINT [FK_Deductibles_Coverages] FOREIGN KEY ([CoverageId]) REFERENCES [dbo].[Coverages]([CoverageId])
);
GO

CREATE TABLE [dbo].[RatingFactors]
(
    [RatingFactorId]    INT             IDENTITY(1,1) NOT NULL,
    [ProductId]         INT             NOT NULL,
    [FactorCode]        NVARCHAR(50)    NOT NULL,
    [FactorName]        NVARCHAR(200)   NOT NULL,
    [FactorTypeCode]    NVARCHAR(20)    NOT NULL,
    [DefaultValue]      DECIMAL(18,6)   NULL,
    [MinValue]          DECIMAL(18,6)   NULL,
    [MaxValue]          DECIMAL(18,6)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_RatingFactors_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_RatingFactors] PRIMARY KEY CLUSTERED ([RatingFactorId]),
    CONSTRAINT [FK_RatingFactors_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId])
);
GO

CREATE TABLE [dbo].[EndorsementTypes]
(
    [EndorsementTypeId] INT             IDENTITY(1,1) NOT NULL,
    [ProductId]         INT             NOT NULL,
    [EndorsementCode]   NVARCHAR(20)    NOT NULL,
    [EndorsementName]   NVARCHAR(200)   NOT NULL,
    [Description]       NVARCHAR(1000)  NULL,
    [PremiumImpactCode] NVARCHAR(10)    NOT NULL,
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_EndorsementTypes_IsActive] DEFAULT (1),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_EndorsementTypes_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_EndorsementTypes] PRIMARY KEY CLUSTERED ([EndorsementTypeId]),
    CONSTRAINT [FK_EndorsementTypes_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([ProductId])
);
GO
