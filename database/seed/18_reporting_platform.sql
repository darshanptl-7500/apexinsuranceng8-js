/*
    Seed reporting catalog — ACIP-domain reports for the Reporting Platform.
*/
USE [ApexInsurance];
GO

MERGE dbo.ReportingCatalog AS t
USING (VALUES
    (N'POLICY_PORTFOLIO', N'Policy Portfolio Summary', N'Underwriting', N'Active/bound policies with written premium by product and broker (from dbo.Policies).', N'json', 1, 10),
    (N'CLAIMS_OPEN_RESERVES', N'Open Claims & Reserves', N'Claims', N'Open claims with total reserved/paid/incurred from dbo.Claims.', N'json', 1, 20),
    (N'UW_SUBMISSION_QUEUE', N'Underwriting Submission Queue', N'Underwriting', N'Submission pipeline by status from dbo.Submissions.', N'json', 1, 30),
    (N'BROKER_PRODUCTION', N'Broker Production', N'Distribution', N'Written premium and policy counts by broker.', N'json', 1, 40),
    (N'AR_AGING_SUMMARY', N'Accounts Receivable Aging', N'Billing', N'Open invoice balances bucketed by days past due.', N'json', 1, 50),
    (N'CYBER_MGA_BORDEREAUX', N'Cyber / Specialty Bordereaux Style', N'Specialty', N'Portfolio-style bordereaux extract for specialty/MGA demo using ACIP policy & submission data.', N'json', 1, 60),
    (N'WORKFLOW_SLA_BREACHES', N'Workflow SLA Monitor', N'Operations', N'Open workflow tasks with due dates and breach indicators.', N'json', 1, 70),
    (N'DOCUMENT_OCR_STATUS', N'Document OCR Status', N'Documents', N'OCR job pipeline status from dbo.OcrJobs (when present).', N'json', 1, 80)
) AS s ([ReportCode], [Name], [Category], [Description], [FormatHint], [IsActive], [SortOrder])
ON t.ReportCode = s.ReportCode
WHEN MATCHED THEN UPDATE SET
    t.Name = s.Name,
    t.Category = s.Category,
    t.Description = s.Description,
    t.FormatHint = s.FormatHint,
    t.IsActive = s.IsActive,
    t.SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT
    (ReportCode, Name, Category, Description, FormatHint, IsActive, SortOrder)
    VALUES (s.ReportCode, s.Name, s.Category, s.Description, s.FormatHint, s.IsActive, s.SortOrder);
GO
