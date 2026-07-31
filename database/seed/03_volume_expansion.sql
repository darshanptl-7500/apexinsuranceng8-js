/*
    Volume expansion toward fuller enterprise targets (optional).
    Set-based inserts for LocalDB performance. Idempotent.
    Defaults are moderate; raise @*Target variables if needed.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

-- Adjust targets here (full enterprise: Users 500, Policies 10000, Claims 25000, Documents 5000)
DECLARE @UserTarget INT = 500;
DECLARE @PolicyTarget INT = 10000;
DECLARE @ClaimTarget INT = 25000;
DECLARE @DocumentTarget INT = 5000;
DECLARE @BatchSize INT = 500; -- retained for documentation; inserts are set-based

DECLARE @DefaultHash NVARCHAR(512) = N'$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION';
DECLARE @DefaultSalt NVARCHAR(128) = N'apex_salt_placeholder';
DECLARE @ProductId INT = (SELECT TOP 1 [ProductId] FROM [dbo].[Products] ORDER BY [ProductId]);

IF @ProductId IS NULL
BEGIN
    RAISERROR(N'No products found. Run 00_reference_data.sql first.', 16, 1);
    RETURN;
END

IF NOT EXISTS (SELECT 1 FROM [dbo].[Customers])
BEGIN
    RAISERROR(N'No customers found. Run 02_seed_harness.sql first.', 16, 1);
    RETURN;
END

;WITH E1(N) AS (
    SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1
    UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1 UNION ALL SELECT 1
),
E2(N) AS (SELECT 1 FROM E1 a CROSS JOIN E1 b),          -- 100
E4(N) AS (SELECT 1 FROM E2 a CROSS JOIN E2 b),          -- 10,000
E5(N) AS (SELECT 1 FROM E4 a CROSS JOIN E1 b),          -- 100,000
Tally(N) AS (SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) FROM E5)
SELECT N INTO #Tally FROM Tally WHERE N <= (
    SELECT MAX(v) FROM (VALUES (@UserTarget), (@PolicyTarget), (@ClaimTarget), (@DocumentTarget)) AS x(v)
);

-- Users
PRINT N'Expanding users...';
INSERT INTO [dbo].[Users] ([Email], [UserName], [PasswordHash], [Salt], [FirstName], [LastName], [IsActive], [CreatedBy])
SELECT
    N'user' + CAST(t.N AS NVARCHAR(10)) + N'@apex.local',
    N'user' + CAST(t.N AS NVARCHAR(10)) + N'@apex.local',
    @DefaultHash,
    @DefaultSalt,
    N'User',
    CAST(t.N AS NVARCHAR(10)),
    1,
    1
FROM #Tally t
WHERE t.N <= @UserTarget
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[Users] u
      WHERE u.[Email] = N'user' + CAST(t.N AS NVARCHAR(10)) + N'@apex.local'
  );

DECLARE @UserCount INT = (SELECT COUNT(*) FROM [dbo].[Users]);
PRINT N'Users: ' + CAST(@UserCount AS NVARCHAR(20));

-- Policies (use real CustomerId / BrokerId via ROW_NUMBER mapping)
PRINT N'Expanding policies...';
;WITH Cust AS (
    SELECT [CustomerId], [PrimaryBrokerId], ROW_NUMBER() OVER (ORDER BY [CustomerId]) AS rn,
           COUNT(*) OVER () AS cnt
    FROM [dbo].[Customers]
),
Needed AS (
    SELECT t.N
    FROM #Tally t
    WHERE t.N <= @PolicyTarget
      AND NOT EXISTS (
          SELECT 1 FROM [dbo].[Policies] p
          WHERE p.[PolicyNumber] = N'POL-V' + RIGHT(N'000000' + CAST(t.N AS NVARCHAR(10)), 6)
      )
)
INSERT INTO [dbo].[Policies]
    ([PolicyNumber], [CustomerId], [BrokerId], [ProductId], [StatusCode], [EffectiveDate], [ExpirationDate], [WrittenPremium], [AnnualPremium], [CreatedBy])
SELECT
    N'POL-V' + RIGHT(N'000000' + CAST(n.N AS NVARCHAR(10)), 6),
    c.[CustomerId],
    c.[PrimaryBrokerId],
    @ProductId,
    CASE WHEN n.N % 5 = 0 THEN N'Cancelled' WHEN n.N % 3 = 0 THEN N'Pending' ELSE N'Active' END,
    DATEADD(DAY, -(n.N % 700), CAST(GETDATE() AS DATE)),
    DATEADD(DAY, 365 - (n.N % 700), CAST(GETDATE() AS DATE)),
    2500 + (n.N % 50000),
    2500 + (n.N % 50000),
    1
FROM Needed n
INNER JOIN Cust c ON c.rn = ((n.N - 1) % NULLIF(c.cnt, 0)) + 1;

DECLARE @PolicyCount INT = (SELECT COUNT(*) FROM [dbo].[Policies]);
PRINT N'Policies: ' + CAST(@PolicyCount AS NVARCHAR(20));

-- Claims
PRINT N'Expanding claims...';
;WITH Pol AS (
    SELECT [PolicyId], [CustomerId], ROW_NUMBER() OVER (ORDER BY [PolicyId]) AS rn,
           COUNT(*) OVER () AS cnt
    FROM [dbo].[Policies]
),
Needed AS (
    SELECT t.N
    FROM #Tally t
    WHERE t.N <= @ClaimTarget
      AND NOT EXISTS (
          SELECT 1 FROM [dbo].[Claims] c
          WHERE c.[ClaimNumber] = N'CLM-V' + RIGHT(N'0000000' + CAST(t.N AS NVARCHAR(10)), 7)
      )
)
INSERT INTO [dbo].[Claims]
    ([ClaimNumber], [PolicyId], [CustomerId], [ClaimStatusCode], [ClaimTypeCode], [LossDate], [ReportedDate], [LossDescription], [CreatedBy])
SELECT
    N'CLM-V' + RIGHT(N'0000000' + CAST(n.N AS NVARCHAR(10)), 7),
    p.[PolicyId],
    p.[CustomerId],
    CASE WHEN n.N % 7 = 0 THEN N'Closed' WHEN n.N % 4 = 0 THEN N'Litigation' ELSE N'Open' END,
    N'Property',
    DATEADD(DAY, -(n.N % 900), CAST(GETDATE() AS DATE)),
    DATEADD(DAY, -(n.N % 890), CAST(GETDATE() AS DATE)),
    N'Volume seed claim',
    1
FROM Needed n
INNER JOIN Pol p ON p.rn = ((n.N - 1) % NULLIF(p.cnt, 0)) + 1;

DECLARE @ClaimCount INT = (SELECT COUNT(*) FROM [dbo].[Claims]);
PRINT N'Claims: ' + CAST(@ClaimCount AS NVARCHAR(20));

-- Documents
PRINT N'Expanding documents...';
INSERT INTO [dbo].[Documents]
    ([DocumentTypeCode], [Title], [FileName], [MimeType], [FileSizeBytes], [StoragePath], [StatusCode], [CreatedBy])
SELECT
    N'Policy',
    N'Seed Document ' + CAST(t.N AS NVARCHAR(10)),
    N'doc-v' + CAST(t.N AS NVARCHAR(10)) + N'.pdf',
    N'application/pdf',
    1024 + (t.N % 50000),
    N'/seed/documents/doc-v' + CAST(t.N AS NVARCHAR(10)) + N'.pdf',
    CASE WHEN t.N % 9 = 0 THEN N'OCR_PENDING' ELSE N'INDEXED' END,
    1
FROM #Tally t
WHERE t.N <= @DocumentTarget
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[Documents] d
      WHERE d.[FileName] = N'doc-v' + CAST(t.N AS NVARCHAR(10)) + N'.pdf'
  );

DECLARE @DocumentCount INT = (SELECT COUNT(*) FROM [dbo].[Documents]);
PRINT N'Documents: ' + CAST(@DocumentCount AS NVARCHAR(20));

DROP TABLE #Tally;
PRINT N'Volume expansion complete.';
GO
