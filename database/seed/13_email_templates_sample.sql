/*
    Extra NotificationTemplates for Email Templates screen (P2 #13).
    Idempotent — skips when ETL-SEED templates already exist.
    Base NTF-SEED rows come from 10_notifications_sample.sql.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplates WHERE TemplateCode LIKE N'ETL-SEED-%')
BEGIN
    INSERT INTO dbo.NotificationTemplates (TemplateCode, TemplateName, ChannelCode, Subject, BodyTemplate, IsActive)
    VALUES
        (N'ETL-SEED-WELCOME', N'Welcome email', N'Email',
         N'Welcome to Apex Commercial Insurance',
         N'Dear {{DisplayName}},\n\nYour ACIP account is ready. Sign in with {{Email}}.\n\n— Apex Insurance', 1),
        (N'ETL-SEED-PWD', N'Password reset email', N'Email',
         N'Reset your ACIP password',
         N'Use this link to reset your password (expires in 2 hours):\n{{ResetUrl}}\n\nIf you did not request this, ignore this message.', 1),
        (N'ETL-SEED-POL', N'Policy issued', N'Email',
         N'Policy {{PolicyNumber}} issued',
         N'Policy {{PolicyNumber}} for {{CustomerName}} is now Active. Effective {{EffectiveDate}}.', 1),
        (N'ETL-SEED-CLM', N'Claim acknowledgment', N'Email',
         N'Claim {{ClaimNumber}} received',
         N'We received claim {{ClaimNumber}}. An adjuster will contact you shortly.', 1),
        (N'ETL-SEED-INV', N'Invoice sent', N'Email',
         N'Invoice {{InvoiceNumber}} — amount due {{AmountDue}}',
         N'Please remit payment for invoice {{InvoiceNumber}} by {{DueDate}}.', 1),
        (N'ETL-SEED-SMS', N'SMS MFA code', N'SMS',
         NULL,
         N'Your ACIP verification code is {{Code}}. Valid for 10 minutes.', 1);

    PRINT 'Email / notification template seed rows inserted.';
END
ELSE
BEGIN
    PRINT 'Email template seed skipped — ETL-SEED rows already present.';
END
GO
