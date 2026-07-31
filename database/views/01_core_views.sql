/*
    Core reporting and operational views
*/
USE [ApexInsurance];
GO

CREATE VIEW [dbo].[vw_ActivePolicies]
AS
SELECT
    p.[PolicyId],
    p.[PolicyNumber],
    p.[CustomerId],
    c.[LegalName] AS [CustomerName],
    p.[BrokerId],
    b.[LegalName] AS [BrokerName],
    p.[ProductId],
    pr.[ProductName],
    p.[StatusCode],
    p.[EffectiveDate],
    p.[ExpirationDate],
    p.[AnnualPremium],
    p.[WrittenPremium]
FROM [dbo].[Policies] p
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = p.[CustomerId]
LEFT JOIN [dbo].[Brokers] b ON b.[BrokerId] = p.[BrokerId]
INNER JOIN [dbo].[Products] pr ON pr.[ProductId] = p.[ProductId]
WHERE p.[IsDeleted] = 0
  AND p.[StatusCode] IN (N'Active', N'Bound', N'InForce')
  AND p.[ExpirationDate] >= CAST(GETDATE() AS DATE);
GO

CREATE VIEW [dbo].[vw_OpenClaims]
AS
SELECT
    cl.[ClaimId],
    cl.[ClaimNumber],
    cl.[PolicyId],
    p.[PolicyNumber],
    cl.[CustomerId],
    c.[LegalName] AS [CustomerName],
    cl.[ClaimStatusCode],
    cl.[ClaimTypeCode],
    cl.[LossDate],
    cl.[ReportedDate],
    cl.[TotalIncurred],
    cl.[TotalPaid],
    cl.[TotalReserved],
    cl.[AdjusterId]
FROM [dbo].[Claims] cl
INNER JOIN [dbo].[Policies] p ON p.[PolicyId] = cl.[PolicyId]
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = cl.[CustomerId]
WHERE cl.[IsDeleted] = 0
  AND cl.[ClaimStatusCode] NOT IN (N'Closed', N'Denied', N'Withdrawn');
GO

CREATE VIEW [dbo].[vw_CustomerSummary]
AS
SELECT
    c.[CustomerId],
    c.[CustomerNumber],
    c.[LegalName],
    c.[CustomerTypeCode],
    c.[StatusCode],
    c.[PrimaryBrokerId],
    b.[LegalName] AS [BrokerName],
    (SELECT COUNT(*) FROM [dbo].[Policies] p WHERE p.[CustomerId] = c.[CustomerId] AND p.[IsDeleted] = 0) AS [PolicyCount],
    (SELECT COUNT(*) FROM [dbo].[Claims] cl WHERE cl.[CustomerId] = c.[CustomerId] AND cl.[IsDeleted] = 0) AS [ClaimCount],
    (SELECT ISNULL(SUM(p.[AnnualPremium]), 0) FROM [dbo].[Policies] p WHERE p.[CustomerId] = c.[CustomerId] AND p.[IsDeleted] = 0 AND p.[StatusCode] = N'Active') AS [TotalAnnualPremium]
FROM [dbo].[Customers] c
LEFT JOIN [dbo].[Brokers] b ON b.[BrokerId] = c.[PrimaryBrokerId]
WHERE c.[IsDeleted] = 0;
GO

CREATE VIEW [dbo].[vw_BrokerProduction]
AS
SELECT
    b.[BrokerId],
    b.[BrokerCode],
    b.[LegalName] AS [BrokerName],
    COUNT(DISTINCT p.[PolicyId]) AS [PolicyCount],
    SUM(p.[WrittenPremium]) AS [TotalWrittenPremium],
    SUM(p.[AnnualPremium]) AS [TotalAnnualPremium],
    COUNT(DISTINCT p.[CustomerId]) AS [CustomerCount]
FROM [dbo].[Brokers] b
LEFT JOIN [dbo].[Policies] p ON p.[BrokerId] = b.[BrokerId] AND p.[IsDeleted] = 0
WHERE b.[IsDeleted] = 0
GROUP BY b.[BrokerId], b.[BrokerCode], b.[LegalName];
GO

CREATE VIEW [dbo].[vw_PremiumByProduct]
AS
SELECT
    pr.[ProductId],
    pr.[ProductCode],
    pr.[ProductName],
    pr.[LineOfBusinessCode],
    COUNT(p.[PolicyId]) AS [PolicyCount],
    SUM(p.[WrittenPremium]) AS [TotalWrittenPremium],
    SUM(p.[AnnualPremium]) AS [TotalAnnualPremium],
    AVG(p.[AnnualPremium]) AS [AvgAnnualPremium]
FROM [dbo].[Products] pr
LEFT JOIN [dbo].[Policies] p ON p.[ProductId] = pr.[ProductId] AND p.[IsDeleted] = 0
WHERE pr.[IsActive] = 1
GROUP BY pr.[ProductId], pr.[ProductCode], pr.[ProductName], pr.[LineOfBusinessCode];
GO

CREATE VIEW [dbo].[vw_PolicyExpirations]
AS
SELECT
    p.[PolicyId],
    p.[PolicyNumber],
    p.[CustomerId],
    c.[LegalName] AS [CustomerName],
    p.[ExpirationDate],
    DATEDIFF(DAY, GETDATE(), p.[ExpirationDate]) AS [DaysToExpiration],
    p.[AnnualPremium],
    p.[BrokerId]
FROM [dbo].[Policies] p
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = p.[CustomerId]
WHERE p.[IsDeleted] = 0
  AND p.[StatusCode] = N'Active'
  AND p.[ExpirationDate] BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 90, CAST(GETDATE() AS DATE));
GO

CREATE VIEW [dbo].[vw_ClaimsSummary]
AS
SELECT
    cl.[ClaimStatusCode],
    cl.[ClaimTypeCode],
    COUNT(*) AS [ClaimCount],
    SUM(cl.[TotalIncurred]) AS [TotalIncurred],
    SUM(cl.[TotalPaid]) AS [TotalPaid],
    SUM(cl.[TotalReserved]) AS [TotalReserved],
    AVG(cl.[TotalIncurred]) AS [AvgIncurred]
FROM [dbo].[Claims] cl
WHERE cl.[IsDeleted] = 0
GROUP BY cl.[ClaimStatusCode], cl.[ClaimTypeCode];
GO

CREATE VIEW [dbo].[vw_AgingReceivables]
AS
SELECT
    i.[InvoiceId],
    i.[InvoiceNumber],
    i.[CustomerId],
    c.[LegalName] AS [CustomerName],
    i.[InvoiceDate],
    i.[DueDate],
    i.[TotalAmount],
    i.[AmountPaid],
    i.[TotalAmount] - i.[AmountPaid] AS [BalanceDue],
    DATEDIFF(DAY, i.[DueDate], CAST(GETDATE() AS DATE)) AS [DaysPastDue],
    CASE
        WHEN DATEDIFF(DAY, i.[DueDate], CAST(GETDATE() AS DATE)) <= 0 THEN N'Current'
        WHEN DATEDIFF(DAY, i.[DueDate], CAST(GETDATE() AS DATE)) <= 30 THEN N'1-30'
        WHEN DATEDIFF(DAY, i.[DueDate], CAST(GETDATE() AS DATE)) <= 60 THEN N'31-60'
        WHEN DATEDIFF(DAY, i.[DueDate], CAST(GETDATE() AS DATE)) <= 90 THEN N'61-90'
        ELSE N'90+'
    END AS [AgingBucket]
FROM [dbo].[Invoices] i
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = i.[CustomerId]
WHERE i.[StatusCode] NOT IN (N'Paid', N'Cancelled', N'Void')
  AND i.[TotalAmount] > i.[AmountPaid];
GO

CREATE VIEW [dbo].[vw_UnderwritingQueue]
AS
SELECT
    s.[SubmissionId],
    s.[SubmissionNumber],
    s.[CustomerId],
    c.[LegalName] AS [CustomerName],
    s.[ProductId],
    pr.[ProductName],
    s.[StatusCode],
    s.[ReceivedDate],
    s.[UnderwriterId],
    ur.[ReferralId],
    ur.[PriorityCode],
    ur.[ReferralReasonCode]
FROM [dbo].[Submissions] s
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = s.[CustomerId]
INNER JOIN [dbo].[Products] pr ON pr.[ProductId] = s.[ProductId]
LEFT JOIN [dbo].[UnderwritingReferrals] ur ON ur.[SubmissionId] = s.[SubmissionId] AND ur.[StatusCode] = N'Open'
WHERE s.[StatusCode] IN (N'Pending', N'Referred', N'InReview');
GO

CREATE VIEW [dbo].[vw_PendingWorkflowTasks]
AS
SELECT
    wt.[WorkflowTaskId],
    wt.[TaskCode],
    wt.[TaskName],
    wt.[StatusCode],
    wt.[PriorityCode],
    wt.[DueDate],
    wi.[EntityType],
    wi.[EntityId],
    wa.[AssignedToUserId],
    u.[DisplayName] AS [AssignedToName]
FROM [dbo].[WorkflowTasks] wt
INNER JOIN [dbo].[WorkflowInstances] wi ON wi.[WorkflowInstanceId] = wt.[WorkflowInstanceId]
LEFT JOIN [dbo].[WorkflowAssignments] wa ON wa.[WorkflowTaskId] = wt.[WorkflowTaskId] AND wa.[IsActive] = 1
LEFT JOIN [dbo].[Users] u ON u.[UserId] = wa.[AssignedToUserId]
WHERE wt.[StatusCode] IN (N'Pending', N'InProgress', N'Assigned');
GO

CREATE VIEW [dbo].[vw_UserPermissions]
AS
SELECT DISTINCT
    u.[UserId],
    u.[Email],
    r.[RoleCode],
    p.[PermissionCode],
    p.[ModuleCode]
FROM [dbo].[Users] u
INNER JOIN [dbo].[UserRoles] ur ON ur.[UserId] = u.[UserId]
INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
INNER JOIN [dbo].[RolePermissions] rp ON rp.[RoleId] = r.[RoleId]
INNER JOIN [dbo].[Permissions] p ON p.[PermissionId] = rp.[PermissionId]
WHERE u.[IsDeleted] = 0 AND u.[IsActive] = 1;
GO

CREATE VIEW [dbo].[vw_LossRatioByProduct]
AS
SELECT
    pr.[ProductId],
    pr.[ProductCode],
    pr.[ProductName],
    ISNULL(SUM(p.[AnnualPremium]), 0) AS [EarnedPremium],
    ISNULL(SUM(cl.[TotalPaid]), 0) AS [TotalClaimsPaid],
    CASE WHEN ISNULL(SUM(p.[AnnualPremium]), 0) = 0 THEN 0
         ELSE ISNULL(SUM(cl.[TotalPaid]), 0) / SUM(p.[AnnualPremium]) END AS [LossRatio]
FROM [dbo].[Products] pr
LEFT JOIN [dbo].[Policies] p ON p.[ProductId] = pr.[ProductId] AND p.[IsDeleted] = 0
LEFT JOIN [dbo].[Claims] cl ON cl.[PolicyId] = p.[PolicyId] AND cl.[IsDeleted] = 0
GROUP BY pr.[ProductId], pr.[ProductCode], pr.[ProductName];
GO

CREATE VIEW [dbo].[vw_QuotePipeline]
AS
SELECT
    q.[QuoteId],
    q.[QuoteNumber],
    q.[CustomerId],
    c.[LegalName] AS [CustomerName],
    q.[BrokerId],
    q.[StatusCode],
    q.[QuotedPremium],
    q.[EffectiveDate],
    q.[QuoteValidUntil],
    DATEDIFF(DAY, CAST(GETDATE() AS DATE), q.[QuoteValidUntil]) AS [DaysUntilExpiry]
FROM [dbo].[Quotes] q
INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = q.[CustomerId]
WHERE q.[StatusCode] IN (N'Quoted', N'Pending', N'Referred');
GO

CREATE VIEW [dbo].[vw_ClaimPaymentsSummary]
AS
SELECT
    cl.[ClaimId],
    cl.[ClaimNumber],
    COUNT(cp.[PaymentId]) AS [PaymentCount],
    SUM(cp.[PaymentAmount]) AS [TotalPayments],
    MAX(cp.[PaymentDate]) AS [LastPaymentDate]
FROM [dbo].[Claims] cl
LEFT JOIN [dbo].[ClaimPayments] cp ON cp.[ClaimId] = cl.[ClaimId]
WHERE cl.[IsDeleted] = 0
GROUP BY cl.[ClaimId], cl.[ClaimNumber];
GO

CREATE VIEW [dbo].[vw_DocumentIndex]
AS
SELECT
    d.[DocumentId],
    d.[DocumentTypeCode],
    d.[Title],
    d.[FileName],
    d.[StatusCode],
    dl.[EntityType],
    dl.[EntityId],
    d.[CreatedDate],
    d.[CreatedBy]
FROM [dbo].[Documents] d
LEFT JOIN [dbo].[DocumentLinks] dl ON dl.[DocumentId] = d.[DocumentId]
WHERE d.[IsDeleted] = 0;
GO

CREATE VIEW [dbo].[vw_NotificationQueue]
AS
SELECT
    N'Email' AS [Channel],
    eq.[EmailQueueId] AS [QueueId],
    eq.[ToAddress] AS [Recipient],
    eq.[Subject],
    eq.[StatusCode],
    eq.[ScheduledDate],
    eq.[CreatedDate]
FROM [dbo].[EmailQueue] eq
WHERE eq.[StatusCode] IN (N'Pending', N'Processing')
UNION ALL
SELECT
    N'SMS' AS [Channel],
    sq.[SmsQueueId] AS [QueueId],
    sq.[ToPhoneNumber] AS [Recipient],
    LEFT(sq.[MessageBody], 50) AS [Subject],
    sq.[StatusCode],
    sq.[ScheduledDate],
    sq.[CreatedDate]
FROM [dbo].[SmsQueue] sq
WHERE sq.[StatusCode] IN (N'Pending', N'Processing');
GO
