/*
    Sample notification templates + inbox rows for Notification Center.
    Idempotent — skips when NTF-SEED templates already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplates WHERE TemplateCode LIKE N'NTF-SEED-%')
BEGIN
    INSERT INTO dbo.NotificationTemplates (TemplateCode, TemplateName, ChannelCode, Subject, BodyTemplate, IsActive)
    VALUES
        (N'NTF-SEED-TASK', N'Task assignment', N'InApp', N'Task assigned: {{TaskName}}', N'You have a new workflow task: {{TaskName}}.', 1),
        (N'NTF-SEED-CLAIM', N'Claim update', N'InApp', N'Claim {{ClaimNumber}} updated', N'Claim status changed for {{ClaimNumber}}.', 1),
        (N'NTF-SEED-BILL', N'Invoice reminder', N'Email', N'Invoice {{InvoiceNumber}} due', N'Reminder: invoice {{InvoiceNumber}} is due soon.', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Notifications WHERE Subject LIKE N'NTF-SEED:%')
BEGIN
    DECLARE @u1 INT, @u2 INT, @u3 INT;
    DECLARE @tTask INT, @tClaim INT, @tBill INT;
    DECLARE @c1 INT;

    SELECT TOP 1 @u1 = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY UserId;
    SELECT TOP 1 @u2 = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 AND UserId > ISNULL(@u1, 0) ORDER BY UserId;
    SELECT TOP 1 @u3 = UserId FROM dbo.Users WHERE IsDeleted = 0 AND IsActive = 1 AND UserId > ISNULL(@u2, 0) ORDER BY UserId;
    SET @u2 = ISNULL(@u2, @u1);
    SET @u3 = ISNULL(@u3, @u1);

    SELECT @tTask = TemplateId FROM dbo.NotificationTemplates WHERE TemplateCode = N'NTF-SEED-TASK';
    SELECT @tClaim = TemplateId FROM dbo.NotificationTemplates WHERE TemplateCode = N'NTF-SEED-CLAIM';
    SELECT @tBill = TemplateId FROM dbo.NotificationTemplates WHERE TemplateCode = N'NTF-SEED-BILL';
    SELECT TOP 1 @c1 = CustomerId FROM dbo.Customers WHERE IsDeleted = 0 ORDER BY CustomerId;

    IF @u1 IS NULL
    BEGIN
        PRINT 'Notifications seed skipped — need at least one user.';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Notifications
            (UserId, CustomerId, TemplateId, ChannelCode, Subject, Body, StatusCode, SentDate, ReadDate, EntityType, EntityId, CreatedDate)
        VALUES
            (@u1, @c1, @tTask, N'InApp',
             N'NTF-SEED: New task assigned',
             N'Workflow task TASK-SEED-0001 was assigned to you. Due within 24 hours.',
             N'Unread', DATEADD(HOUR, -6, SYSUTCDATETIME()), NULL, N'Task', 1, DATEADD(HOUR, -6, SYSUTCDATETIME())),
            (@u1, NULL, @tClaim, N'InApp',
             N'NTF-SEED: Claim status update',
             N'Claim CLM-1001 moved to Under Review.',
             N'Unread', DATEADD(HOUR, -4, SYSUTCDATETIME()), NULL, N'Claim', 1, DATEADD(HOUR, -4, SYSUTCDATETIME())),
            (@u2, @c1, @tBill, N'Email',
             N'NTF-SEED: Invoice due soon',
             N'Invoice INV-SEED reminder — balance due in 7 days.',
             N'Sent', DATEADD(DAY, -2, SYSUTCDATETIME()), NULL, N'Invoice', 1, DATEADD(DAY, -2, SYSUTCDATETIME())),
            (@u2, NULL, @tTask, N'InApp',
             N'NTF-SEED: SLA warning',
             N'Task TASK-SEED-0005 is overdue. Please complete or reassign.',
             N'Unread', DATEADD(HOUR, -2, SYSUTCDATETIME()), NULL, N'Task', 5, DATEADD(HOUR, -2, SYSUTCDATETIME())),
            (@u3, NULL, @tClaim, N'InApp',
             N'NTF-SEED: Document ready',
             N'OCR completed for policy endorsement packet.',
             N'Read', DATEADD(DAY, -5, SYSUTCDATETIME()), DATEADD(DAY, -4, SYSUTCDATETIME()), N'Document', 1, DATEADD(DAY, -5, SYSUTCDATETIME())),
            (@u1, NULL, @tBill, N'InApp',
             N'NTF-SEED: Payment posted',
             N'Payment PAY-SEED-0001 was applied to open invoices.',
             N'Read', DATEADD(DAY, -1, SYSUTCDATETIME()), DATEADD(HOUR, -20, SYSUTCDATETIME()), N'Payment', 1, DATEADD(DAY, -1, SYSUTCDATETIME())),
            (@u3, @c1, @tTask, N'SMS',
             N'NTF-SEED: MFA notice',
             N'A new device signed in to your ACIP account.',
             N'Unread', DATEADD(MINUTE, -30, SYSUTCDATETIME()), NULL, NULL, NULL, DATEADD(MINUTE, -30, SYSUTCDATETIME())),
            (@u2, NULL, @tClaim, N'InApp',
             N'NTF-SEED: Referral pending',
             N'Underwriting referral needs decision.',
             N'Unread', DATEADD(MINUTE, -15, SYSUTCDATETIME()), NULL, N'Submission', 1, DATEADD(MINUTE, -15, SYSUTCDATETIME()));

        PRINT 'Notification sample rows inserted.';
    END
END
ELSE
BEGIN
    PRINT 'Notification sample already present — skipped.';
END
GO
