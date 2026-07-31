/*
    Sample login / auth attempt history for Audit → Login History browse.
    Idempotent — skips when LH-SEED marker rows already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (
    SELECT 1 FROM dbo.LoginHistory
    WHERE FailureReason = N'LH-SEED' OR UserAgent LIKE N'ACIP-Seed/%'
)
BEGIN
    DECLARE @u1 INT, @u2 INT, @u3 INT;
    DECLARE @n1 NVARCHAR(128), @n2 NVARCHAR(128), @n3 NVARCHAR(128);

    SELECT TOP 1 @u1 = UserId, @n1 = UserName FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY UserId;
    SELECT TOP 1 @u2 = UserId, @n2 = UserName FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 AND UserId > ISNULL(@u1, 0) ORDER BY UserId;
    SELECT TOP 1 @u3 = UserId, @n3 = UserName FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 AND UserId > ISNULL(@u2, 0) ORDER BY UserId;
    SET @u2 = ISNULL(@u2, @u1);
    SET @u3 = ISNULL(@u3, @u1);
    SET @n2 = ISNULL(@n2, @n1);
    SET @n3 = ISNULL(@n3, @n1);

    IF @u1 IS NULL
    BEGIN
        PRINT 'Login history seed skipped — need at least one user.';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.LoginHistory (UserId, UserName, LoginDate, IpAddress, UserAgent, LoginResult, FailureReason)
        VALUES
            (@u1, @n1, DATEADD(HOUR, -72, SYSUTCDATETIME()), N'10.0.1.41', N'ACIP-Seed/Chrome', N'Success', NULL),
            (@u1, @n1, DATEADD(HOUR, -70, SYSUTCDATETIME()), N'10.0.1.41', N'ACIP-Seed/Chrome', N'MfaRequired', NULL),
            (@u2, @n2, DATEADD(HOUR, -48, SYSUTCDATETIME()), N'10.0.2.18', N'ACIP-Seed/Edge', N'Success', NULL),
            (NULL, N'unknown.user@apexinsurance.local', DATEADD(HOUR, -36, SYSUTCDATETIME()), N'203.0.113.9', N'ACIP-Seed/Unknown', N'Failed', N'Invalid credentials'),
            (@u3, @n3, DATEADD(HOUR, -24, SYSUTCDATETIME()), N'10.0.3.7', N'ACIP-Seed/Firefox', N'Failed', N'Invalid credentials'),
            (@u3, @n3, DATEADD(HOUR, -23, SYSUTCDATETIME()), N'10.0.3.7', N'ACIP-Seed/Firefox', N'Locked', N'Account lockout threshold'),
            (@u1, @n1, DATEADD(HOUR, -12, SYSUTCDATETIME()), N'10.0.1.55', N'ACIP-Seed/Chrome', N'Success', NULL),
            (@u2, @n2, DATEADD(HOUR, -6, SYSUTCDATETIME()), N'10.0.2.18', N'ACIP-Seed/Edge', N'MfaRequired', NULL),
            (@u2, @n2, DATEADD(HOUR, -5, SYSUTCDATETIME()), N'10.0.2.18', N'ACIP-Seed/Edge', N'Success', NULL),
            (@u1, @n1, DATEADD(MINUTE, -45, SYSUTCDATETIME()), N'10.0.1.41', N'ACIP-Seed/Chrome', N'Success', N'LH-SEED');

        PRINT 'Login history sample rows inserted.';
    END
END
ELSE
BEGIN
    PRINT 'Login history sample already present — skipped.';
END
GO
