/*
    Policy and quoting stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Policy_Create]
    @CustomerId INT,
    @ProductId INT,
    @BrokerId INT = NULL,
    @EffectiveDate DATE,
    @ExpirationDate DATE,
    @AnnualPremium DECIMAL(18,2),
    @CreatedBy INT = NULL,
    @PolicyId INT OUTPUT,
    @PolicyNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    INSERT INTO [dbo].[Policies] ([PolicyNumber], [CustomerId], [BrokerId], [ProductId], [StatusCode], [EffectiveDate], [ExpirationDate], [WrittenPremium], [AnnualPremium], [CreatedBy])
    VALUES (N'PENDING', @CustomerId, @BrokerId, @ProductId, N'Pending', @EffectiveDate, @ExpirationDate, @AnnualPremium, @AnnualPremium, @CreatedBy);
    SET @PolicyId = SCOPE_IDENTITY();
    SET @PolicyNumber = [dbo].[fn_FormatPolicyNumber](@PolicyId);
    UPDATE [dbo].[Policies] SET [PolicyNumber] = @PolicyNumber WHERE [PolicyId] = @PolicyId;
    COMMIT TRANSACTION;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_Update]
    @PolicyId INT,
    @StatusCode NVARCHAR(20) = NULL,
    @AnnualPremium DECIMAL(18,2) = NULL,
    @ModifiedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Policies]
    SET [StatusCode] = ISNULL(@StatusCode, [StatusCode]),
        [AnnualPremium] = ISNULL(@AnnualPremium, [AnnualPremium]),
        [WrittenPremium] = ISNULL(@AnnualPremium, [WrittenPremium]),
        [ModifiedBy] = @ModifiedBy,
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [PolicyId] = @PolicyId AND [IsDeleted] = 0;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_GetById]
    @PolicyId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[Policies] WHERE [PolicyId] = @PolicyId AND [IsDeleted] = 0;
    SELECT * FROM [dbo].[PolicyCoverages] WHERE [PolicyId] = @PolicyId;
    SELECT * FROM [dbo].[PolicyInsureds] WHERE [PolicyId] = @PolicyId;
    SELECT * FROM [dbo].[PolicyPremiums] WHERE [PolicyId] = @PolicyId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_GetByNumber]
    @PolicyNumber NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PolicyId INT;
    SELECT @PolicyId = [PolicyId] FROM [dbo].[Policies] WHERE [PolicyNumber] = @PolicyNumber AND [IsDeleted] = 0;
    EXEC [dbo].[usp_Policy_GetById] @PolicyId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_Search]
    @SearchTerm NVARCHAR(100) = NULL,
    @CustomerId INT = NULL,
    @StatusCode NVARCHAR(20) = NULL,
    @BrokerId INT = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.[PolicyId], p.[PolicyNumber], p.[CustomerId], c.[LegalName], p.[StatusCode], p.[EffectiveDate], p.[ExpirationDate], p.[AnnualPremium]
    FROM [dbo].[Policies] p
    INNER JOIN [dbo].[Customers] c ON c.[CustomerId] = p.[CustomerId]
    WHERE p.[IsDeleted] = 0
      AND (@SearchTerm IS NULL OR p.[PolicyNumber] LIKE @SearchTerm + N'%')
      AND (@CustomerId IS NULL OR p.[CustomerId] = @CustomerId)
      AND (@StatusCode IS NULL OR p.[StatusCode] = @StatusCode)
      AND (@BrokerId IS NULL OR p.[BrokerId] = @BrokerId)
    ORDER BY p.[CreatedDate] DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_AddCoverage]
    @PolicyId INT,
    @CoverageId INT,
    @LimitAmount DECIMAL(18,2),
    @DeductibleAmount DECIMAL(18,2) = NULL,
    @PremiumAmount DECIMAL(18,2),
    @PolicyCoverageId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[PolicyCoverages] ([PolicyId], [CoverageId], [LimitAmount], [DeductibleAmount], [PremiumAmount])
    VALUES (@PolicyId, @CoverageId, @LimitAmount, @DeductibleAmount, @PremiumAmount);
    SET @PolicyCoverageId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_AddInsured]
    @PolicyId INT,
    @InsuredName NVARCHAR(300),
    @InsuredTypeCode NVARCHAR(20),
    @IsPrimary BIT = 0,
    @PolicyInsuredId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[PolicyInsureds] ([PolicyId], [InsuredName], [InsuredTypeCode], [IsPrimary])
    VALUES (@PolicyId, @InsuredName, @InsuredTypeCode, @IsPrimary);
    SET @PolicyInsuredId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_CalculatePremium]
    @PolicyId INT,
    @TotalPremium DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT @TotalPremium = ISNULL(SUM([PremiumAmount]), 0) FROM [dbo].[PolicyCoverages] WHERE [PolicyId] = @PolicyId;
    UPDATE [dbo].[Policies] SET [AnnualPremium] = @TotalPremium, [WrittenPremium] = @TotalPremium WHERE [PolicyId] = @PolicyId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_Renew]
    @PolicyId INT,
    @RenewalEffectiveDate DATE,
    @ProposedPremium DECIMAL(18,2) = NULL,
    @RenewalId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[PolicyRenewals] ([PolicyId], [RenewalStatusCode], [RenewalEffectiveDate], [ProposedPremium])
    VALUES (@PolicyId, N'Pending', @RenewalEffectiveDate, @ProposedPremium);
    SET @RenewalId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_Cancel]
    @PolicyId INT,
    @CancellationTypeCode NVARCHAR(20),
    @CancellationReasonCode NVARCHAR(20),
    @CancellationDate DATE,
    @ApprovedBy INT = NULL,
    @CancellationId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    INSERT INTO [dbo].[PolicyCancellations] ([PolicyId], [CancellationTypeCode], [CancellationReasonCode], [CancellationDate], [ApprovedBy])
    VALUES (@PolicyId, @CancellationTypeCode, @CancellationReasonCode, @CancellationDate, @ApprovedBy);
    SET @CancellationId = SCOPE_IDENTITY();
    UPDATE [dbo].[Policies] SET [StatusCode] = N'Cancelled', [CancellationDate] = @CancellationDate, [ModifiedDate] = SYSUTCDATETIME() WHERE [PolicyId] = @PolicyId;
    COMMIT TRANSACTION;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_Endorse]
    @PolicyId INT,
    @EndorsementTypeId INT,
    @EffectiveDate DATE,
    @PremiumChange DECIMAL(18,2) = 0,
    @Description NVARCHAR(1000) = NULL,
    @CreatedBy INT = NULL,
    @EndorsementId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @EndorsementSeq INT;
    SELECT @EndorsementSeq = COUNT(*) + 1 FROM [dbo].[PolicyEndorsements] WHERE [PolicyId] = @PolicyId;
    DECLARE @EndorsementNumber NVARCHAR(20) = N'END-' + CAST(@PolicyId AS NVARCHAR(10)) + N'-' + CAST(@EndorsementSeq AS NVARCHAR(5));
    INSERT INTO [dbo].[PolicyEndorsements] ([PolicyId], [EndorsementTypeId], [EndorsementNumber], [EffectiveDate], [PremiumChange], [Description], [StatusCode], [CreatedBy])
    VALUES (@PolicyId, @EndorsementTypeId, @EndorsementNumber, @EffectiveDate, @PremiumChange, @Description, N'Active', @CreatedBy);
    SET @EndorsementId = SCOPE_IDENTITY();
    UPDATE [dbo].[Policies] SET [AnnualPremium] = [AnnualPremium] + @PremiumChange, [ModifiedDate] = SYSUTCDATETIME() WHERE [PolicyId] = @PolicyId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_CreateQuote]
    @CustomerId INT,
    @ProductId INT,
    @BrokerId INT = NULL,
    @QuotedPremium DECIMAL(18,2),
    @EffectiveDate DATE,
    @ExpirationDate DATE,
    @CreatedBy INT = NULL,
    @QuoteId INT OUTPUT,
    @QuoteNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @QuoteNumber = N'QTE-' + FORMAT(GETDATE(), 'yyyyMMdd') + N'-' + RIGHT(N'0000' + CAST(ABS(CHECKSUM(NEWID())) % 9999 AS NVARCHAR(4)), 4);
    INSERT INTO [dbo].[Quotes] ([QuoteNumber], [CustomerId], [BrokerId], [ProductId], [StatusCode], [QuotedPremium], [EffectiveDate], [ExpirationDate], [QuoteValidUntil], [CreatedBy])
    VALUES (@QuoteNumber, @CustomerId, @BrokerId, @ProductId, N'Quoted', @QuotedPremium, @EffectiveDate, @ExpirationDate, DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), @CreatedBy);
    SET @QuoteId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Policy_BindQuote]
    @QuoteId INT,
    @CreatedBy INT = NULL,
    @PolicyId INT OUTPUT,
    @PolicyNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CustomerId INT, @ProductId INT, @BrokerId INT, @Premium DECIMAL(18,2), @Eff DATE, @Exp DATE;
    SELECT @CustomerId = [CustomerId], @ProductId = [ProductId], @BrokerId = [BrokerId],
           @Premium = [QuotedPremium], @Eff = [EffectiveDate], @Exp = [ExpirationDate]
    FROM [dbo].[Quotes] WHERE [QuoteId] = @QuoteId;

    EXEC [dbo].[usp_Policy_Create] @CustomerId, @ProductId, @BrokerId, @Eff, @Exp, @Premium, @CreatedBy, @PolicyId OUTPUT, @PolicyNumber OUTPUT;
    UPDATE [dbo].[Quotes] SET [StatusCode] = N'Bound', [ModifiedDate] = SYSUTCDATETIME() WHERE [QuoteId] = @QuoteId;
    UPDATE [dbo].[Policies] SET [QuoteId] = @QuoteId, [StatusCode] = N'Active' WHERE [PolicyId] = @PolicyId;
END;
GO
