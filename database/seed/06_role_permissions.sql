/*
    Apex Commercial Insurance Platform - SPA / module role-permission matrix
    Idempotent: safe to re-run. Aligns PermissionCode values with ui-router data.permission
    and acip-permission attributes in the Angular SPA.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

-- UI / module permissions used by the SPA
INSERT INTO [dbo].[Permissions] ([PermissionCode], [PermissionName], [ModuleCode])
SELECT v.[PermissionCode], v.[PermissionName], v.[ModuleCode]
FROM (VALUES
    (N'dashboard.view', N'Access any role dashboard shell', N'Dashboard'),
    (N'dashboard.executive', N'Executive dashboard', N'Dashboard'),
    (N'dashboard.underwriter', N'Underwriter dashboard', N'Dashboard'),
    (N'dashboard.claims', N'Claims dashboard', N'Dashboard'),
    (N'dashboard.broker', N'Broker dashboard', N'Dashboard'),
    (N'dashboard.workQueue', N'Work queue dashboard', N'Dashboard'),
    (N'customers.view', N'View customers', N'Customer'),
    (N'brokers.view', N'View brokers', N'Broker'),
    (N'policies.view', N'View policies', N'Policy'),
    (N'underwriting.view', N'Underwriting queue', N'Underwriting'),
    (N'claims.view', N'View claims', N'Claim'),
    (N'billing.view', N'View billing', N'Billing'),
    (N'documents.view', N'View documents', N'Document'),
    (N'workflow.view', N'Workflow tasks', N'Workflow'),
    (N'reports.view', N'View reports', N'Report'),
    (N'audit.view', N'View audit log', N'Audit'),
    (N'admin.users', N'Administration', N'Admin')
) AS v([PermissionCode], [PermissionName], [ModuleCode])
WHERE NOT EXISTS (
    SELECT 1 FROM [dbo].[Permissions] p WHERE p.[PermissionCode] = v.[PermissionCode]
);
GO

-- Helper: grant a permission code to a role code (idempotent)
-- ADMIN: all permissions
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'ADMIN'
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- UNDERWRITER
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'UNDERWRITER'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.underwriter', N'dashboard.workQueue',
      N'customers.view', N'brokers.view', N'policies.view', N'underwriting.view',
      N'documents.view', N'workflow.view', N'reports.view',
      N'POLICY_READ', N'POLICY_WRITE', N'CUSTOMER_READ', N'CUSTOMER_WRITE', N'REPORT_VIEW'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- ADJUSTER (claims)
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'ADJUSTER'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.claims', N'dashboard.workQueue',
      N'customers.view', N'policies.view', N'claims.view',
      N'documents.view', N'workflow.view', N'reports.view',
      N'CLAIM_READ', N'CLAIM_WRITE', N'CUSTOMER_READ', N'POLICY_READ', N'REPORT_VIEW'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- BILLING
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'BILLING'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.workQueue',
      N'customers.view', N'policies.view', N'billing.view',
      N'documents.view', N'reports.view',
      N'BILLING_READ', N'BILLING_WRITE', N'CUSTOMER_READ', N'POLICY_READ', N'REPORT_VIEW'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- CSR
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'CSR'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.workQueue',
      N'customers.view', N'brokers.view', N'policies.view', N'claims.view',
      N'documents.view', N'workflow.view',
      N'CUSTOMER_READ', N'CUSTOMER_WRITE', N'POLICY_READ', N'CLAIM_READ'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- BROKER_USER
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'BROKER_USER'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.broker',
      N'customers.view', N'brokers.view', N'policies.view',
      N'documents.view', N'reports.view',
      N'POLICY_READ', N'CUSTOMER_READ', N'REPORT_VIEW'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- READONLY
INSERT INTO [dbo].[RolePermissions] ([RoleId], [PermissionId])
SELECT r.[RoleId], p.[PermissionId]
FROM [dbo].[Roles] r
CROSS JOIN [dbo].[Permissions] p
WHERE r.[RoleCode] = N'READONLY'
  AND p.[PermissionCode] IN (
      N'dashboard.view', N'dashboard.executive',
      N'customers.view', N'brokers.view', N'policies.view', N'claims.view', N'billing.view',
      N'documents.view', N'reports.view',
      N'POLICY_READ', N'CLAIM_READ', N'CUSTOMER_READ', N'BILLING_READ', N'REPORT_VIEW'
  )
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[RolePermissions] rp
      WHERE rp.[RoleId] = r.[RoleId] AND rp.[PermissionId] = p.[PermissionId]
  );
GO

-- Demo broker portal user (dedicated persona)
DECLARE @BrokerRoleId INT = (SELECT [RoleId] FROM [dbo].[Roles] WHERE [RoleCode] = N'BROKER_USER');
DECLARE @DefaultHash NVARCHAR(512) = N'$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION';
DECLARE @DefaultSalt NVARCHAR(128) = N'apex_salt_placeholder';
DECLARE @BrokerUserId INT;

IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'broker.portal@apexinsurance.local')
BEGIN
    INSERT INTO [dbo].[Users] ([Email], [UserName], [PasswordHash], [Salt], [FirstName], [LastName], [DepartmentCode], [EmployeeId], [IsActive])
    VALUES (N'broker.portal@apexinsurance.local', N'broker.portal@apexinsurance.local', @DefaultHash, @DefaultSalt, N'Broker', N'Portal', N'Broker', N'EMP9001', 1);
END

SELECT @BrokerUserId = [UserId] FROM [dbo].[Users] WHERE [Email] = N'broker.portal@apexinsurance.local';

IF @BrokerUserId IS NOT NULL AND @BrokerRoleId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = @BrokerUserId AND [RoleId] = @BrokerRoleId)
BEGIN
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId], [AssignedBy])
    VALUES (@BrokerUserId, @BrokerRoleId, NULL);
END

PRINT N'Role-permission matrix applied (SPA module permissions + demo broker user).';
GO
