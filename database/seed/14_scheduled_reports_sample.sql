/*
    Scheduled report metadata table + sample rows (P2 #14).
    Run still executes via GET api/browse/reports/{reportId} (catalog viewer).
*/
USE [ApexInsurance];
GO

IF OBJECT_ID(N'app.ScheduledReports', N'U') IS NULL
BEGIN
    CREATE TABLE [app].[ScheduledReports]
    (
        [ScheduleId]        INT             IDENTITY(1,1) NOT NULL,
        [ScheduleName]      NVARCHAR(200)   NOT NULL,
        [ReportId]          NVARCHAR(80)    NOT NULL,
        [ReportName]        NVARCHAR(200)   NOT NULL,
        [FrequencyCode]     NVARCHAR(20)    NOT NULL,
        [Recipients]        NVARCHAR(1000)  NULL,
        [IsActive]          BIT             NOT NULL CONSTRAINT [DF_ScheduledReports_IsActive] DEFAULT (1),
        [NextRunDate]       DATETIME2(0)    NULL,
        [LastRunDate]       DATETIME2(0)    NULL,
        [CreatedBy]         INT             NULL,
        [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_ScheduledReports_CreatedDate] DEFAULT (SYSUTCDATETIME()),
        [ModifiedDate]      DATETIME2(0)    NULL,
        CONSTRAINT [PK_ScheduledReports] PRIMARY KEY CLUSTERED ([ScheduleId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM app.ScheduledReports WHERE ScheduleName LIKE N'SCH-SEED:%')
BEGIN
    DECLARE @uid INT;
    SELECT TOP 1 @uid = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY UserId;

    INSERT INTO app.ScheduledReports
        (ScheduleName, ReportId, ReportName, FrequencyCode, Recipients, IsActive, NextRunDate, LastRunDate, CreatedBy, CreatedDate)
    VALUES
        (N'SCH-SEED: Daily premium summary', N'rpt-premium-summary', N'Premium Summary', N'Daily',
         N'mary.johnson1@apexinsurance.local', 1,
         DATEADD(DAY, 1, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
         DATEADD(DAY, -1, SYSUTCDATETIME()), @uid, DATEADD(DAY, -14, SYSUTCDATETIME())),
        (N'SCH-SEED: Weekly claims loss ratio', N'rpt-claims-loss-ratio', N'Claims Loss Ratio', N'Weekly',
         N'claims.ops@apexinsurance.local;uw.lead@apexinsurance.local', 1,
         DATEADD(DAY, 7 - (DATEPART(WEEKDAY, SYSUTCDATETIME()) + @@DATEFIRST - 2) % 7, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
         DATEADD(DAY, -7, SYSUTCDATETIME()), @uid, DATEADD(DAY, -30, SYSUTCDATETIME())),
        (N'SCH-SEED: Monthly AR aging', N'rpt-ar-aging', N'AR Aging', N'Monthly',
         N'billing@apexinsurance.local', 1,
         DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)),
         DATEADD(MONTH, -1, SYSUTCDATETIME()), @uid, DATEADD(DAY, -45, SYSUTCDATETIME())),
        (N'SCH-SEED: Weekly UW queue (paused)', N'rpt-uw-queue', N'Underwriting Queue', N'Weekly',
         N'underwriting@apexinsurance.local', 0,
         NULL, DATEADD(DAY, -21, SYSUTCDATETIME()), @uid, DATEADD(DAY, -60, SYSUTCDATETIME())),
        (N'SCH-SEED: Daily audit trail', N'rpt-audit-trail', N'Audit Trail Summary', N'Daily',
         N'compliance@apexinsurance.local', 1,
         DATEADD(DAY, 1, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
         DATEADD(HOUR, -20, SYSUTCDATETIME()), @uid, DATEADD(DAY, -7, SYSUTCDATETIME()));

    PRINT 'Scheduled report sample rows inserted.';
END
ELSE
BEGIN
    PRINT 'Scheduled reports seed skipped — SCH-SEED rows already present.';
END
GO
