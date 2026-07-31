/*
    Apex Commercial Insurance Platform - Phase 1 Volume Seed Harness
    =============================================================================
    Targets:
      - 1,000 customers
      - 500 brokers
      - ~2,500 policies
      - ~750 claims
      - invoices for seeded policies
    Idempotent: safe to re-run (skips existing keys).
    Run after 00_reference_data.sql and 01_users.sql
    =============================================================================
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

DECLARE @CustomerTarget INT = 1000;
DECLARE @BrokerTarget INT = 500;
DECLARE @PolicyTarget INT = 2500;
DECLARE @ClaimTarget INT = 750;

DECLARE @CglProductId INT = (SELECT TOP 1 [ProductId] FROM [dbo].[Products] WHERE [ProductCode] = N'CGL-STD');
DECLARE @CpProductId INT = (SELECT TOP 1 [ProductId] FROM [dbo].[Products] WHERE [ProductCode] = N'CP-STD');
DECLARE @CoverageId INT = (SELECT TOP 1 [CoverageId] FROM [dbo].[Coverages] WHERE [ProductId] = @CglProductId);

IF @CglProductId IS NULL OR @CpProductId IS NULL
BEGIN
    RAISERROR(N'Products missing. Run 00_reference_data.sql first.', 16, 1);
    RETURN;
END

DECLARE @CustomerTypes TABLE (Code NVARCHAR(20));
INSERT INTO @CustomerTypes VALUES (N'Commercial'), (N'Individual'), (N'Government'), (N'NonProfit');

DECLARE @States TABLE (Code NVARCHAR(2));
INSERT INTO @States VALUES (N'CA'), (N'NY'), (N'TX'), (N'FL'), (N'IL'), (N'PA'), (N'OH'), (N'GA');

;WITH E1(N) AS (
    SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1
    UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1
),
E2(N) AS (SELECT 1 FROM E1 a CROSS JOIN E1 b),
E4(N) AS (SELECT 1 FROM E2 a CROSS JOIN E2 b),
Tally(N) AS (SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM E4)
SELECT N INTO #Tally FROM Tally;

PRINT N'Seeding brokers...';
INSERT INTO [dbo].[Brokers] ([BrokerCode], [LegalName], [LicenseNumber], [LicenseState], [StatusCode], [AppointmentDate])
SELECT
    N'BRK-' + RIGHT(N'00000' + CAST(t.N AS NVARCHAR(5)), 5),
    N'Apex Broker Agency ' + CAST(t.N AS NVARCHAR(10)),
    N'LIC-' + CAST(10000 + t.N AS NVARCHAR(10)),
    CASE (t.N % 8)
        WHEN 0 THEN N'CA' WHEN 1 THEN N'NY' WHEN 2 THEN N'TX' WHEN 3 THEN N'FL'
        WHEN 4 THEN N'IL' WHEN 5 THEN N'PA' WHEN 6 THEN N'OH' ELSE N'GA'
    END,
    N'Active',
    DATEADD(DAY, -(t.N % 3650), CAST(GETDATE() AS DATE))
FROM #Tally t
WHERE t.N <= @BrokerTarget
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[Brokers] b
      WHERE b.[BrokerCode] = N'BRK-' + RIGHT(N'00000' + CAST(t.N AS NVARCHAR(5)), 5)
  );

PRINT N'Seeding customers...';
INSERT INTO [dbo].[Customers] ([CustomerNumber], [LegalName], [CustomerTypeCode], [IndustryCode], [AnnualRevenue], [EmployeeCount], [StatusCode], [PrimaryBrokerId])
SELECT
    N'CUST-' + RIGHT(N'000000' + CAST(t.N AS NVARCHAR(6)), 6),
    N'Commercial Entity ' + CAST(t.N AS NVARCHAR(10)) + N' LLC',
    CASE (t.N % 4)
        WHEN 0 THEN N'Commercial' WHEN 1 THEN N'Individual' WHEN 2 THEN N'Government' ELSE N'NonProfit'
    END,
    N'IND-' + CAST((t.N % 100) AS NVARCHAR(3)),
    (t.N % 50000000) + 100000,
    (t.N % 5000) + 10,
    N'Active',
    br.[BrokerId]
FROM #Tally t
INNER JOIN [dbo].[Brokers] br
    ON br.[BrokerCode] = N'BRK-' + RIGHT(N'00000' + CAST(((t.N - 1) % @BrokerTarget) + 1 AS NVARCHAR(5)), 5)
WHERE t.N <= @CustomerTarget
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[Customers] c
      WHERE c.[CustomerNumber] = N'CUST-' + RIGHT(N'000000' + CAST(t.N AS NVARCHAR(6)), 6)
  );

PRINT N'Seeding customer addresses...';
INSERT INTO [dbo].[CustomerAddresses] ([CustomerId], [AddressTypeCode], [AddressLine1], [City], [StateCode], [PostalCode], [IsPrimary])
SELECT
    c.[CustomerId],
    N'Mailing',
    CAST(100 + (c.[CustomerId] % 9000) AS NVARCHAR(10)) + N' Commerce Blvd',
    CASE c.[CustomerId] % 5
        WHEN 0 THEN N'Los Angeles'
        WHEN 1 THEN N'New York'
        WHEN 2 THEN N'Houston'
        WHEN 3 THEN N'Chicago'
        ELSE N'Phoenix'
    END,
    N'CA',
    RIGHT(N'00000' + CAST((c.[CustomerId] * 37) % 99999 AS NVARCHAR(5)), 5),
    1
FROM [dbo].[Customers] c
WHERE c.[CustomerNumber] LIKE N'CUST-%'
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[CustomerAddresses] a
      WHERE a.[CustomerId] = c.[CustomerId] AND a.[AddressTypeCode] = N'Mailing' AND a.[IsPrimary] = 1
  );

PRINT N'Seeding policies...';
-- Create up to ~2.5 policies per customer until PolicyTarget is reached
DECLARE @PolicyCounter INT = (SELECT COUNT(*) FROM [dbo].[Policies] WHERE [PolicyNumber] LIKE N'POL-%');
DECLARE @CustId INT;
DECLARE @BrokerId INT;
DECLARE @ProdId INT;
DECLARE @Premium DECIMAL(18,2);
DECLARE @EffDate DATE;
DECLARE @PolicyId INT;
DECLARE @PolicyNum NVARCHAR(30);
DECLARE @Pass INT = 1;

WHILE @PolicyCounter < @PolicyTarget AND @Pass <= 5
BEGIN
    DECLARE cust_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT c.[CustomerId], c.[PrimaryBrokerId]
    FROM [dbo].[Customers] c
    WHERE c.[CustomerNumber] LIKE N'CUST-%'
    ORDER BY c.[CustomerId];

    OPEN cust_cursor;
    FETCH NEXT FROM cust_cursor INTO @CustId, @BrokerId;

    WHILE @@FETCH_STATUS = 0 AND @PolicyCounter < @PolicyTarget
    BEGIN
        SET @PolicyNum = N'POL-' + RIGHT(N'000000' + CAST(@PolicyCounter + 1 AS NVARCHAR(10)), 6);
        IF NOT EXISTS (SELECT 1 FROM [dbo].[Policies] WHERE [PolicyNumber] = @PolicyNum)
        BEGIN
            SET @ProdId = CASE WHEN @PolicyCounter % 2 = 0 THEN @CglProductId ELSE @CpProductId END;
            SET @Premium = ((@PolicyCounter * 137) % 50000) + 2500;
            SET @EffDate = DATEADD(DAY, -((@PolicyCounter * 17) % 730), CAST(GETDATE() AS DATE));

            INSERT INTO [dbo].[Policies]
                ([PolicyNumber], [CustomerId], [BrokerId], [ProductId], [StatusCode], [EffectiveDate], [ExpirationDate], [WrittenPremium], [AnnualPremium], [CreatedBy])
            VALUES (@PolicyNum, @CustId, @BrokerId, @ProdId, N'Active', @EffDate, DATEADD(YEAR, 1, @EffDate), @Premium, @Premium, 1);
            SET @PolicyId = SCOPE_IDENTITY();

            IF @CoverageId IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM [dbo].[PolicyCoverages] WHERE [PolicyId] = @PolicyId AND [CoverageId] = @CoverageId)
                INSERT INTO [dbo].[PolicyCoverages] ([PolicyId], [CoverageId], [LimitAmount], [DeductibleAmount], [PremiumAmount])
                VALUES (@PolicyId, @CoverageId, 1000000, 1000, @Premium * 0.6);

            IF NOT EXISTS (SELECT 1 FROM [dbo].[PolicyInsureds] WHERE [PolicyId] = @PolicyId AND [IsPrimary] = 1)
                INSERT INTO [dbo].[PolicyInsureds] ([PolicyId], [InsuredName], [InsuredTypeCode], [IsPrimary])
                SELECT @PolicyId, [LegalName], N'Named', 1 FROM [dbo].[Customers] WHERE [CustomerId] = @CustId;
        END

        SET @PolicyCounter = @PolicyCounter + 1;
        FETCH NEXT FROM cust_cursor INTO @CustId, @BrokerId;
    END

    CLOSE cust_cursor;
    DEALLOCATE cust_cursor;
    SET @Pass += 1;
    SET @PolicyCounter = (SELECT COUNT(*) FROM [dbo].[Policies] WHERE [PolicyNumber] LIKE N'POL-%');
END

PRINT N'Seeding claims...';
DECLARE @ClaimCounter INT = (SELECT COUNT(*) FROM [dbo].[Claims] WHERE [ClaimNumber] LIKE N'CLM-%');
DECLARE @PolId INT;
DECLARE @ClaimId INT;
DECLARE @ClaimNum NVARCHAR(30);

DECLARE pol_cursor CURSOR LOCAL FAST_FORWARD FOR
SELECT TOP (@ClaimTarget) p.[PolicyId], p.[CustomerId]
FROM [dbo].[Policies] p
WHERE p.[StatusCode] = N'Active'
  AND NOT EXISTS (SELECT 1 FROM [dbo].[Claims] c WHERE c.[PolicyId] = p.[PolicyId] AND c.[ClaimNumber] LIKE N'CLM-%')
ORDER BY p.[PolicyId];

OPEN pol_cursor;
FETCH NEXT FROM pol_cursor INTO @PolId, @CustId;

WHILE @@FETCH_STATUS = 0 AND @ClaimCounter < @ClaimTarget
BEGIN
    SET @ClaimNum = N'CLM-' + RIGHT(N'0000000' + CAST(@ClaimCounter + 1 AS NVARCHAR(10)), 7);
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Claims] WHERE [ClaimNumber] = @ClaimNum)
    BEGIN
        INSERT INTO [dbo].[Claims]
            ([ClaimNumber], [PolicyId], [CustomerId], [ClaimStatusCode], [ClaimTypeCode], [LossDate], [LossDescription], [TotalReserved], [CreatedBy])
        VALUES (
            @ClaimNum, @PolId, @CustId, N'Open', N'Property',
            DATEADD(DAY, -((@ClaimCounter * 13) % 365), CAST(GETDATE() AS DATE)),
            N'Auto-generated seed claim for testing',
            ((@ClaimCounter * 97) % 50000) + 5000,
            1
        );
    END
    SET @ClaimCounter = @ClaimCounter + 1;
    FETCH NEXT FROM pol_cursor INTO @PolId, @CustId;
END

CLOSE pol_cursor;
DEALLOCATE pol_cursor;

PRINT N'Seeding invoices...';
INSERT INTO [dbo].[Invoices] ([InvoiceNumber], [CustomerId], [PolicyId], [InvoiceDate], [DueDate], [StatusCode], [SubtotalAmount], [TotalAmount], [CreatedBy])
SELECT
    N'INV-' + p.[PolicyNumber],
    p.[CustomerId],
    p.[PolicyId],
    p.[EffectiveDate],
    DATEADD(DAY, 30, p.[EffectiveDate]),
    CASE WHEN p.[PolicyId] % 3 = 0 THEN N'Paid' ELSE N'Posted' END,
    p.[AnnualPremium],
    p.[AnnualPremium],
    1
FROM [dbo].[Policies] p
WHERE p.[PolicyNumber] LIKE N'POL-%'
  AND NOT EXISTS (SELECT 1 FROM [dbo].[Invoices] i WHERE i.[InvoiceNumber] = N'INV-' + p.[PolicyNumber]);

UPDATE i
SET i.[AmountPaid] = i.[TotalAmount]
FROM [dbo].[Invoices] i
WHERE i.[StatusCode] = N'Paid' AND i.[AmountPaid] = 0 AND i.[InvoiceNumber] LIKE N'INV-POL-%';

DROP TABLE #Tally;

DECLARE @CustCount INT, @BrkCount INT, @PolCount INT, @ClmCount INT, @InvCount INT;
SELECT @CustCount = COUNT(*) FROM [dbo].[Customers];
SELECT @BrkCount = COUNT(*) FROM [dbo].[Brokers];
SELECT @PolCount = COUNT(*) FROM [dbo].[Policies];
SELECT @ClmCount = COUNT(*) FROM [dbo].[Claims];
SELECT @InvCount = COUNT(*) FROM [dbo].[Invoices];

PRINT N'Phase 1 volume seed completed.';
PRINT N'  Customers: ' + CAST(@CustCount AS NVARCHAR(20));
PRINT N'  Brokers:   ' + CAST(@BrkCount AS NVARCHAR(20));
PRINT N'  Policies:  ' + CAST(@PolCount AS NVARCHAR(20));
PRINT N'  Claims:    ' + CAST(@ClmCount AS NVARCHAR(20));
PRINT N'  Invoices:  ' + CAST(@InvCount AS NVARCHAR(20));
GO
