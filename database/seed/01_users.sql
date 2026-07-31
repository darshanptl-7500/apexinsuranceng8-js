/*
    Apex Commercial Insurance Platform - Sample Users (~50)
    Default password hash represents placeholder; replace in production.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

DECLARE @DefaultHash NVARCHAR(512) = N'$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION';
DECLARE @DefaultSalt NVARCHAR(128) = N'apex_salt_placeholder';

-- Departments and roles lookup
DECLARE @AdminRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'ADMIN');
DECLARE @UwRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'UNDERWRITER');
DECLARE @AdjRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'ADJUSTER');
DECLARE @BillingRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'BILLING');
DECLARE @CsrRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'CSR');

DECLARE @i INT = 1;
DECLARE @UserId INT;
DECLARE @RoleId INT;
DECLARE @Dept NVARCHAR(20);
DECLARE @FirstName NVARCHAR(100);
DECLARE @LastName NVARCHAR(100);
DECLARE @Email NVARCHAR(256);

WHILE @i <= 50
BEGIN
    SET @FirstName = CASE (@i % 10)
        WHEN 0 THEN N'James' WHEN 1 THEN N'Mary' WHEN 2 THEN N'Robert' WHEN 3 THEN N'Patricia'
        WHEN 4 THEN N'John' WHEN 5 THEN N'Jennifer' WHEN 6 THEN N'Michael' WHEN 7 THEN N'Linda'
        WHEN 8 THEN N'David' ELSE N'Elizabeth' END;
    SET @LastName = CASE (@i % 8)
        WHEN 0 THEN N'Smith' WHEN 1 THEN N'Johnson' WHEN 2 THEN N'Williams' WHEN 3 THEN N'Brown'
        WHEN 4 THEN N'Jones' WHEN 5 THEN N'Garcia' WHEN 6 THEN N'Miller' ELSE N'Davis' END;
    SET @Email = LOWER(@FirstName) + N'.' + LOWER(@LastName) + CAST(@i AS NVARCHAR(3)) + N'@apexinsurance.local';

    -- Idempotent: skip if this seed user already exists (partial prior run)
    IF EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = @Email)
    BEGIN
        SET @i = @i + 1;
        CONTINUE;
    END;

    SET @Dept = CASE
        WHEN @i <= 3 THEN N'IT'
        WHEN @i <= 15 THEN N'Underwriting'
        WHEN @i <= 30 THEN N'Claims'
        WHEN @i <= 40 THEN N'Billing'
        ELSE N'CustomerService' END;

    INSERT INTO [dbo].[Users] ([Email], [UserName], [PasswordHash], [Salt], [FirstName], [LastName], [DepartmentCode], [EmployeeId], [IsActive])
    VALUES (@Email, @Email, @DefaultHash, @DefaultSalt, @FirstName, @LastName, @Dept, N'EMP' + RIGHT(N'0000' + CAST(@i AS NVARCHAR(4)), 4), 1);
    SET @UserId = SCOPE_IDENTITY();

    SET @RoleId = CASE @Dept
        WHEN N'IT' THEN @AdminRoleId
        WHEN N'Underwriting' THEN @UwRoleId
        WHEN N'Claims' THEN @AdjRoleId
        WHEN N'Billing' THEN @BillingRoleId
        ELSE @CsrRoleId END;

    IF NOT EXISTS (
        SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = @UserId AND [RoleId] = @RoleId
    )
        INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId], [AssignedBy])
        VALUES (@UserId, @RoleId, NULL);

    -- Senior staff get secondary Admin role (skip if already Admin from primary dept)
    IF @i IN (2, 10, 20)
       AND @RoleId <> @AdminRoleId
       AND @AdminRoleId IS NOT NULL
       AND NOT EXISTS (
           SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = @UserId AND [RoleId] = @AdminRoleId
       )
        INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId], [AssignedBy])
        VALUES (@UserId, @AdminRoleId, NULL);

    SET @i = @i + 1;
END;

PRINT N'Created 50 sample users with role assignments.';
GO
