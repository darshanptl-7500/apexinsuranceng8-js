/*
    Billing & accounting tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Invoices]
(
    [InvoiceId]         INT             IDENTITY(1,1) NOT NULL,
    [InvoiceNumber]     NVARCHAR(30)    NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [PolicyId]          INT             NULL,
    [InvoiceDate]       DATE            NOT NULL,
    [DueDate]           DATE            NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [SubtotalAmount]    DECIMAL(18,2)   NOT NULL,
    [TaxAmount]         DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_Invoices_TaxAmount] DEFAULT (0),
    [TotalAmount]       DECIMAL(18,2)   NOT NULL,
    [AmountPaid]        DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_Invoices_AmountPaid] DEFAULT (0),
    [BalanceDue]        AS ([TotalAmount] - [AmountPaid]),
    [CurrencyCode]      NVARCHAR(3)     NOT NULL CONSTRAINT [DF_Invoices_CurrencyCode] DEFAULT (N'USD'),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Invoices_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Invoices] PRIMARY KEY CLUSTERED ([InvoiceId]),
    CONSTRAINT [UQ_Invoices_InvoiceNumber] UNIQUE ([InvoiceNumber]),
    CONSTRAINT [FK_Invoices_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_Invoices_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId])
);
GO

CREATE TABLE [dbo].[InvoiceLines]
(
    [InvoiceLineId]     INT             IDENTITY(1,1) NOT NULL,
    [InvoiceId]         INT             NOT NULL,
    [LineNumber]        INT             NOT NULL,
    [LineTypeCode]      NVARCHAR(20)    NOT NULL,
    [Description]       NVARCHAR(500)   NOT NULL,
    [Quantity]          DECIMAL(10,2)   NOT NULL CONSTRAINT [DF_InvoiceLines_Quantity] DEFAULT (1),
    [UnitPrice]         DECIMAL(18,2)   NOT NULL,
    [LineAmount]        DECIMAL(18,2)   NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_InvoiceLines_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_InvoiceLines] PRIMARY KEY CLUSTERED ([InvoiceLineId]),
    CONSTRAINT [FK_InvoiceLines_Invoices] FOREIGN KEY ([InvoiceId]) REFERENCES [dbo].[Invoices]([InvoiceId]),
    CONSTRAINT [UQ_InvoiceLines_Invoice_Line] UNIQUE ([InvoiceId], [LineNumber])
);
GO

CREATE TABLE [dbo].[Payments]
(
    [PaymentId]         INT             IDENTITY(1,1) NOT NULL,
    [PaymentNumber]     NVARCHAR(30)    NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [PaymentDate]       DATE            NOT NULL,
    [PaymentMethodCode] NVARCHAR(20)    NOT NULL,
    [PaymentAmount]     DECIMAL(18,2)   NOT NULL,
    [ReferenceNumber]   NVARCHAR(50)    NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Payments_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Payments] PRIMARY KEY CLUSTERED ([PaymentId]),
    CONSTRAINT [UQ_Payments_PaymentNumber] UNIQUE ([PaymentNumber]),
    CONSTRAINT [FK_Payments_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [CK_Payments_Amount] CHECK ([PaymentAmount] > 0)
);
GO

CREATE TABLE [dbo].[PaymentAllocations]
(
    [AllocationId]      INT             IDENTITY(1,1) NOT NULL,
    [PaymentId]         INT             NOT NULL,
    [InvoiceId]         INT             NOT NULL,
    [AllocatedAmount]   DECIMAL(18,2)   NOT NULL,
    [AllocationDate]    DATETIME2(0)    NOT NULL CONSTRAINT [DF_PaymentAllocations_AllocationDate] DEFAULT (SYSUTCDATETIME()),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PaymentAllocations_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PaymentAllocations] PRIMARY KEY CLUSTERED ([AllocationId]),
    CONSTRAINT [FK_PaymentAllocations_Payments] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payments]([PaymentId]),
    CONSTRAINT [FK_PaymentAllocations_Invoices] FOREIGN KEY ([InvoiceId]) REFERENCES [dbo].[Invoices]([InvoiceId])
);
GO

CREATE TABLE [dbo].[Refunds]
(
    [RefundId]          INT             IDENTITY(1,1) NOT NULL,
    [PaymentId]         INT             NULL,
    [InvoiceId]         INT             NULL,
    [CustomerId]        INT             NOT NULL,
    [RefundAmount]      DECIMAL(18,2)   NOT NULL,
    [RefundDate]        DATE            NOT NULL,
    [RefundReasonCode]  NVARCHAR(20)    NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [ApprovedBy]        INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Refunds_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Refunds] PRIMARY KEY CLUSTERED ([RefundId]),
    CONSTRAINT [FK_Refunds_Payments] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payments]([PaymentId]),
    CONSTRAINT [FK_Refunds_Invoices] FOREIGN KEY ([InvoiceId]) REFERENCES [dbo].[Invoices]([InvoiceId]),
    CONSTRAINT [FK_Refunds_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId])
);
GO

CREATE TABLE [dbo].[LedgerEntries]
(
    [LedgerEntryId]     BIGINT          IDENTITY(1,1) NOT NULL,
    [EntryDate]         DATE            NOT NULL,
    [AccountCode]       NVARCHAR(20)    NOT NULL,
    [DebitAmount]       DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_LedgerEntries_DebitAmount] DEFAULT (0),
    [CreditAmount]      DECIMAL(18,2)   NOT NULL CONSTRAINT [DF_LedgerEntries_CreditAmount] DEFAULT (0),
    [ReferenceType]     NVARCHAR(30)    NOT NULL,
    [ReferenceId]       INT             NOT NULL,
    [Description]       NVARCHAR(500)   NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_LedgerEntries_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_LedgerEntries] PRIMARY KEY CLUSTERED ([LedgerEntryId]),
    CONSTRAINT [CK_LedgerEntries_Amount] CHECK (
        ([DebitAmount] > 0 AND [CreditAmount] = 0) OR
        ([CreditAmount] > 0 AND [DebitAmount] = 0)
    )
);
GO

CREATE TABLE [dbo].[BillingSchedules]
(
    [BillingScheduleId] INT             IDENTITY(1,1) NOT NULL,
    [PolicyId]          INT             NOT NULL,
    [InstallmentNumber] INT             NOT NULL,
    [DueDate]           DATE            NOT NULL,
    [InstallmentAmount] DECIMAL(18,2)   NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [InvoiceId]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_BillingSchedules_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_BillingSchedules] PRIMARY KEY CLUSTERED ([BillingScheduleId]),
    CONSTRAINT [FK_BillingSchedules_Policies] FOREIGN KEY ([PolicyId]) REFERENCES [dbo].[Policies]([PolicyId]),
    CONSTRAINT [FK_BillingSchedules_Invoices] FOREIGN KEY ([InvoiceId]) REFERENCES [dbo].[Invoices]([InvoiceId])
);
GO
