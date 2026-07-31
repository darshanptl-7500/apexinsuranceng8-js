/*
    Broker stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Broker_Create]
    @LegalName NVARCHAR(300),
    @LicenseNumber NVARCHAR(50) = NULL,
    @LicenseState NVARCHAR(2) = NULL,
    @CreatedBy INT = NULL,
    @BrokerId INT OUTPUT,
    @BrokerCode NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @BrokerCode = N'BRK-' + RIGHT(N'00000' + CAST(ABS(CHECKSUM(NEWID())) % 99999 AS NVARCHAR(5)), 5);
    INSERT INTO [dbo].[Brokers] ([BrokerCode], [LegalName], [LicenseNumber], [LicenseState], [CreatedBy])
    VALUES (@BrokerCode, @LegalName, @LicenseNumber, @LicenseState, @CreatedBy);
    SET @BrokerId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Broker_Update]
    @BrokerId INT,
    @LegalName NVARCHAR(300) = NULL,
    @StatusCode NVARCHAR(20) = NULL,
    @LicenseExpiryDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Brokers]
    SET [LegalName] = ISNULL(@LegalName, [LegalName]),
        [StatusCode] = ISNULL(@StatusCode, [StatusCode]),
        [LicenseExpiryDate] = ISNULL(@LicenseExpiryDate, [LicenseExpiryDate]),
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [BrokerId] = @BrokerId AND [IsDeleted] = 0;
END;
GO

CREATE PROCEDURE [dbo].[usp_Broker_GetById]
    @BrokerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[Brokers] WHERE [BrokerId] = @BrokerId AND [IsDeleted] = 0;
    SELECT * FROM [dbo].[BrokerContacts] WHERE [BrokerId] = @BrokerId;
    SELECT * FROM [dbo].[BrokerTerritories] WHERE [BrokerId] = @BrokerId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Broker_Search]
    @SearchTerm NVARCHAR(200) = NULL,
    @StatusCode NVARCHAR(20) = NULL,
    @StateCode NVARCHAR(2) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DISTINCT b.[BrokerId], b.[BrokerCode], b.[LegalName], b.[StatusCode], b.[LicenseState]
    FROM [dbo].[Brokers] b
    LEFT JOIN [dbo].[BrokerTerritories] bt ON bt.[BrokerId] = b.[BrokerId]
    WHERE b.[IsDeleted] = 0
      AND (@SearchTerm IS NULL OR b.[LegalName] LIKE N'%' + @SearchTerm + N'%' OR b.[BrokerCode] = @SearchTerm)
      AND (@StatusCode IS NULL OR b.[StatusCode] = @StatusCode)
      AND (@StateCode IS NULL OR bt.[StateCode] = @StateCode OR b.[LicenseState] = @StateCode)
    ORDER BY b.[LegalName]
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE PROCEDURE [dbo].[usp_Broker_GetCommissions]
    @BrokerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[fn_GetBrokerCommissionRates](@BrokerId);
END;
GO

CREATE PROCEDURE [dbo].[usp_Broker_AssignTerritory]
    @BrokerId INT,
    @StateCode NVARCHAR(2),
    @CountyName NVARCHAR(100) = NULL,
    @IsExclusive BIT = 0,
    @EffectiveDate DATE,
    @TerritoryId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[BrokerTerritories] ([BrokerId], [StateCode], [CountyName], [IsExclusive], [EffectiveDate])
    VALUES (@BrokerId, @StateCode, @CountyName, @IsExclusive, @EffectiveDate);
    SET @TerritoryId = SCOPE_IDENTITY();
END;
GO
