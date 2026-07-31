/*
    Apex Commercial Insurance Platform - Underwriting submissions seed
    Idempotent sample queue used by the Underwriter dashboard.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Submissions', N'U') IS NULL
BEGIN
    RAISERROR(N'dbo.Submissions is missing. Run Apply-Database.ps1 first.', 16, 1);
    RETURN;
END;

DECLARE @CustomerIds TABLE (RowNum INT IDENTITY(1,1), CustomerId INT);
DECLARE @BrokerIds TABLE (RowNum INT IDENTITY(1,1), BrokerId INT);
DECLARE @ProductIds TABLE (RowNum INT IDENTITY(1,1), ProductId INT);

INSERT INTO @CustomerIds (CustomerId)
SELECT TOP 20 CustomerId FROM dbo.Customers WHERE IsDeleted = 0 ORDER BY CustomerId;

INSERT INTO @BrokerIds (BrokerId)
SELECT TOP 10 BrokerId FROM dbo.Brokers WHERE IsDeleted = 0 ORDER BY BrokerId;

INSERT INTO @ProductIds (ProductId)
SELECT TOP 7 ProductId FROM dbo.Products ORDER BY ProductId;

IF NOT EXISTS (SELECT 1 FROM @CustomerIds) OR NOT EXISTS (SELECT 1 FROM @ProductIds)
BEGIN
    RAISERROR(N'Customers/Products required before seeding submissions.', 16, 1);
    RETURN;
END;

DECLARE @i INT = 1;
DECLARE @CustomerId INT;
DECLARE @BrokerId INT;
DECLARE @ProductId INT;
DECLARE @Status NVARCHAR(20);
DECLARE @SubmissionNumber NVARCHAR(30);
DECLARE @ReceivedDate DATETIME2(0);
DECLARE @EffectiveDate DATE;
DECLARE @CustomerCount INT = (SELECT COUNT(*) FROM @CustomerIds);
DECLARE @BrokerCount INT = (SELECT COUNT(*) FROM @BrokerIds);
DECLARE @ProductCount INT = (SELECT COUNT(*) FROM @ProductIds);

WHILE @i <= 25
BEGIN
    SET @SubmissionNumber = N'SUB-SEED-' + RIGHT(N'0000' + CAST(@i AS NVARCHAR(4)), 4);

    IF EXISTS (SELECT 1 FROM dbo.Submissions WHERE SubmissionNumber = @SubmissionNumber)
    BEGIN
        SET @i = @i + 1;
        CONTINUE;
    END;

    SELECT @CustomerId = CustomerId FROM @CustomerIds WHERE RowNum = ((@i - 1) % @CustomerCount) + 1;
    SELECT @ProductId = ProductId FROM @ProductIds WHERE RowNum = ((@i - 1) % @ProductCount) + 1;

    IF @BrokerCount > 0
        SELECT @BrokerId = BrokerId FROM @BrokerIds WHERE RowNum = ((@i - 1) % @BrokerCount) + 1;
    ELSE
        SET @BrokerId = NULL;

    SET @Status = CASE (@i % 5)
        WHEN 0 THEN N'DECLINED'
        WHEN 1 THEN N'PENDING'
        WHEN 2 THEN N'IN_REVIEW'
        WHEN 3 THEN N'REFERRED'
        ELSE N'APPROVED' END;

    SET @ReceivedDate = DATEADD(HOUR, -(@i * 5), SYSUTCDATETIME());
    SET @EffectiveDate = DATEADD(DAY, 7 + @i, CAST(SYSUTCDATETIME() AS DATE));

    INSERT INTO dbo.Submissions
    (
        SubmissionNumber,
        CustomerId,
        BrokerId,
        ProductId,
        StatusCode,
        ReceivedDate,
        TargetEffectiveDate,
        UnderwriterId,
        CreatedBy,
        CreatedDate
    )
    VALUES
    (
        @SubmissionNumber,
        @CustomerId,
        @BrokerId,
        @ProductId,
        @Status,
        @ReceivedDate,
        @EffectiveDate,
        CASE WHEN @Status IN (N'IN_REVIEW', N'APPROVED') THEN 1 ELSE NULL END,
        1,
        @ReceivedDate
    );

    SET @i = @i + 1;
END;

DECLARE @SeededCount INT;
SELECT @SeededCount = COUNT(*) FROM dbo.Submissions;
PRINT N'Seeded underwriting submissions. Current count: ' + CAST(@SeededCount AS NVARCHAR(20));
GO
