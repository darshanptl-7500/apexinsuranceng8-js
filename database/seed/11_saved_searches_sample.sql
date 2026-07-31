/*
    Sample saved searches for Search → Saved Searches.
    Idempotent — skips when SS-SEED names already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM app.SavedSearches WHERE SearchName LIKE N'SS-SEED:%')
BEGIN
    DECLARE @u1 INT;
    SELECT TOP 1 @u1 = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY UserId;

    IF @u1 IS NULL
    BEGIN
        PRINT 'Saved searches seed skipped — need at least one user.';
    END
    ELSE
    BEGIN
        INSERT INTO app.SavedSearches (UserId, SearchName, EntityType, SearchCriteria, IsDefault, CreatedDate)
        VALUES
            (@u1, N'SS-SEED: Active policies', N'Policy',
             N'{"q":"POL","type":"Policy"}', 1, DATEADD(DAY, -10, SYSUTCDATETIME())),
            (@u1, N'SS-SEED: Claim lookup', N'Claim',
             N'{"q":"CLM","type":"Claim"}', 0, DATEADD(DAY, -7, SYSUTCDATETIME())),
            (@u1, N'SS-SEED: Customer name', N'Customer',
             N'{"q":"Apex","type":"Customer"}', 0, DATEADD(DAY, -3, SYSUTCDATETIME())),
            (@u1, N'SS-SEED: Documents', N'Document',
             N'{"q":"endorse","type":"Document"}', 0, DATEADD(DAY, -1, SYSUTCDATETIME())),
            (@u1, N'SS-SEED: Broad search', N'ALL',
             N'{"q":"insur","type":"ALL"}', 0, SYSUTCDATETIME());

        PRINT 'Saved search sample rows inserted.';
    END
END
ELSE
BEGIN
    PRINT 'Saved search sample already present — skipped.';
END
GO
