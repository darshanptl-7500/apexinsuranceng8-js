/*
    Apex Commercial Insurance Platform
    Database creation script - SQL Server 2017+ / LocalDB friendly
*/
USE master;
GO

IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'ApexInsurance')
BEGIN
    -- Use default data/log paths (works with LocalDB and standard instances).
    -- Do not hardcode C:\SQLData — that folder is not present on most developer machines.
    CREATE DATABASE [ApexInsurance];
END
GO

-- Some options are unsupported or limited on LocalDB; ignore failures.
BEGIN TRY
    ALTER DATABASE [ApexInsurance] SET RECOVERY SIMPLE;
END TRY
BEGIN CATCH
END CATCH
GO

BEGIN TRY
    ALTER DATABASE [ApexInsurance] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
END TRY
BEGIN CATCH
END CATCH
GO

BEGIN TRY
    ALTER DATABASE [ApexInsurance] SET AUTO_UPDATE_STATISTICS ON;
END TRY
BEGIN CATCH
END CATCH
GO

USE [ApexInsurance];
GO
