/*
    Customer domain tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Customers]
(
    [CustomerId]        INT             IDENTITY(1,1) NOT NULL,
    [CustomerNumber]    NVARCHAR(20)    NOT NULL,
    [LegalName]         NVARCHAR(300)   NOT NULL,
    [DBAName]           NVARCHAR(300)   NULL,
    [TaxId]             NVARCHAR(20)    NULL,
    [CustomerTypeCode]  NVARCHAR(20)    NOT NULL,
    [IndustryCode]      NVARCHAR(20)    NULL,
    [NAICSCode]         NVARCHAR(10)    NULL,
    [SICCode]           NVARCHAR(10)    NULL,
    [AnnualRevenue]     DECIMAL(18,2)   NULL,
    [EmployeeCount]     INT             NULL,
    [YearsInBusiness]   INT             NULL,
    [CreditRating]      NVARCHAR(10)    NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL CONSTRAINT [DF_Customers_StatusCode] DEFAULT (N'Prospect'),
    [PrimaryBrokerId]   INT             NULL,
    [UnderwriterId]     INT             NULL,
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Customers_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Customers_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Customers] PRIMARY KEY CLUSTERED ([CustomerId]),
    CONSTRAINT [UQ_Customers_CustomerNumber] UNIQUE ([CustomerNumber]),
    CONSTRAINT [CK_Customers_CustomerTypeCode] CHECK ([CustomerTypeCode] IN (N'Commercial', N'Individual', N'Government', N'NonProfit'))
);
GO

CREATE TABLE [dbo].[CustomerContacts]
(
    [ContactId]         INT             IDENTITY(1,1) NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [ContactTypeCode]   NVARCHAR(20)    NOT NULL,
    [FirstName]         NVARCHAR(100)   NOT NULL,
    [LastName]          NVARCHAR(100)   NOT NULL,
    [Title]             NVARCHAR(100)   NULL,
    [Email]             NVARCHAR(256)   NULL,
    [Phone]             NVARCHAR(30)    NULL,
    [MobilePhone]       NVARCHAR(30)    NULL,
    [IsPrimary]         BIT             NOT NULL CONSTRAINT [DF_CustomerContacts_IsPrimary] DEFAULT (0),
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_CustomerContacts_IsActive] DEFAULT (1),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_CustomerContacts_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CustomerContacts] PRIMARY KEY CLUSTERED ([ContactId]),
    CONSTRAINT [FK_CustomerContacts_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId])
);
GO

CREATE TABLE [dbo].[CustomerAddresses]
(
    [AddressId]         INT             IDENTITY(1,1) NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [AddressTypeCode]   NVARCHAR(20)    NOT NULL,
    [AddressLine1]      NVARCHAR(200)   NOT NULL,
    [AddressLine2]      NVARCHAR(200)   NULL,
    [City]              NVARCHAR(100)   NOT NULL,
    [StateCode]         NVARCHAR(2)     NOT NULL,
    [PostalCode]        NVARCHAR(20)    NOT NULL,
    [CountryCode]       NVARCHAR(3)     NOT NULL CONSTRAINT [DF_CustomerAddresses_CountryCode] DEFAULT (N'USA'),
    [IsPrimary]         BIT             NOT NULL CONSTRAINT [DF_CustomerAddresses_IsPrimary] DEFAULT (0),
    [IsVerified]        BIT             NOT NULL CONSTRAINT [DF_CustomerAddresses_IsVerified] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_CustomerAddresses_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CustomerAddresses] PRIMARY KEY CLUSTERED ([AddressId]),
    CONSTRAINT [FK_CustomerAddresses_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId])
);
GO

CREATE TABLE [dbo].[CustomerCommunications]
(
    [CommunicationId]   BIGINT          IDENTITY(1,1) NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [ContactId]         INT             NULL,
    [ChannelCode]       NVARCHAR(20)    NOT NULL,
    [DirectionCode]     NVARCHAR(10)    NOT NULL,
    [Subject]           NVARCHAR(500)   NULL,
    [Body]              NVARCHAR(MAX)   NULL,
    [CommunicationDate] DATETIME2(0)    NOT NULL CONSTRAINT [DF_CustomerCommunications_CommunicationDate] DEFAULT (SYSUTCDATETIME()),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_CustomerCommunications_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CustomerCommunications] PRIMARY KEY CLUSTERED ([CommunicationId]),
    CONSTRAINT [FK_CustomerCommunications_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId]),
    CONSTRAINT [FK_CustomerCommunications_Contacts] FOREIGN KEY ([ContactId]) REFERENCES [dbo].[CustomerContacts]([ContactId]),
    CONSTRAINT [CK_CustomerCommunications_ChannelCode] CHECK ([ChannelCode] IN (N'Email', N'Phone', N'SMS', N'Mail', N'Portal'))
);
GO

CREATE TABLE [dbo].[CustomerNotes]
(
    [NoteId]            BIGINT          IDENTITY(1,1) NOT NULL,
    [CustomerId]        INT             NOT NULL,
    [NoteTypeCode]      NVARCHAR(20)    NOT NULL,
    [NoteText]          NVARCHAR(MAX)   NOT NULL,
    [IsPinned]          BIT             NOT NULL CONSTRAINT [DF_CustomerNotes_IsPinned] DEFAULT (0),
    [IsConfidential]    BIT             NOT NULL CONSTRAINT [DF_CustomerNotes_IsConfidential] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_CustomerNotes_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CustomerNotes] PRIMARY KEY CLUSTERED ([NoteId]),
    CONSTRAINT [FK_CustomerNotes_Customers] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([CustomerId])
);
GO
