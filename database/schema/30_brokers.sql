/*
    Broker domain tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Brokers]
(
    [BrokerId]          INT             IDENTITY(1,1) NOT NULL,
    [BrokerCode]        NVARCHAR(20)    NOT NULL,
    [LegalName]         NVARCHAR(300)   NOT NULL,
    [DBAName]           NVARCHAR(300)   NULL,
    [LicenseNumber]     NVARCHAR(50)    NULL,
    [LicenseState]      NVARCHAR(2)     NULL,
    [LicenseExpiryDate] DATE            NULL,
    [TaxId]             NVARCHAR(20)    NULL,
    [CommissionTierCode] NVARCHAR(20)   NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL CONSTRAINT [DF_Brokers_StatusCode] DEFAULT (N'Active'),
    [AppointmentDate]   DATE            NULL,
    [TerminationDate]   DATE            NULL,
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Brokers_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Brokers_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Brokers] PRIMARY KEY CLUSTERED ([BrokerId]),
    CONSTRAINT [UQ_Brokers_BrokerCode] UNIQUE ([BrokerCode])
);
GO

CREATE TABLE [dbo].[BrokerContacts]
(
    [BrokerContactId]   INT             IDENTITY(1,1) NOT NULL,
    [BrokerId]          INT             NOT NULL,
    [ContactTypeCode]   NVARCHAR(20)    NOT NULL,
    [FirstName]         NVARCHAR(100)   NOT NULL,
    [LastName]          NVARCHAR(100)   NOT NULL,
    [Email]             NVARCHAR(256)   NULL,
    [Phone]             NVARCHAR(30)    NULL,
    [IsPrimary]         BIT             NOT NULL CONSTRAINT [DF_BrokerContacts_IsPrimary] DEFAULT (0),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_BrokerContacts_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_BrokerContacts] PRIMARY KEY CLUSTERED ([BrokerContactId]),
    CONSTRAINT [FK_BrokerContacts_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId])
);
GO

CREATE TABLE [dbo].[BrokerCommissions]
(
    [CommissionId]      INT             IDENTITY(1,1) NOT NULL,
    [BrokerId]          INT             NOT NULL,
    [ProductId]         INT             NULL,
    [CommissionRate]    DECIMAL(5,4)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [CommissionTypeCode] NVARCHAR(20)   NOT NULL CONSTRAINT [DF_BrokerCommissions_CommissionTypeCode] DEFAULT (N'NewBusiness'),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_BrokerCommissions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_BrokerCommissions] PRIMARY KEY CLUSTERED ([CommissionId]),
    CONSTRAINT [FK_BrokerCommissions_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId]),
    CONSTRAINT [CK_BrokerCommissions_Rate] CHECK ([CommissionRate] >= 0 AND [CommissionRate] <= 1)
);
GO

CREATE TABLE [dbo].[BrokerAgreements]
(
    [AgreementId]       INT             IDENTITY(1,1) NOT NULL,
    [BrokerId]          INT             NOT NULL,
    [AgreementNumber]   NVARCHAR(30)    NOT NULL,
    [AgreementTypeCode] NVARCHAR(20)    NOT NULL,
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [DocumentId]        INT             NULL,
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_BrokerAgreements_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_BrokerAgreements] PRIMARY KEY CLUSTERED ([AgreementId]),
    CONSTRAINT [FK_BrokerAgreements_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId]),
    CONSTRAINT [UQ_BrokerAgreements_AgreementNumber] UNIQUE ([AgreementNumber])
);
GO

CREATE TABLE [dbo].[BrokerTerritories]
(
    [TerritoryId]       INT             IDENTITY(1,1) NOT NULL,
    [BrokerId]          INT             NOT NULL,
    [StateCode]         NVARCHAR(2)     NOT NULL,
    [CountyName]        NVARCHAR(100)   NULL,
    [PostalCodePrefix]  NVARCHAR(10)    NULL,
    [IsExclusive]       BIT             NOT NULL CONSTRAINT [DF_BrokerTerritories_IsExclusive] DEFAULT (0),
    [EffectiveDate]     DATE            NOT NULL,
    [ExpirationDate]    DATE            NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_BrokerTerritories_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_BrokerTerritories] PRIMARY KEY CLUSTERED ([TerritoryId]),
    CONSTRAINT [FK_BrokerTerritories_Brokers] FOREIGN KEY ([BrokerId]) REFERENCES [dbo].[Brokers]([BrokerId])
);
GO
