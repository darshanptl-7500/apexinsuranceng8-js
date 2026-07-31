/*
    Audit and history triggers
*/
USE [ApexInsurance];
GO

CREATE TRIGGER [dbo].[trg_Policies_Audit]
ON [dbo].[Policies]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [audit].[AuditLogs] ([TableName], [RecordId], [ActionCode], [OldValues], [NewValues], [ChangedBy])
    SELECT N'Policies', i.[PolicyId], N'INSERT', NULL,
        (SELECT i.[PolicyNumber], i.[StatusCode], i.[AnnualPremium] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        i.[CreatedBy]
    FROM inserted i
    LEFT JOIN deleted d ON 1 = 0;

    INSERT INTO [audit].[AuditLogs] ([TableName], [RecordId], [ActionCode], [OldValues], [NewValues], [ChangedBy])
    SELECT N'Policies', i.[PolicyId], N'UPDATE',
        (SELECT d.[PolicyNumber], d.[StatusCode], d.[AnnualPremium] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        (SELECT i.[PolicyNumber], i.[StatusCode], i.[AnnualPremium] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        i.[ModifiedBy]
    FROM inserted i
    INNER JOIN deleted d ON d.[PolicyId] = i.[PolicyId];

    INSERT INTO [audit].[AuditLogs] ([TableName], [RecordId], [ActionCode], [OldValues], [NewValues])
    SELECT N'Policies', d.[PolicyId], N'DELETE',
        (SELECT d.[PolicyNumber], d.[StatusCode] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL
    FROM deleted d
    LEFT JOIN inserted i ON i.[PolicyId] = d.[PolicyId]
    WHERE i.[PolicyId] IS NULL;
END;
GO

CREATE TRIGGER [dbo].[trg_Policies_History]
ON [dbo].[Policies]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE h SET [ValidTo] = SYSUTCDATETIME()
    FROM [hist].[Policies] h
    INNER JOIN inserted i ON i.[PolicyId] = h.[PolicyId]
    WHERE h.[ValidTo] IS NULL;

    INSERT INTO [hist].[Policies] ([PolicyId], [PolicyNumber], [CustomerId], [StatusCode], [EffectiveDate], [ExpirationDate], [AnnualPremium], [ValidFrom], [ChangedBy])
    SELECT i.[PolicyId], i.[PolicyNumber], i.[CustomerId], i.[StatusCode], i.[EffectiveDate], i.[ExpirationDate], i.[AnnualPremium], SYSUTCDATETIME(), i.[ModifiedBy]
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_Claims_Audit]
ON [dbo].[Claims]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [audit].[AuditLogs] ([TableName], [RecordId], [ActionCode], [NewValues], [ChangedBy])
    SELECT N'Claims', i.[ClaimId], N'INSERT',
        (SELECT i.[ClaimNumber], i.[ClaimStatusCode], i.[TotalIncurred] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        i.[CreatedBy]
    FROM inserted i
    WHERE NOT EXISTS (SELECT 1 FROM deleted d WHERE d.[ClaimId] = i.[ClaimId]);

    INSERT INTO [audit].[AuditLogs] ([TableName], [RecordId], [ActionCode], [OldValues], [NewValues], [ChangedBy])
    SELECT N'Claims', i.[ClaimId], N'UPDATE',
        (SELECT d.[ClaimStatusCode], d.[TotalIncurred], d.[TotalPaid] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        (SELECT i.[ClaimStatusCode], i.[TotalIncurred], i.[TotalPaid] FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
        i.[ModifiedBy]
    FROM inserted i
    INNER JOIN deleted d ON d.[ClaimId] = i.[ClaimId];
END;
GO

CREATE TRIGGER [dbo].[trg_Claims_History]
ON [dbo].[Claims]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE h SET [ValidTo] = SYSUTCDATETIME()
    FROM [hist].[Claims] h
    INNER JOIN inserted i ON i.[ClaimId] = h.[ClaimId]
    WHERE h.[ValidTo] IS NULL;

    INSERT INTO [hist].[Claims] ([ClaimId], [ClaimNumber], [PolicyId], [ClaimStatusCode], [TotalIncurred], [TotalPaid], [ValidFrom], [ChangedBy])
    SELECT i.[ClaimId], i.[ClaimNumber], i.[PolicyId], i.[ClaimStatusCode], i.[TotalIncurred], i.[TotalPaid], SYSUTCDATETIME(), i.[ModifiedBy]
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_Customers_History]
ON [dbo].[Customers]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE h SET [ValidTo] = SYSUTCDATETIME()
    FROM [hist].[Customers] h
    INNER JOIN inserted i ON i.[CustomerId] = h.[CustomerId]
    WHERE h.[ValidTo] IS NULL;

    INSERT INTO [hist].[Customers] ([CustomerId], [CustomerNumber], [LegalName], [StatusCode], [ValidFrom], [ChangedBy])
    SELECT i.[CustomerId], i.[CustomerNumber], i.[LegalName], i.[StatusCode], SYSUTCDATETIME(), i.[ModifiedBy]
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_Users_Audit]
ON [dbo].[Users]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [hist].[Users] ([UserId], [Email], [IsActive], [IsLocked], [ValidFrom], [ChangedBy])
    SELECT i.[UserId], i.[Email], i.[IsActive], i.[IsLocked], SYSUTCDATETIME(), i.[ModifiedBy]
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_Invoices_History]
ON [dbo].[Invoices]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE h SET [ValidTo] = SYSUTCDATETIME()
    FROM [hist].[Invoices] h
    INNER JOIN inserted i ON i.[InvoiceId] = h.[InvoiceId]
    WHERE h.[ValidTo] IS NULL;

    INSERT INTO [hist].[Invoices] ([InvoiceId], [InvoiceNumber], [StatusCode], [TotalAmount], [AmountPaid], [ValidFrom])
    SELECT i.[InvoiceId], i.[InvoiceNumber], i.[StatusCode], i.[TotalAmount], i.[AmountPaid], SYSUTCDATETIME()
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_Brokers_History]
ON [dbo].[Brokers]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE h SET [ValidTo] = SYSUTCDATETIME()
    FROM [hist].[Brokers] h
    INNER JOIN inserted i ON i.[BrokerId] = h.[BrokerId]
    WHERE h.[ValidTo] IS NULL;

    INSERT INTO [hist].[Brokers] ([BrokerId], [BrokerCode], [LegalName], [StatusCode], [ValidFrom])
    SELECT i.[BrokerId], i.[BrokerCode], i.[LegalName], i.[StatusCode], SYSUTCDATETIME()
    FROM inserted i;
END;
GO

CREATE TRIGGER [dbo].[trg_ClaimPayments_UpdateTotals]
ON [dbo].[ClaimPayments]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE c SET [TotalPaid] = ISNULL(t.[TotalPaid], 0)
    FROM [dbo].[Claims] c
    INNER JOIN (
        SELECT [ClaimId], SUM([PaymentAmount]) AS [TotalPaid]
        FROM [dbo].[ClaimPayments]
        WHERE [StatusCode] = N'Paid'
        GROUP BY [ClaimId]
    ) t ON t.[ClaimId] = c.[ClaimId]
    WHERE c.[ClaimId] IN (SELECT [ClaimId] FROM inserted);
END;
GO
