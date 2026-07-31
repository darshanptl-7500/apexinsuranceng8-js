/*
    Table-valued functions
*/
USE [ApexInsurance];
GO

CREATE FUNCTION [dbo].[fn_GetPolicyCoverages](@PolicyId INT)
RETURNS TABLE
AS
RETURN
(
    SELECT
        pc.[PolicyCoverageId],
        pc.[PolicyId],
        c.[CoverageCode],
        c.[CoverageName],
        pc.[LimitAmount],
        pc.[DeductibleAmount],
        pc.[PremiumAmount]
    FROM [dbo].[PolicyCoverages] pc
    INNER JOIN [dbo].[Coverages] c ON c.[CoverageId] = pc.[CoverageId]
    WHERE pc.[PolicyId] = @PolicyId
);
GO

CREATE FUNCTION [dbo].[fn_GetCustomerPolicies](@CustomerId INT)
RETURNS TABLE
AS
RETURN
(
    SELECT
        p.[PolicyId],
        p.[PolicyNumber],
        p.[StatusCode],
        p.[EffectiveDate],
        p.[ExpirationDate],
        p.[AnnualPremium],
        pr.[ProductName]
    FROM [dbo].[Policies] p
    INNER JOIN [dbo].[Products] pr ON pr.[ProductId] = p.[ProductId]
    WHERE p.[CustomerId] = @CustomerId AND p.[IsDeleted] = 0
);
GO

CREATE FUNCTION [dbo].[fn_GetOpenClaimsByPolicy](@PolicyId INT)
RETURNS TABLE
AS
RETURN
(
    SELECT
        cl.[ClaimId],
        cl.[ClaimNumber],
        cl.[ClaimStatusCode],
        cl.[LossDate],
        cl.[TotalIncurred],
        cl.[TotalPaid]
    FROM [dbo].[Claims] cl
    WHERE cl.[PolicyId] = @PolicyId
      AND cl.[IsDeleted] = 0
      AND cl.[ClaimStatusCode] NOT IN (N'Closed', N'Denied')
);
GO

CREATE FUNCTION [dbo].[fn_GetBrokerCommissionRates](@BrokerId INT)
RETURNS TABLE
AS
RETURN
(
    SELECT
        bc.[CommissionId],
        bc.[ProductId],
        pr.[ProductCode],
        bc.[CommissionRate],
        bc.[EffectiveDate],
        bc.[ExpirationDate],
        bc.[CommissionTypeCode]
    FROM [dbo].[BrokerCommissions] bc
    LEFT JOIN [dbo].[Products] pr ON pr.[ProductId] = bc.[ProductId]
    WHERE bc.[BrokerId] = @BrokerId
      AND bc.[EffectiveDate] <= CAST(GETDATE() AS DATE)
      AND (bc.[ExpirationDate] IS NULL OR bc.[ExpirationDate] >= CAST(GETDATE() AS DATE))
);
GO

CREATE FUNCTION [dbo].[fn_GetUserRoles](@UserId INT)
RETURNS TABLE
AS
RETURN
(
    SELECT
        r.[RoleId],
        r.[RoleCode],
        r.[RoleName],
        ur.[AssignedDate],
        ur.[ExpiresDate]
    FROM [dbo].[UserRoles] ur
    INNER JOIN [dbo].[Roles] r ON r.[RoleId] = ur.[RoleId]
    WHERE ur.[UserId] = @UserId
      AND (ur.[ExpiresDate] IS NULL OR ur.[ExpiresDate] > SYSUTCDATETIME())
);
GO
