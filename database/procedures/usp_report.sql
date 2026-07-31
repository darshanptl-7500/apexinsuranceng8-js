/*
    Reporting stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Report_PremiumByProduct]
    @LineOfBusinessCode NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[vw_PremiumByProduct]
    WHERE @LineOfBusinessCode IS NULL OR [LineOfBusinessCode] = @LineOfBusinessCode
    ORDER BY [TotalAnnualPremium] DESC;
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_ClaimsSummary]
    @FromDate DATE = NULL,
    @ToDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @FromDate IS NULL SET @FromDate = DATEADD(YEAR, -1, CAST(GETDATE() AS DATE));
    IF @ToDate IS NULL SET @ToDate = CAST(GETDATE() AS DATE);

    SELECT cl.[ClaimStatusCode], cl.[ClaimTypeCode], COUNT(*) AS [ClaimCount],
           SUM(cl.[TotalIncurred]) AS [TotalIncurred], SUM(cl.[TotalPaid]) AS [TotalPaid]
    FROM [dbo].[Claims] cl
    WHERE cl.[IsDeleted] = 0 AND cl.[LossDate] BETWEEN @FromDate AND @ToDate
    GROUP BY cl.[ClaimStatusCode], cl.[ClaimTypeCode];
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_BrokerProduction]
    @FromDate DATE = NULL,
    @ToDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT b.[BrokerId], b.[BrokerCode], b.[LegalName],
           COUNT(p.[PolicyId]) AS [PolicyCount],
           SUM(p.[WrittenPremium]) AS [WrittenPremium]
    FROM [dbo].[Brokers] b
    LEFT JOIN [dbo].[Policies] p ON p.[BrokerId] = b.[BrokerId] AND p.[IsDeleted] = 0
        AND (@FromDate IS NULL OR p.[EffectiveDate] >= @FromDate)
        AND (@ToDate IS NULL OR p.[EffectiveDate] <= @ToDate)
    WHERE b.[IsDeleted] = 0
    GROUP BY b.[BrokerId], b.[BrokerCode], b.[LegalName]
    ORDER BY [WrittenPremium] DESC;
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_OpenClaims]
    @AdjusterId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[vw_OpenClaims]
    WHERE @AdjusterId IS NULL OR [AdjusterId] = @AdjusterId
    ORDER BY [LossDate] DESC;
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_PolicyExpirations]
    @DaysAhead INT = 90
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.[PolicyId], p.[PolicyNumber], c.[LegalName], p.[ExpirationDate],
           DATEDIFF(DAY, GETDATE(), p.[ExpirationDate]) AS [DaysToExpiration], p.[AnnualPremium]
    FROM [dbo].[Policies] p
    INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = p.[CustomerId]
    WHERE p.[IsDeleted] = 0 AND p.[StatusCode] = N'Active'
      AND p.[ExpirationDate] BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, @DaysAhead, CAST(GETDATE() AS DATE))
    ORDER BY p.[ExpirationDate];
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_LossRatio]
    @ProductId INT = NULL,
    @FromDate DATE = NULL,
    @ToDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[vw_LossRatioByProduct]
    WHERE @ProductId IS NULL OR [ProductId] = @ProductId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_AgingReceivables]
    @CustomerId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[vw_AgingReceivables]
    WHERE @CustomerId IS NULL OR [CustomerId] = @CustomerId
    ORDER BY [DaysPastDue] DESC;
END;
GO

CREATE PROCEDURE [dbo].[usp_Report_UnderwritingQueue]
    @UnderwriterId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[vw_UnderwritingQueue]
    WHERE @UnderwriterId IS NULL OR [UnderwriterId] = @UnderwriterId
    ORDER BY [PriorityCode], [ReceivedDate];
END;
GO
