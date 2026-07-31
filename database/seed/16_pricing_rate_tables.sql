/*
    Commercial pricing rate tables + worksheet audit (demo pricing engine).
    Idempotent.
*/
USE [ApexInsurance];
GO

IF OBJECT_ID(N'dbo.PricingRateTables', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PricingRateTables
    (
        PricingRateTableId  INT IDENTITY(1,1) NOT NULL,
        ProductId           INT             NOT NULL,
        ManualCode          NVARCHAR(40)    NOT NULL,
        ManualVersion       NVARCHAR(20)    NOT NULL,
        LineOfBusinessCode  NVARCHAR(20)    NOT NULL,
        ClassCode           NVARCHAR(20)    NOT NULL,
        TerritoryCode       NVARCHAR(10)    NOT NULL CONSTRAINT DF_PricingRateTables_Territory DEFAULT (N'ALL'),
        RateBasisCode       NVARCHAR(20)    NOT NULL CONSTRAINT DF_PricingRateTables_Basis DEFAULT (N'PerThousand'),
        BaseRate            DECIMAL(18,6)   NOT NULL,
        MinimumPremium      DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PricingRateTables_Min DEFAULT (500),
        MaximumPremium      DECIMAL(18,2)   NOT NULL CONSTRAINT DF_PricingRateTables_Max DEFAULT (5000000),
        ExpenseLoad         DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Exp DEFAULT (0.15),
        TaxLoad             DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Tax DEFAULT (0.00),
        TerrorismLoad       DECIMAL(9,6)    NOT NULL CONSTRAINT DF_PricingRateTables_Tria DEFAULT (0.02),
        EffectiveDate       DATE            NOT NULL,
        ExpirationDate      DATE            NULL,
        IsActive            BIT             NOT NULL CONSTRAINT DF_PricingRateTables_Active DEFAULT (1),
        CreatedDate         DATETIME2(0)    NOT NULL CONSTRAINT DF_PricingRateTables_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PricingRateTables PRIMARY KEY CLUSTERED (PricingRateTableId),
        CONSTRAINT FK_PricingRateTables_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId)
    );
END
GO

IF OBJECT_ID(N'dbo.PricingWorksheets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PricingWorksheets
    (
        PricingWorksheetId  INT IDENTITY(1,1) NOT NULL,
        SubmissionId        INT             NULL,
        QuoteId             INT             NULL,
        ProductId           INT             NOT NULL,
        EngineVersion       NVARCHAR(40)    NOT NULL,
        ManualCode          NVARCHAR(40)    NULL,
        ManualVersion       NVARCHAR(20)    NULL,
        ClassCode           NVARCHAR(20)    NULL,
        TerritoryCode       NVARCHAR(10)    NULL,
        ExposureAmount      DECIMAL(18,2)   NOT NULL,
        FinalPremium        DECIMAL(18,2)   NOT NULL,
        StepsJson           NVARCHAR(MAX)   NULL,
        CreatedBy           INT             NULL,
        CreatedDate         DATETIME2(0)    NOT NULL CONSTRAINT DF_PricingWorksheets_Created DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_PricingWorksheets PRIMARY KEY CLUSTERED (PricingWorksheetId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PricingRateTables WHERE ManualCode = N'ACIP-COMM-2026')
BEGIN
    DECLARE @asOf DATE = CAST(SYSUTCDATETIME() AS DATE);

    -- CGL
    INSERT INTO dbo.PricingRateTables
    (ProductId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
     BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad, EffectiveDate, IsActive)
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'GL', N'10010', N'ALL', N'PerThousand',
           3.500000, 750, 2500000, 0.15, 0.00, 0.02, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'CGL%'
    UNION ALL
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'GL', N'10010', N'TX', N'PerThousand',
           3.850000, 750, 2500000, 0.15, 0.00, 0.02, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'CGL%'
    UNION ALL
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'GL', N'91200', N'ALL', N'PerThousand',
           5.250000, 1000, 2500000, 0.15, 0.00, 0.02, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'CGL%';

    -- Property
    INSERT INTO dbo.PricingRateTables
    (ProductId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
     BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad, EffectiveDate, IsActive)
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'PROP', N'BUILDING', N'ALL', N'PerHundred',
           0.450000, 1000, 5000000, 0.12, 0.00, 0.02, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'CP%';

    -- WC
    INSERT INTO dbo.PricingRateTables
    (ProductId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
     BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad, EffectiveDate, IsActive)
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'WC', N'8810', N'ALL', N'PerHundred',
           0.320000, 500, 3000000, 0.18, 0.00, 0.00, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'WC%'
    UNION ALL
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'WC', N'7380', N'ALL', N'PerHundred',
           1.850000, 750, 3000000, 0.18, 0.00, 0.00, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'WC%';

    -- Auto
    INSERT INTO dbo.PricingRateTables
    (ProductId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
     BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad, EffectiveDate, IsActive)
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'AUTO', N'FLEET', N'ALL', N'Flat',
           1850.000000, 500, 2000000, 0.15, 0.00, 0.00, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'CA%';

    -- Umbrella
    INSERT INTO dbo.PricingRateTables
    (ProductId, ManualCode, ManualVersion, LineOfBusinessCode, ClassCode, TerritoryCode, RateBasisCode,
     BaseRate, MinimumPremium, MaximumPremium, ExpenseLoad, TaxLoad, TerrorismLoad, EffectiveDate, IsActive)
    SELECT p.ProductId, N'ACIP-COMM-2026', N'2026.1', N'UMB', N'1M', N'ALL', N'Flat',
           12000.000000, 5000, 5000000, 0.10, 0.00, 0.02, @asOf, 1
    FROM dbo.Products p WHERE p.ProductCode LIKE N'UMB%';

    PRINT 'Pricing rate tables seeded (ACIP-COMM-2026).';
END
ELSE
BEGIN
    PRINT 'Pricing rate tables seed skipped.';
END
GO
