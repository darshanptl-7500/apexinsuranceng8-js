/*
    Apex Commercial Insurance Platform - Schema definitions
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'audit')
    EXEC('CREATE SCHEMA [audit] AUTHORIZATION [dbo];');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'hist')
    EXEC('CREATE SCHEMA [hist] AUTHORIZATION [dbo];');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'ref')
    EXEC('CREATE SCHEMA [ref] AUTHORIZATION [dbo];');
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'app')
    EXEC('CREATE SCHEMA [app] AUTHORIZATION [dbo];');
GO
