/*
    Search stored procedures
*/
USE [ApexInsurance];
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Search_Global]
    @SearchTerm NVARCHAR(200),
    @MaxResults INT = 25
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@MaxResults) N'Customer' AS [EntityType], [CustomerId] AS [EntityId], [CustomerNumber] AS [Reference], [LegalName] AS [DisplayName]
    FROM [dbo].[Customers]
    WHERE [IsDeleted] = 0 AND ([LegalName] LIKE N'%' + @SearchTerm + N'%' OR [CustomerNumber] LIKE @SearchTerm + N'%')
    UNION ALL
    SELECT TOP (@MaxResults) N'Policy', [PolicyId], [PolicyNumber], N'Policy ' + [PolicyNumber]
    FROM [dbo].[Policies]
    WHERE [IsDeleted] = 0 AND [PolicyNumber] LIKE N'%' + @SearchTerm + N'%'
    UNION ALL
    SELECT TOP (@MaxResults) N'Claim', [ClaimId], [ClaimNumber], N'Claim ' + [ClaimNumber]
    FROM [dbo].[Claims]
    WHERE [IsDeleted] = 0 AND [ClaimNumber] LIKE N'%' + @SearchTerm + N'%'
    UNION ALL
    SELECT TOP (@MaxResults) N'Broker', [BrokerId], [BrokerCode], [LegalName]
    FROM [dbo].[Brokers]
    WHERE [IsDeleted] = 0 AND ([LegalName] LIKE N'%' + @SearchTerm + N'%' OR [BrokerCode] = @SearchTerm);
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Search_Customers]
    @SearchTerm NVARCHAR(200),
    @IncludeInactive BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @StatusCode NVARCHAR(20) = CASE WHEN @IncludeInactive = 1 THEN NULL ELSE N'Active' END;
    EXEC [dbo].[usp_Customer_Search] @SearchTerm = @SearchTerm, @StatusCode = @StatusCode;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Search_Policies]
    @SearchTerm NVARCHAR(100) = NULL,
    @CustomerId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC [dbo].[usp_Policy_Search] @SearchTerm = @SearchTerm, @CustomerId = @CustomerId;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Search_Claims]
    @SearchTerm NVARCHAR(100) = NULL,
    @PolicyId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC [dbo].[usp_Claim_Search] @SearchTerm = @SearchTerm, @PolicyId = @PolicyId;
END;
GO
