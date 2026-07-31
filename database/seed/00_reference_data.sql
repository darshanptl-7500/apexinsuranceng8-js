/*
    Apex Commercial Insurance Platform - Reference Data Seed
    Idempotent: safe to re-run after a partial seed.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

-- Roles
INSERT INTO [dbo].[Roles] ([RoleCode], [RoleName], [Description], [IsSystemRole])
SELECT v.[RoleCode], v.[RoleName], v.[Description], v.[IsSystemRole]
FROM (VALUES
    (N'ADMIN', N'System Administrator', N'Full system access', 1),
    (N'UNDERWRITER', N'Underwriter', N'Underwriting and policy issuance', 1),
    (N'ADJUSTER', N'Claims Adjuster', N'Claims handling', 1),
    (N'BROKER_USER', N'Broker Portal User', N'Broker self-service', 1),
    (N'BILLING', N'Billing Clerk', N'Invoicing and payments', 1),
    (N'CSR', N'Customer Service Rep', N'Customer support', 1),
    (N'READONLY', N'Read Only', N'View-only access', 1)
) AS v([RoleCode], [RoleName], [Description], [IsSystemRole])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Roles] r WHERE r.[RoleCode] = v.[RoleCode]);
GO

-- Permissions
INSERT INTO [dbo].[Permissions] ([PermissionCode], [PermissionName], [ModuleCode])
SELECT v.[PermissionCode], v.[PermissionName], v.[ModuleCode]
FROM (VALUES
    (N'POLICY_READ', N'View Policies', N'Policy'),
    (N'POLICY_WRITE', N'Create/Edit Policies', N'Policy'),
    (N'CLAIM_READ', N'View Claims', N'Claim'),
    (N'CLAIM_WRITE', N'Create/Edit Claims', N'Claim'),
    (N'CUSTOMER_READ', N'View Customers', N'Customer'),
    (N'CUSTOMER_WRITE', N'Create/Edit Customers', N'Customer'),
    (N'BILLING_READ', N'View Billing', N'Billing'),
    (N'BILLING_WRITE', N'Process Billing', N'Billing'),
    (N'ADMIN_USERS', N'Manage Users', N'Admin'),
    (N'REPORT_VIEW', N'View Reports', N'Report')
) AS v([PermissionCode], [PermissionName], [ModuleCode])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Permissions] p WHERE p.[PermissionCode] = v.[PermissionCode]);
GO

-- Role-Permission mappings (ADMIN gets all)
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

-- Reference data categories
INSERT INTO [ref].[ReferenceData] ([CategoryCode], [CategoryName], [IsSystemManaged])
SELECT v.[CategoryCode], v.[CategoryName], v.[IsSystemManaged]
FROM (VALUES
    (N'POLICY_STATUS', N'Policy Status Codes', 1),
    (N'CLAIM_STATUS', N'Claim Status Codes', 1),
    (N'COUNTRY', N'Countries', 1),
    (N'STATE', N'US States', 1),
    (N'COVERAGE_TYPE', N'Coverage Types', 1),
    (N'LINE_OF_BUSINESS', N'Lines of Business', 1),
    (N'CUSTOMER_TYPE', N'Customer Types', 1)
) AS v([CategoryCode], [CategoryName], [IsSystemManaged])
WHERE NOT EXISTS (SELECT 1 FROM [ref].[ReferenceData] rd WHERE rd.[CategoryCode] = v.[CategoryCode]);
GO

DECLARE @PolicyStatusId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'POLICY_STATUS');
DECLARE @ClaimStatusId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'CLAIM_STATUS');
DECLARE @CountryId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'COUNTRY');
DECLARE @StateId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'STATE');
DECLARE @CoverageTypeId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'COVERAGE_TYPE');
DECLARE @LobId INT = (SELECT [ReferenceDataId] FROM [ref].[ReferenceData] WHERE [CategoryCode] = N'LINE_OF_BUSINESS');

INSERT INTO [ref].[ReferenceDataItems] ([ReferenceDataId], [ItemCode], [ItemName], [SortOrder])
SELECT v.[ReferenceDataId], v.[ItemCode], v.[ItemName], v.[SortOrder]
FROM (VALUES
    (@PolicyStatusId, N'Active', N'Active', 1),
    (@PolicyStatusId, N'Pending', N'Pending', 2),
    (@PolicyStatusId, N'Cancelled', N'Cancelled', 3),
    (@PolicyStatusId, N'Expired', N'Expired', 4),
    (@PolicyStatusId, N'InForce', N'In Force', 5),
    (@ClaimStatusId, N'Open', N'Open', 1),
    (@ClaimStatusId, N'Closed', N'Closed', 2),
    (@ClaimStatusId, N'Denied', N'Denied', 3),
    (@ClaimStatusId, N'Litigation', N'In Litigation', 4),
    (@CountryId, N'USA', N'United States', 1),
    (@CountryId, N'CAN', N'Canada', 2),
    (@CoverageTypeId, N'GL', N'General Liability', 1),
    (@CoverageTypeId, N'PROP', N'Property', 2),
    (@CoverageTypeId, N'WC', N'Workers Compensation', 3),
    (@CoverageTypeId, N'AUTO', N'Commercial Auto', 4),
    (@CoverageTypeId, N'UMB', N'Umbrella', 5),
    (@LobId, N'CGL', N'Commercial General Liability', 1),
    (@LobId, N'CP', N'Commercial Property', 2),
    (@LobId, N'WC', N'Workers Comp', 3),
    (@LobId, N'CA', N'Commercial Auto', 4),
    (@StateId, N'CA', N'California', 1),
    (@StateId, N'NY', N'New York', 2),
    (@StateId, N'TX', N'Texas', 3),
    (@StateId, N'FL', N'Florida', 4),
    (@StateId, N'IL', N'Illinois', 5),
    (@StateId, N'PA', N'Pennsylvania', 6),
    (@StateId, N'OH', N'Ohio', 7),
    (@StateId, N'GA', N'Georgia', 8),
    (@StateId, N'NC', N'North Carolina', 9),
    (@StateId, N'MI', N'Michigan', 10)
) AS v([ReferenceDataId], [ItemCode], [ItemName], [SortOrder])
WHERE v.[ReferenceDataId] IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM [ref].[ReferenceDataItems] i
      WHERE i.[ReferenceDataId] = v.[ReferenceDataId] AND i.[ItemCode] = v.[ItemCode]
  );
GO

-- Products
INSERT INTO [dbo].[Products] ([ProductCode], [ProductName], [LineOfBusinessCode], [ProductTypeCode], [Description], [EffectiveDate])
SELECT v.[ProductCode], v.[ProductName], v.[LineOfBusinessCode], v.[ProductTypeCode], v.[Description], v.[EffectiveDate]
FROM (VALUES
    (N'CGL-STD', N'Commercial General Liability - Standard', N'CGL', N'Standard', N'Standard CGL coverage for commercial risks', CAST('2020-01-01' AS DATE)),
    (N'CP-STD', N'Commercial Property - Standard', N'CP', N'Standard', N'Building and contents property coverage', CAST('2020-01-01' AS DATE)),
    (N'WC-STD', N'Workers Compensation - Standard', N'WC', N'Standard', N'Statutory workers compensation', CAST('2020-01-01' AS DATE)),
    (N'CA-STD', N'Commercial Auto - Standard', N'CA', N'Standard', N'Fleet and vehicle liability', CAST('2020-01-01' AS DATE)),
    (N'UMB-1M', N'Commercial Umbrella - 1M', N'CGL', N'Umbrella', N'Excess liability umbrella', CAST('2020-01-01' AS DATE)),
    (N'CGL-PREF', N'CGL Preferred', N'CGL', N'Preferred', N'Enhanced CGL with higher limits', CAST('2021-01-01' AS DATE)),
    (N'CP-BROAD', N'Commercial Property Broad Form', N'CP', N'Broad', N'Broad form property with business income', CAST('2021-01-01' AS DATE))
) AS v([ProductCode], [ProductName], [LineOfBusinessCode], [ProductTypeCode], [Description], [EffectiveDate])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Products] p WHERE p.[ProductCode] = v.[ProductCode]);
GO

DECLARE @CglId INT = (SELECT [ProductId] FROM [dbo].[Products] WHERE [ProductCode] = N'CGL-STD');

IF @CglId IS NOT NULL AND NOT EXISTS (
    SELECT 1 FROM [dbo].[ProductVersions] WHERE [ProductId] = @CglId AND [VersionNumber] = N'2024.1'
)
    INSERT INTO [dbo].[ProductVersions] ([ProductId], [VersionNumber], [VersionName], [EffectiveDate], [StatusCode])
    VALUES (@CglId, N'2024.1', N'CGL 2024 Rate Revision', '2024-01-01', N'Active');

INSERT INTO [dbo].[Coverages] ([ProductId], [CoverageCode], [CoverageName], [CoverageTypeCode], [IsMandatory], [SortOrder])
SELECT @CglId, v.[CoverageCode], v.[CoverageName], v.[CoverageTypeCode], v.[IsMandatory], v.[SortOrder]
FROM (VALUES
    (N'BI', N'Bodily Injury', N'GL', 1, 1),
    (N'PD', N'Property Damage', N'GL', 1, 2),
    (N'MED', N'Medical Payments', N'GL', 0, 3)
) AS v([CoverageCode], [CoverageName], [CoverageTypeCode], [IsMandatory], [SortOrder])
WHERE @CglId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[Coverages] c
      WHERE c.[ProductId] = @CglId AND c.[CoverageCode] = v.[CoverageCode]
  );

IF @CglId IS NOT NULL AND NOT EXISTS (
    SELECT 1 FROM [dbo].[CoverageLimits] cl
    INNER JOIN [dbo].[Coverages] c ON c.[CoverageId] = cl.[CoverageId]
    WHERE c.[ProductId] = @CglId AND c.[CoverageCode] = N'BI'
)
    INSERT INTO [dbo].[CoverageLimits] ([CoverageId], [LimitTypeCode], [LimitAmount], [IsDefault])
    SELECT [CoverageId], N'PerOccurrence', 1000000.00, 1
    FROM [dbo].[Coverages] WHERE [ProductId] = @CglId AND [CoverageCode] = N'BI';

IF @CglId IS NOT NULL AND NOT EXISTS (
    SELECT 1 FROM [dbo].[Deductibles] d
    INNER JOIN [dbo].[Coverages] c ON c.[CoverageId] = d.[CoverageId]
    WHERE c.[ProductId] = @CglId
)
    INSERT INTO [dbo].[Deductibles] ([CoverageId], [DeductibleTypeCode], [DeductibleAmount], [IsDefault])
    SELECT [CoverageId], N'PerClaim', 1000.00, 1 FROM [dbo].[Coverages] WHERE [ProductId] = @CglId;

INSERT INTO [dbo].[EndorsementTypes] ([ProductId], [EndorsementCode], [EndorsementName], [PremiumImpactCode])
SELECT @CglId, v.[EndorsementCode], v.[EndorsementName], v.[PremiumImpactCode]
FROM (VALUES
    (N'ADD-INS', N'Additional Insured', N'Charge'),
    (N'WAIVER', N'Waiver of Subrogation', N'Charge')
) AS v([EndorsementCode], [EndorsementName], [PremiumImpactCode])
WHERE @CglId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1 FROM [dbo].[EndorsementTypes] e
      WHERE e.[ProductId] = @CglId AND e.[EndorsementCode] = v.[EndorsementCode]
  );

INSERT INTO [dbo].[WorkflowDefinitions] ([WorkflowCode], [WorkflowName], [EntityType], [DefinitionJson])
SELECT v.[WorkflowCode], v.[WorkflowName], v.[EntityType], v.[DefinitionJson]
FROM (VALUES
    (N'UW_REVIEW', N'Underwriting Review', N'Submission', N'{"steps":["intake","review","approve"]}'),
    (N'CLAIM_FNOL', N'FNOL Processing', N'Claim', N'{"steps":["intake","assign","investigate"]}'),
    (N'INVOICE_APPROVAL', N'Invoice Approval', N'Invoice', N'{"steps":["draft","approve","post"]}')
) AS v([WorkflowCode], [WorkflowName], [EntityType], [DefinitionJson])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[WorkflowDefinitions] w WHERE w.[WorkflowCode] = v.[WorkflowCode]);

INSERT INTO [app].[FeatureFlags] ([FlagKey], [FlagName], [IsEnabled], [Description])
SELECT v.[FlagKey], v.[FlagName], v.[IsEnabled], v.[Description]
FROM (VALUES
    (N'NEW_RATING_ENGINE', N'New Rating Engine', 0, N'Enable v2 rating engine'),
    (N'BROKER_PORTAL_V2', N'Broker Portal V2', 1, N'New broker portal UI'),
    (N'CLAIMS_AUTO_RESERVE', N'Auto Reserve on FNOL', 1, N'Automatically set initial reserves')
) AS v([FlagKey], [FlagName], [IsEnabled], [Description])
WHERE NOT EXISTS (SELECT 1 FROM [app].[FeatureFlags] f WHERE f.[FlagKey] = v.[FlagKey]);

INSERT INTO [app].[SystemSettings] ([SettingKey], [SettingValue], [DataTypeCode], [CategoryCode], [Description])
SELECT v.[SettingKey], v.[SettingValue], v.[DataTypeCode], v.[CategoryCode], v.[Description]
FROM (VALUES
    (N'Company.Name', N'Apex Commercial Insurance', N'String', N'General', N'Company display name'),
    (N'Policy.NumberPrefix', N'POL', N'String', N'Policy', N'Policy number prefix'),
    (N'Billing.DefaultTermsDays', N'30', N'Int', N'Billing', N'Default invoice payment terms')
) AS v([SettingKey], [SettingValue], [DataTypeCode], [CategoryCode], [Description])
WHERE NOT EXISTS (SELECT 1 FROM [app].[SystemSettings] s WHERE s.[SettingKey] = v.[SettingKey]);

PRINT N'Reference data seed completed.';
GO
