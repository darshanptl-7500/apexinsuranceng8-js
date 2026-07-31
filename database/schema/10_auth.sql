/*
    Authentication & Authorization tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[Users]
(
    [UserId]            INT             IDENTITY(1,1) NOT NULL,
    [Email]             NVARCHAR(256)   NOT NULL,
    [UserName]          NVARCHAR(128)   NOT NULL,
    [PasswordHash]      NVARCHAR(512)   NOT NULL,
    [Salt]              NVARCHAR(128)   NOT NULL,
    [FirstName]         NVARCHAR(100)   NOT NULL,
    [LastName]          NVARCHAR(100)   NOT NULL,
    [DisplayName]       AS (CONCAT([FirstName], N' ', [LastName])),
    [PhoneNumber]       NVARCHAR(30)    NULL,
    [DepartmentCode]    NVARCHAR(20)    NULL,
    [EmployeeId]        NVARCHAR(50)    NULL,
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT (1),
    [IsLocked]          BIT             NOT NULL CONSTRAINT [DF_Users_IsLocked] DEFAULT (0),
    [FailedLoginCount]  INT             NOT NULL CONSTRAINT [DF_Users_FailedLoginCount] DEFAULT (0),
    [LastLoginDate]     DATETIME2(0)    NULL,
    [PasswordChangedDate] DATETIME2(0)  NULL,
    [MustChangePassword] BIT            NOT NULL CONSTRAINT [DF_Users_MustChangePassword] DEFAULT (0),
    [IsDeleted]         BIT             NOT NULL CONSTRAINT [DF_Users_IsDeleted] DEFAULT (0),
    [CreatedBy]         INT             NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Users_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ModifiedBy]        INT             NULL,
    [ModifiedDate]      DATETIME2(0)    NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([UserId]),
    CONSTRAINT [UQ_Users_Email] UNIQUE ([Email]),
    CONSTRAINT [UQ_Users_UserName] UNIQUE ([UserName])
);
GO

CREATE TABLE [dbo].[Roles]
(
    [RoleId]            INT             IDENTITY(1,1) NOT NULL,
    [RoleCode]          NVARCHAR(50)    NOT NULL,
    [RoleName]          NVARCHAR(100)   NOT NULL,
    [Description]       NVARCHAR(500)   NULL,
    [IsSystemRole]      BIT             NOT NULL CONSTRAINT [DF_Roles_IsSystemRole] DEFAULT (0),
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_Roles_IsActive] DEFAULT (1),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Roles_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([RoleId]),
    CONSTRAINT [UQ_Roles_RoleCode] UNIQUE ([RoleCode])
);
GO

CREATE TABLE [dbo].[Permissions]
(
    [PermissionId]      INT             IDENTITY(1,1) NOT NULL,
    [PermissionCode]    NVARCHAR(100)   NOT NULL,
    [PermissionName]    NVARCHAR(200)   NOT NULL,
    [ModuleCode]        NVARCHAR(50)    NOT NULL,
    [Description]       NVARCHAR(500)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_Permissions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Permissions] PRIMARY KEY CLUSTERED ([PermissionId]),
    CONSTRAINT [UQ_Permissions_PermissionCode] UNIQUE ([PermissionCode])
);
GO

CREATE TABLE [dbo].[UserRoles]
(
    [UserRoleId]        INT             IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NOT NULL,
    [RoleId]            INT             NOT NULL,
    [AssignedBy]        INT             NULL,
    [AssignedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_UserRoles_AssignedDate] DEFAULT (SYSUTCDATETIME()),
    [ExpiresDate]       DATETIME2(0)    NULL,
    CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED ([UserRoleId]),
    CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId]),
    CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles]([RoleId]),
    CONSTRAINT [UQ_UserRoles_User_Role] UNIQUE ([UserId], [RoleId])
);
GO

CREATE TABLE [dbo].[RolePermissions]
(
    [RolePermissionId]  INT             IDENTITY(1,1) NOT NULL,
    [RoleId]            INT             NOT NULL,
    [PermissionId]      INT             NOT NULL,
    [GrantedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_RolePermissions_GrantedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_RolePermissions] PRIMARY KEY CLUSTERED ([RolePermissionId]),
    CONSTRAINT [FK_RolePermissions_Roles] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles]([RoleId]),
    CONSTRAINT [FK_RolePermissions_Permissions] FOREIGN KEY ([PermissionId]) REFERENCES [dbo].[Permissions]([PermissionId]),
    CONSTRAINT [UQ_RolePermissions_Role_Permission] UNIQUE ([RoleId], [PermissionId])
);
GO

CREATE TABLE [dbo].[LoginHistory]
(
    [LoginHistoryId]    BIGINT          IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NULL,
    [UserName]          NVARCHAR(128)   NOT NULL,
    [LoginDate]         DATETIME2(0)    NOT NULL CONSTRAINT [DF_LoginHistory_LoginDate] DEFAULT (SYSUTCDATETIME()),
    [IpAddress]         NVARCHAR(45)    NULL,
    [UserAgent]         NVARCHAR(500)   NULL,
    [LoginResult]       NVARCHAR(20)    NOT NULL,
    [FailureReason]     NVARCHAR(200)   NULL,
    CONSTRAINT [PK_LoginHistory] PRIMARY KEY CLUSTERED ([LoginHistoryId]),
    CONSTRAINT [FK_LoginHistory_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId]),
    CONSTRAINT [CK_LoginHistory_LoginResult] CHECK ([LoginResult] IN (N'Success', N'Failed', N'Locked', N'MfaRequired'))
);
GO

CREATE TABLE [dbo].[UserSessions]
(
    [SessionId]         UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_UserSessions_SessionId] DEFAULT (NEWSEQUENTIALID()),
    [UserId]            INT             NOT NULL,
    [SessionToken]      NVARCHAR(512)   NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_UserSessions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ExpiresDate]       DATETIME2(0)    NOT NULL,
    [LastActivityDate]  DATETIME2(0)    NOT NULL CONSTRAINT [DF_UserSessions_LastActivityDate] DEFAULT (SYSUTCDATETIME()),
    [IpAddress]         NVARCHAR(45)    NULL,
    [IsRevoked]         BIT             NOT NULL CONSTRAINT [DF_UserSessions_IsRevoked] DEFAULT (0),
    CONSTRAINT [PK_UserSessions] PRIMARY KEY CLUSTERED ([SessionId]),
    CONSTRAINT [FK_UserSessions_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId])
);
GO

CREATE TABLE [dbo].[PasswordResetTokens]
(
    [TokenId]           INT             IDENTITY(1,1) NOT NULL,
    [UserId]            INT             NOT NULL,
    [ResetToken]        NVARCHAR(256)   NOT NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_PasswordResetTokens_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    [ExpiresDate]       DATETIME2(0)    NOT NULL,
    [UsedDate]          DATETIME2(0)    NULL,
    [IsUsed]            BIT             NOT NULL CONSTRAINT [DF_PasswordResetTokens_IsUsed] DEFAULT (0),
    CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY CLUSTERED ([TokenId]),
    CONSTRAINT [FK_PasswordResetTokens_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId])
);
GO
