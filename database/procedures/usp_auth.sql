/*
    Authentication stored procedures
*/
USE [ApexInsurance];
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_CreateUser]
    @Email NVARCHAR(256),
    @UserName NVARCHAR(128),
    @PasswordHash NVARCHAR(512),
    @Salt NVARCHAR(128),
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100),
    @PhoneNumber NVARCHAR(30) = NULL,
    @CreatedBy INT = NULL,
    @UserId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[Users] ([Email], [UserName], [PasswordHash], [Salt], [FirstName], [LastName], [PhoneNumber], [CreatedBy])
    VALUES (@Email, @UserName, @PasswordHash, @Salt, @FirstName, @LastName, @PhoneNumber, @CreatedBy);
    SET @UserId = SCOPE_IDENTITY();
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_UpdateUser]
    @UserId INT,
    @FirstName NVARCHAR(100) = NULL,
    @LastName NVARCHAR(100) = NULL,
    @PhoneNumber NVARCHAR(30) = NULL,
    @IsActive BIT = NULL,
    @ModifiedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[Users]
    SET [FirstName] = ISNULL(@FirstName, [FirstName]),
        [LastName] = ISNULL(@LastName, [LastName]),
        [PhoneNumber] = ISNULL(@PhoneNumber, [PhoneNumber]),
        [IsActive] = ISNULL(@IsActive, [IsActive]),
        [ModifiedBy] = @ModifiedBy,
        [ModifiedDate] = SYSUTCDATETIME()
    WHERE [UserId] = @UserId AND [IsDeleted] = 0;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_GetUserById]
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [UserId], [Email], [UserName], [FirstName], [LastName], [PhoneNumber],
           [IsActive], [IsLocked], [LastLoginDate], [CreatedDate]
    FROM [dbo].[Users]
    WHERE [UserId] = @UserId AND [IsDeleted] = 0;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_GetUserByEmail]
    @Email NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT [UserId], [Email], [UserName], [PasswordHash], [Salt], [FirstName], [LastName],
           [IsActive], [IsLocked], [FailedLoginCount], [MustChangePassword]
    FROM [dbo].[Users]
    WHERE [Email] = @Email AND [IsDeleted] = 0;
END;
GO

-- RecordLogin must be created before ValidateLogin (ValidateLogin EXECs it)
CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_RecordLogin]
    @UserId INT,
    @UserName NVARCHAR(128),
    @IpAddress NVARCHAR(45) = NULL,
    @LoginResult NVARCHAR(20),
    @FailureReason NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[LoginHistory] ([UserId], [UserName], [IpAddress], [LoginResult], [FailureReason])
    VALUES (@UserId, @UserName, @IpAddress, @LoginResult, @FailureReason);

    IF @LoginResult = N'Failed' AND @UserId IS NOT NULL
        UPDATE [dbo].[Users] SET [FailedLoginCount] = [FailedLoginCount] + 1 WHERE [UserId] = @UserId;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_ValidateLogin]
    @Email NVARCHAR(256),
    @PasswordHash NVARCHAR(512),
    @IpAddress NVARCHAR(45) = NULL,
    @Success BIT OUTPUT,
    @UserId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @UserId = NULL;

    SELECT @UserId = [UserId]
    FROM [dbo].[Users]
    WHERE [Email] = @Email AND [PasswordHash] = @PasswordHash
      AND [IsDeleted] = 0 AND [IsActive] = 1 AND [IsLocked] = 0;

    IF @UserId IS NOT NULL
    BEGIN
        SET @Success = 1;
        UPDATE [dbo].[Users]
        SET [LastLoginDate] = SYSUTCDATETIME(), [FailedLoginCount] = 0
        WHERE [UserId] = @UserId;
        EXEC [dbo].[usp_Auth_RecordLogin] @UserId, @Email, @IpAddress, N'Success', NULL;
    END
    ELSE
        EXEC [dbo].[usp_Auth_RecordLogin] NULL, @Email, @IpAddress, N'Failed', N'Invalid credentials';
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_AssignRole]
    @UserId INT,
    @RoleId INT,
    @AssignedBy INT = NULL,
    @ExpiresDate DATETIME2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = @UserId AND [RoleId] = @RoleId)
        INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId], [AssignedBy], [ExpiresDate])
        VALUES (@UserId, @RoleId, @AssignedBy, @ExpiresDate);
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_RevokeRole]
    @UserId INT,
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM [dbo].[UserRoles] WHERE [UserId] = @UserId AND [RoleId] = @RoleId;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_CreateSession]
    @UserId INT,
    @SessionToken NVARCHAR(512),
    @ExpiresDate DATETIME2(0),
    @IpAddress NVARCHAR(45) = NULL,
    @SessionId UNIQUEIDENTIFIER OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    -- NEWSEQUENTIALID() cannot be assigned to a variable; use NEWID() in procs
    SET @SessionId = NEWID();
    INSERT INTO [dbo].[UserSessions] ([SessionId], [UserId], [SessionToken], [ExpiresDate], [IpAddress])
    VALUES (@SessionId, @UserId, @SessionToken, @ExpiresDate, @IpAddress);
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[usp_Auth_InvalidateSession]
    @SessionId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[UserSessions] SET [IsRevoked] = 1 WHERE [SessionId] = @SessionId;
END;
GO
