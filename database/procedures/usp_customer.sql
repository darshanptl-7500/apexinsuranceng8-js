/*
    Customer stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Customer_Create]
    @LegalName NVARCHAR(300),
    @CustomerTypeCode NVARCHAR(20),
    @DBAName NVARCHAR(300) = NULL,
    @TaxId NVARCHAR(20) = NULL,
    @IndustryCode NVARCHAR(20) = NULL,
    @PrimaryBrokerId INT = NULL,
    @CreatedBy INT = NULL,
    @CustomerId INT OUTPUT,
    @CustomerNumber NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @CustomerNumber = N'CUST-' + RIGHT(N'000000' + CAST(ABS(CHECKSUM(NEWID())) % 999999 AS NVARCHAR(6)), 6);

    INSERT INTO [dbo].[Customers] ([CustomerNumber], [LegalName], [DBAName], [TaxId], [CustomerTypeCode], [IndustryCode], [PrimaryBrokerId], [CreatedBy])
    VALUES (@CustomerNumber, @LegalName, @DBAName, @TaxId, @CustomerTypeCode, @IndustryCode, @PrimaryBrokerId, @CreatedBy);
    SET @CustomerId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_Update]
    @CustomerId INT,
    @LegalName NVARCHAR(300) = NULL,
    @DBAName NVARCHAR(300) = NULL,
    @StatusCode NVARCHAR(20) = NULL,
    @PrimaryBrokerId INT = NULL,
    @ModifiedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Customers]
    SET [LegalName] = ISNULL(@LegalName, [LegalName]),
        [DBAName] = ISNULL(@DBAName, [DBAName]),
        [StatusCode] = ISNULL(@StatusCode, [StatusCode]),
        [PrimaryBrokerId] = ISNULL(@PrimaryBrokerId, [PrimaryBrokerId]),
        [ModifiedBy] = @ModifiedBy,
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [CustomerId] = @CustomerId AND [IsDeleted] = 0;
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_GetById]
    @CustomerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM [dbo].[Customers] WHERE [CustomerId] = @CustomerId AND [IsDeleted] = 0;
    SELECT * FROM [dbo].[CustomerContacts] WHERE [CustomerId] = @CustomerId AND [IsActive] = 1;
    SELECT * FROM [dbo].[CustomerAddresses] WHERE [CustomerId] = @CustomerId;
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_Search]
    @SearchTerm NVARCHAR(200) = NULL,
    @StatusCode NVARCHAR(20) = NULL,
    @CustomerTypeCode NVARCHAR(20) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [CustomerId], [CustomerNumber], [LegalName], [DBAName], [CustomerTypeCode], [StatusCode], [CreatedDate]
    FROM [dbo].[Customers]
    WHERE [IsDeleted] = 0
      AND (@SearchTerm IS NULL OR [LegalName] LIKE N'%' + @SearchTerm + N'%' OR [CustomerNumber] LIKE @SearchTerm + N'%')
      AND (@StatusCode IS NULL OR [StatusCode] = @StatusCode)
      AND (@CustomerTypeCode IS NULL OR [CustomerTypeCode] = @CustomerTypeCode)
    ORDER BY [LegalName]
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_AddContact]
    @CustomerId INT,
    @ContactTypeCode NVARCHAR(20),
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100),
    @Email NVARCHAR(256) = NULL,
    @Phone NVARCHAR(30) = NULL,
    @IsPrimary BIT = 0,
    @ContactId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @IsPrimary = 1
        UPDATE [dbo].[CustomerContacts] SET [IsPrimary] = 0 WHERE [CustomerId] = @CustomerId;

    INSERT INTO [dbo].[CustomerContacts] ([CustomerId], [ContactTypeCode], [FirstName], [LastName], [Email], [Phone], [IsPrimary])
    VALUES (@CustomerId, @ContactTypeCode, @FirstName, @LastName, @Email, @Phone, @IsPrimary);
    SET @ContactId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_AddAddress]
    @CustomerId INT,
    @AddressTypeCode NVARCHAR(20),
    @AddressLine1 NVARCHAR(200),
    @City NVARCHAR(100),
    @StateCode NVARCHAR(2),
    @PostalCode NVARCHAR(20),
    @IsPrimary BIT = 0,
    @AddressId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @IsPrimary = 1
        UPDATE [dbo].[CustomerAddresses] SET [IsPrimary] = 0 WHERE [CustomerId] = @CustomerId;

    INSERT INTO [dbo].[CustomerAddresses] ([CustomerId], [AddressTypeCode], [AddressLine1], [City], [StateCode], [PostalCode], [IsPrimary])
    VALUES (@CustomerId, @AddressTypeCode, @AddressLine1, @City, @StateCode, @PostalCode, @IsPrimary);
    SET @AddressId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_AddNote]
    @CustomerId INT,
    @NoteTypeCode NVARCHAR(20),
    @NoteText NVARCHAR(MAX),
    @IsConfidential BIT = 0,
    @CreatedBy INT = NULL,
    @NoteId BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[CustomerNotes] ([CustomerId], [NoteTypeCode], [NoteText], [IsConfidential], [CreatedBy])
    VALUES (@CustomerId, @NoteTypeCode, @NoteText, @IsConfidential, @CreatedBy);
    SET @NoteId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Customer_SoftDelete]
    @CustomerId INT,
    @ModifiedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Customers]
    SET [IsDeleted] = 1, [StatusCode] = N'Inactive', [ModifiedBy] = @ModifiedBy, [ModifiedDate] = SYSUTCDATETIME()
    WHERE [CustomerId] = @CustomerId;
END;
GO
