/*
    Product rating factor defaults for Rating Worksheet (Wave 3).
    Idempotent — skips when RF-SEED factors already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.RatingFactors WHERE FactorCode LIKE N'RF-SEED-%')
BEGIN
    DECLARE @pid INT;

    DECLARE product_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT ProductId FROM dbo.Products ORDER BY ProductId;

    OPEN product_cursor;
    FETCH NEXT FROM product_cursor INTO @pid;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        INSERT INTO dbo.RatingFactors
            (ProductId, FactorCode, FactorName, FactorTypeCode, DefaultValue, MinValue, MaxValue, CreatedDate)
        VALUES
            (@pid, N'RF-SEED-BASE', N'Base premium', N'Currency', 5000.000000, 0, 500000, SYSUTCDATETIME()),
            (@pid, N'RF-SEED-EXPOSURE', N'Exposure factor', N'Multiplier', 1.000000, 0.25, 5.00, SYSUTCDATETIME()),
            (@pid, N'RF-SEED-HAZARD', N'Hazard factor', N'Multiplier', 1.000000, 0.50, 3.00, SYSUTCDATETIME()),
            (@pid, N'RF-SEED-EXPERIENCE', N'Experience factor', N'Multiplier', 1.000000, 0.50, 2.50, SYSUTCDATETIME());

        -- Slight product-specific defaults
        IF EXISTS (SELECT 1 FROM dbo.Products WHERE ProductId=@pid AND ProductCode LIKE N'WC%')
            UPDATE dbo.RatingFactors SET DefaultValue = 7500 WHERE ProductId=@pid AND FactorCode=N'RF-SEED-BASE';
        IF EXISTS (SELECT 1 FROM dbo.Products WHERE ProductId=@pid AND ProductCode LIKE N'UMB%')
            UPDATE dbo.RatingFactors SET DefaultValue = 12000 WHERE ProductId=@pid AND FactorCode=N'RF-SEED-BASE';
        IF EXISTS (SELECT 1 FROM dbo.Products WHERE ProductId=@pid AND ProductCode LIKE N'CA%')
            UPDATE dbo.RatingFactors SET DefaultValue = 1.15 WHERE ProductId=@pid AND FactorCode=N'RF-SEED-HAZARD';

        FETCH NEXT FROM product_cursor INTO @pid;
    END
    CLOSE product_cursor;
    DEALLOCATE product_cursor;

    PRINT 'Rating factors seeded (RF-SEED-*).';
END
ELSE
BEGIN
    PRINT 'Rating factors seed skipped — RF-SEED-* already present.';
END
GO
