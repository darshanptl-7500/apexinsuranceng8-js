/*
    Claims stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Claim_Create]
    @PolicyId INT,
    @ClaimTypeCode NVARCHAR(20),
    @LossDate DATETIME2(0),
    @LossDescription NVARCHAR(MAX),
    @LossLocation NVARCHAR(500) = NULL,
    @AdjusterId INT = NULL,
    @CreatedBy INT = NULL,
    @ClaimId INT OUTPUT,
    @ClaimNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CustomerId INT;
    SELECT @CustomerId = [CustomerId] FROM [dbo].[Policies] WHERE [PolicyId] = @PolicyId;

    INSERT INTO [dbo].[Claims] ([ClaimNumber], [PolicyId], [CustomerId], [ClaimStatusCode], [ClaimTypeCode], [LossDate], [LossDescription], [LossLocation], [AdjusterId], [CreatedBy])
    VALUES (N'PENDING', @PolicyId, @CustomerId, N'Open', @ClaimTypeCode, @LossDate, @LossDescription, @LossLocation, @AdjusterId, @CreatedBy);
    SET @ClaimId = SCOPE_IDENTITY();
    SET @ClaimNumber = [dbo].[fn_FormatClaimNumber](@ClaimId);
    UPDATE [dbo].[Claims] SET [ClaimNumber] = @ClaimNumber WHERE [ClaimId] = @ClaimId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_Update]
    @ClaimId INT,
    @ClaimStatusCode NVARCHAR(20) = NULL,
    @AdjusterId INT = NULL,
    @LossDescription NVARCHAR(MAX) = NULL,
    @ModifiedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Claims]
    SET [ClaimStatusCode] = ISNULL(@ClaimStatusCode, [ClaimStatusCode]),
        [AdjusterId] = ISNULL(@AdjusterId, [AdjusterId]),
        [LossDescription] = ISNULL(@LossDescription, [LossDescription]),
        [ModifiedBy] = @ModifiedBy,
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [ClaimId] = @ClaimId AND [IsDeleted] = 0;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_GetById]
    @ClaimId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[Claims] WHERE [ClaimId] = @ClaimId AND [IsDeleted] = 0;
    SELECT * FROM [dbo].[ClaimReserves] WHERE [ClaimId] = @ClaimId ORDER BY [CreatedDate] DESC;
    SELECT * FROM [dbo].[ClaimPayments] WHERE [ClaimId] = @ClaimId ORDER BY [PaymentDate] DESC;
    SELECT * FROM [dbo].[ClaimEvents] WHERE [ClaimId] = @ClaimId ORDER BY [EventDate] DESC;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_GetByNumber]
    @ClaimNumber NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ClaimId INT;
    SELECT @ClaimId = [ClaimId] FROM [dbo].[Claims] WHERE [ClaimNumber] = @ClaimNumber AND [IsDeleted] = 0;
    EXEC [dbo].[usp_Claim_GetById] @ClaimId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_Search]
    @SearchTerm NVARCHAR(100) = NULL,
    @PolicyId INT = NULL,
    @ClaimStatusCode NVARCHAR(20) = NULL,
    @AdjusterId INT = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT cl.[ClaimId], cl.[ClaimNumber], cl.[PolicyId], p.[PolicyNumber], cl.[ClaimStatusCode], cl.[LossDate], cl.[TotalIncurred]
    FROM [dbo].[Claims] cl
    INNER JOIN [dbo].[Policies] p ON p.[PolicyId] = cl.[PolicyId]
    WHERE cl.[IsDeleted] = 0
      AND (@SearchTerm IS NULL OR cl.[ClaimNumber] LIKE @SearchTerm + N'%')
      AND (@PolicyId IS NULL OR cl.[PolicyId] = @PolicyId)
      AND (@ClaimStatusCode IS NULL OR cl.[ClaimStatusCode] = @ClaimStatusCode)
      AND (@AdjusterId IS NULL OR cl.[AdjusterId] = @AdjusterId)
    ORDER BY cl.[ReportedDate] DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_AddReserve]
    @ClaimId INT,
    @ReserveTypeCode NVARCHAR(20),
    @ReserveAmount DECIMAL(18,2),
    @ReasonCode NVARCHAR(20) = NULL,
    @CreatedBy INT = NULL,
    @ReserveId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Previous DECIMAL(18,2);
    SELECT @Previous = [TotalReserved] FROM [dbo].[Claims] WHERE [ClaimId] = @ClaimId;

    INSERT INTO [dbo].[ClaimReserves] ([ClaimId], [ReserveTypeCode], [ReserveAmount], [PreviousAmount], [ReasonCode], [EffectiveDate], [CreatedBy])
    VALUES (@ClaimId, @ReserveTypeCode, @ReserveAmount, @Previous, @ReasonCode, CAST(GETDATE() AS DATE), @CreatedBy);
    SET @ReserveId = SCOPE_IDENTITY();

    UPDATE [dbo].[Claims] SET [TotalReserved] = @ReserveAmount, [TotalIncurred] = [TotalPaid] + @ReserveAmount, [ModifiedDate] = SYSUTCDATETIME()
    WHERE [ClaimId] = @ClaimId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_AddPayment]
    @ClaimId INT,
    @PayeeName NVARCHAR(300),
    @PaymentTypeCode NVARCHAR(20),
    @PaymentAmount DECIMAL(18,2),
    @PaymentDate DATE,
    @CreatedBy INT = NULL,
    @PaymentId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[ClaimPayments] ([ClaimId], [PayeeName], [PaymentTypeCode], [PaymentAmount], [PaymentDate], [StatusCode], [CreatedBy])
    VALUES (@ClaimId, @PayeeName, @PaymentTypeCode, @PaymentAmount, @PaymentDate, N'Pending', @CreatedBy);
    SET @PaymentId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_Close]
    @ClaimId INT,
    @ClosedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Claims]
    SET [ClaimStatusCode] = N'Closed', [ClosedDate] = SYSUTCDATETIME(), [ModifiedBy] = @ClosedBy, [ModifiedDate] = SYSUTCDATETIME()
    WHERE [ClaimId] = @ClaimId;

    INSERT INTO [dbo].[ClaimEvents] ([ClaimId], [EventTypeCode], [EventDescription], [CreatedBy])
    VALUES (@ClaimId, N'Closed', N'Claim closed', @ClosedBy);
END;
GO

CREATE PROCEDURE [dbo].[usp_Claim_FnolIntake]
    @PolicyNumber NVARCHAR(30) = NULL,
    @ReportedBy NVARCHAR(200),
    @LossDate DATETIME2(0),
    @LossDescription NVARCHAR(MAX),
    @LossLocation NVARCHAR(500) = NULL,
    @ChannelCode NVARCHAR(20),
    @FnolId INT OUTPUT,
    @IntakeNumber NVARCHAR(30) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PolicyId INT;
    SELECT @PolicyId = [PolicyId] FROM [dbo].[Policies] WHERE [PolicyNumber] = @PolicyNumber;

    SET @IntakeNumber = N'FNOL-' + FORMAT(GETDATE(), 'yyyyMMddHHmmss');
    INSERT INTO [dbo].[FnolIntake] ([IntakeNumber], [PolicyId], [PolicyNumber], [ReportedBy], [LossDate], [LossDescription], [LossLocation], [StatusCode], [ChannelCode])
    VALUES (@IntakeNumber, @PolicyId, @PolicyNumber, @ReportedBy, @LossDate, @LossDescription, @LossLocation, N'Received', @ChannelCode);
    SET @FnolId = SCOPE_IDENTITY();
END;
GO
