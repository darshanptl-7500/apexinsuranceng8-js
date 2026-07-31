/*
    Sample premium payments + allocations for Payment History browse.
    Idempotent — skips when PAY-SEED-* rows already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE PaymentNumber LIKE N'PAY-SEED-%')
BEGIN
    DECLARE @c1 INT, @c2 INT, @c3 INT;
    DECLARE @i1 INT, @i2 INT, @i3 INT;
    DECLARE @p1 INT, @p2 INT, @p3 INT, @p4 INT;

    SELECT TOP 1 @c1 = CustomerId FROM dbo.Customers WHERE IsDeleted = 0 ORDER BY CustomerId;
    SELECT TOP 1 @c2 = CustomerId FROM dbo.Customers WHERE IsDeleted = 0 AND CustomerId > ISNULL(@c1, 0) ORDER BY CustomerId;
    SELECT TOP 1 @c3 = CustomerId FROM dbo.Customers WHERE IsDeleted = 0 AND CustomerId > ISNULL(@c2, 0) ORDER BY CustomerId;
    SET @c2 = ISNULL(@c2, @c1);
    SET @c3 = ISNULL(@c3, @c1);

    SELECT TOP 1 @i1 = InvoiceId FROM dbo.Invoices WHERE CustomerId = @c1 ORDER BY InvoiceId;
    SELECT TOP 1 @i2 = InvoiceId FROM dbo.Invoices WHERE CustomerId = @c2 ORDER BY InvoiceId;
    SELECT TOP 1 @i3 = InvoiceId FROM dbo.Invoices WHERE CustomerId = @c3 ORDER BY InvoiceId;
    SET @i2 = ISNULL(@i2, @i1);
    SET @i3 = ISNULL(@i3, @i1);

    IF @c1 IS NULL OR @i1 IS NULL
    BEGIN
        PRINT 'Payment seed skipped — need at least one customer and invoice.';
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Payments (PaymentNumber, CustomerId, PaymentDate, PaymentMethodCode, PaymentAmount, ReferenceNumber, StatusCode, CreatedBy, CreatedDate)
        VALUES
            (N'PAY-SEED-0001', @c1, DATEADD(DAY, -14, CAST(SYSUTCDATETIME() AS DATE)), N'ACH', 1250.00, N'ACH-44192', N'Posted', 1, SYSUTCDATETIME()),
            (N'PAY-SEED-0002', @c2, DATEADD(DAY, -7, CAST(SYSUTCDATETIME() AS DATE)), N'Check', 980.50, N'CHK-10088', N'Cleared', 1, SYSUTCDATETIME()),
            (N'PAY-SEED-0003', @c3, DATEADD(DAY, -2, CAST(SYSUTCDATETIME() AS DATE)), N'Wire', 2500.00, N'WIRE-77A', N'Pending', 1, SYSUTCDATETIME()),
            (N'PAY-SEED-0004', @c1, CAST(SYSUTCDATETIME() AS DATE), N'CreditCard', 450.00, N'CC-9921', N'Posted', 1, SYSUTCDATETIME());

        SELECT @p1 = PaymentId FROM dbo.Payments WHERE PaymentNumber = N'PAY-SEED-0001';
        SELECT @p2 = PaymentId FROM dbo.Payments WHERE PaymentNumber = N'PAY-SEED-0002';
        SELECT @p3 = PaymentId FROM dbo.Payments WHERE PaymentNumber = N'PAY-SEED-0003';
        SELECT @p4 = PaymentId FROM dbo.Payments WHERE PaymentNumber = N'PAY-SEED-0004';

        INSERT INTO dbo.PaymentAllocations (PaymentId, InvoiceId, AllocatedAmount, AllocationDate, CreatedDate)
        VALUES
            (@p1, @i1, 1250.00, SYSUTCDATETIME(), SYSUTCDATETIME()),
            (@p2, @i2, 980.50, SYSUTCDATETIME(), SYSUTCDATETIME()),
            (@p3, @i3, 2500.00, SYSUTCDATETIME(), SYSUTCDATETIME()),
            (@p4, @i1, 450.00, SYSUTCDATETIME(), SYSUTCDATETIME());

        PRINT 'Payment seed rows inserted (PAY-SEED-0001..0004).';
    END
END
ELSE
BEGIN
    PRINT 'Payment seed already present — skipped.';
END
GO
