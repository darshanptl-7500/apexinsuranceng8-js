/*
    Scalar and inline functions
*/
USE [ApexInsurance];
GO

CREATE FUNCTION [dbo].[fn_CalculateAge](@BirthDate DATE)
RETURNS INT
AS
BEGIN
    RETURN DATEDIFF(YEAR, @BirthDate, GETDATE())
           - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @BirthDate, GETDATE()), @BirthDate) > GETDATE() THEN 1 ELSE 0 END;
END;
GO

CREATE FUNCTION [dbo].[fn_FormatPolicyNumber](@PolicyId INT)
RETURNS NVARCHAR(30)
AS
BEGIN
    RETURN N'POL-' + RIGHT(N'00000000' + CAST(@PolicyId AS NVARCHAR(8)), 8);
END;
GO

CREATE FUNCTION [dbo].[fn_FormatClaimNumber](@ClaimId INT)
RETURNS NVARCHAR(30)
AS
BEGIN
    RETURN N'CLM-' + RIGHT(N'00000000' + CAST(@ClaimId AS NVARCHAR(8)), 8);
END;
GO

CREATE FUNCTION [dbo].[fn_GetPremiumTotal](@PolicyId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @Total DECIMAL(18,2);
    SELECT @Total = ISNULL(SUM([PremiumAmount]), 0)
    FROM [dbo].[PolicyPremiums]
    WHERE [PolicyId] = @PolicyId;
    RETURN @Total;
END;
GO

CREATE FUNCTION [dbo].[fn_GetClaimIncurred](@ClaimId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @Paid DECIMAL(18,2), @Reserved DECIMAL(18,2);
    SELECT @Paid = ISNULL(SUM([PaymentAmount]), 0) FROM [dbo].[ClaimPayments] WHERE [ClaimId] = @ClaimId AND [StatusCode] = N'Paid';
    SELECT @Reserved = ISNULL(SUM([ReserveAmount]), 0) FROM [dbo].[ClaimReserves] cr
        INNER JOIN (SELECT [ClaimId], MAX([ReserveId]) AS MaxId FROM [dbo].[ClaimReserves] GROUP BY [ClaimId], [ReserveTypeCode]) x
        ON cr.[ReserveId] = x.MaxId AND cr.[ClaimId] = @ClaimId;
    RETURN ISNULL(@Paid, 0) + ISNULL(@Reserved, 0);
END;
GO

CREATE FUNCTION [dbo].[fn_GetInvoiceBalance](@InvoiceId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @Balance DECIMAL(18,2);
    SELECT @Balance = [TotalAmount] - [AmountPaid]
    FROM [dbo].[Invoices]
    WHERE [InvoiceId] = @InvoiceId;
    RETURN ISNULL(@Balance, 0);
END;
GO

CREATE FUNCTION [dbo].[fn_IsPolicyActive](@PolicyId INT)
RETURNS BIT
AS
BEGIN
    IF EXISTS (
        SELECT 1 FROM [dbo].[Policies]
        WHERE [PolicyId] = @PolicyId
          AND [IsDeleted] = 0
          AND [StatusCode] IN (N'Active', N'InForce', N'Bound')
          AND [ExpirationDate] >= CAST(GETDATE() AS DATE)
    )
        RETURN 1;
    RETURN 0;
END;
GO

CREATE FUNCTION [dbo].[fn_DaysBetween](@StartDate DATE, @EndDate DATE)
RETURNS INT
AS
BEGIN
    RETURN DATEDIFF(DAY, @StartDate, @EndDate);
END;
GO

CREATE FUNCTION [dbo].[fn_GetCustomerFullAddress](@CustomerId INT)
RETURNS NVARCHAR(500)
AS
BEGIN
    DECLARE @Addr NVARCHAR(500);
    SELECT TOP 1 @Addr = CONCAT([AddressLine1], N', ', [City], N', ', [StateCode], N' ', [PostalCode])
    FROM [dbo].[CustomerAddresses]
    WHERE [CustomerId] = @CustomerId AND [IsPrimary] = 1;
    RETURN ISNULL(@Addr, N'');
END;
GO

CREATE FUNCTION [dbo].[fn_CalculateCommission](@Premium DECIMAL(18,2), @Rate DECIMAL(5,4))
RETURNS DECIMAL(18,2)
AS
BEGIN
    RETURN ROUND(@Premium * @Rate, 2);
END;
GO

CREATE FUNCTION [dbo].[fn_GetPolicyTermMonths](@PolicyId INT)
RETURNS INT
AS
BEGIN
    DECLARE @Months INT;
    SELECT @Months = DATEDIFF(MONTH, [EffectiveDate], [ExpirationDate])
    FROM [dbo].[Policies]
    WHERE [PolicyId] = @PolicyId;
    RETURN ISNULL(@Months, 0);
END;
GO
