/*
    Billing and invoice stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Invoice_Create]
    @CustomerId INT,
    @PolicyId INT = NULL,
    @InvoiceDate DATE,
    @DueDate DATE,
    @CreatedBy INT = NULL,
    @InvoiceId INT OUTPUT,
    @InvoiceNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @InvoiceNumber = N'INV-' + FORMAT(@InvoiceDate, 'yyyyMMdd') + N'-' + RIGHT(N'0000' + CAST(ABS(CHECKSUM(NEWID())) % 9999 AS NVARCHAR(4)), 4);
    INSERT INTO [dbo].[Invoices] ([InvoiceNumber], [CustomerId], [PolicyId], [InvoiceDate], [DueDate], [StatusCode], [SubtotalAmount], [TotalAmount], [CreatedBy])
    VALUES (@InvoiceNumber, @CustomerId, @PolicyId, @InvoiceDate, @DueDate, N'Draft', 0, 0, @CreatedBy);
    SET @InvoiceId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Invoice_GetById]
    @InvoiceId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[Invoices] WHERE [InvoiceId] = @InvoiceId;
    SELECT * FROM [dbo].[InvoiceLines] WHERE [InvoiceId] = @InvoiceId ORDER BY [LineNumber];
    SELECT pa.* FROM [dbo].[PaymentAllocations] pa WHERE pa.[InvoiceId] = @InvoiceId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Invoice_AddLine]
    @InvoiceId INT,
    @LineTypeCode NVARCHAR(20),
    @Description NVARCHAR(500),
    @UnitPrice DECIMAL(18,2),
    @Quantity DECIMAL(10,2) = 1,
    @InvoiceLineId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @LineNum INT, @LineAmount DECIMAL(18,2);
    SELECT @LineNum = ISNULL(MAX([LineNumber]), 0) + 1 FROM [dbo].[InvoiceLines] WHERE [InvoiceId] = @InvoiceId;
    SET @LineAmount = @UnitPrice * @Quantity;

    INSERT INTO [dbo].[InvoiceLines] ([InvoiceId], [LineNumber], [LineTypeCode], [Description], [Quantity], [UnitPrice], [LineAmount])
    VALUES (@InvoiceId, @LineNum, @LineTypeCode, @Description, @Quantity, @UnitPrice, @LineAmount);
    SET @InvoiceLineId = SCOPE_IDENTITY();

    UPDATE [dbo].[Invoices]
    SET [SubtotalAmount] = [SubtotalAmount] + @LineAmount,
        [TotalAmount] = [SubtotalAmount] + [TaxAmount],
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [InvoiceId] = @InvoiceId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Invoice_Post]
    @InvoiceId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Invoices] SET [StatusCode] = N'Posted', [ModifiedDate] = SYSUTCDATETIME() WHERE [InvoiceId] = @InvoiceId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Invoice_RecordPayment]
    @CustomerId INT,
    @PaymentAmount DECIMAL(18,2),
    @PaymentMethodCode NVARCHAR(20),
    @PaymentDate DATE,
    @InvoiceId INT = NULL,
    @CreatedBy INT = NULL,
    @PaymentId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PaymentNumber NVARCHAR(30) = N'PAY-' + FORMAT(@PaymentDate, 'yyyyMMdd') + N'-' + RIGHT(N'0000' + CAST(ABS(CHECKSUM(NEWID())) % 9999 AS NVARCHAR(4)), 4);

    BEGIN TRANSACTION;
    INSERT INTO [dbo].[Payments] ([PaymentNumber], [CustomerId], [PaymentDate], [PaymentMethodCode], [PaymentAmount], [StatusCode], [CreatedBy])
    VALUES (@PaymentNumber, @CustomerId, @PaymentDate, @PaymentMethodCode, @PaymentAmount, N'Completed', @CreatedBy);
    SET @PaymentId = SCOPE_IDENTITY();

    IF @InvoiceId IS NOT NULL
    BEGIN
        INSERT INTO [dbo].[PaymentAllocations] ([PaymentId], [InvoiceId], [AllocatedAmount])
        VALUES (@PaymentId, @InvoiceId, @PaymentAmount);
        UPDATE [dbo].[Invoices]
        SET [AmountPaid] = [AmountPaid] + @PaymentAmount,
            [StatusCode] = CASE WHEN [AmountPaid] + @PaymentAmount >= [TotalAmount] THEN N'Paid' ELSE N'Partial' END,
            [ModifiedDate] = SYSUTCDATETIME()
        WHERE [InvoiceId] = @InvoiceId;
    END
    COMMIT TRANSACTION;
END;
GO

CREATE PROCEDURE [dbo].[usp_Invoice_ProcessRefund]
    @CustomerId INT,
    @RefundAmount DECIMAL(18,2),
    @RefundReasonCode NVARCHAR(20),
    @PaymentId INT = NULL,
    @InvoiceId INT = NULL,
    @ApprovedBy INT = NULL,
    @RefundId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[Refunds] ([PaymentId], [InvoiceId], [CustomerId], [RefundAmount], [RefundDate], [RefundReasonCode], [StatusCode], [ApprovedBy])
    VALUES (@PaymentId, @InvoiceId, @CustomerId, @RefundAmount, CAST(GETDATE() AS DATE), @RefundReasonCode, N'Approved', @ApprovedBy);
    SET @RefundId = SCOPE_IDENTITY();
END;
GO
