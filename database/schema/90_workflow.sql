/*
    Workflow engine tables
*/
USE [ApexInsurance];
GO

CREATE TABLE [dbo].[WorkflowDefinitions]
(
    [WorkflowDefinitionId] INT          IDENTITY(1,1) NOT NULL,
    [WorkflowCode]      NVARCHAR(50)    NOT NULL,
    [WorkflowName]      NVARCHAR(200)   NOT NULL,
    [EntityType]        NVARCHAR(50)    NOT NULL,
    [Version]           INT             NOT NULL CONSTRAINT [DF_WorkflowDefinitions_Version] DEFAULT (1),
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_WorkflowDefinitions_IsActive] DEFAULT (1),
    [DefinitionJson]    NVARCHAR(MAX)   NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_WorkflowDefinitions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_WorkflowDefinitions] PRIMARY KEY CLUSTERED ([WorkflowDefinitionId]),
    CONSTRAINT [UQ_WorkflowDefinitions_Code_Version] UNIQUE ([WorkflowCode], [Version])
);
GO

CREATE TABLE [dbo].[WorkflowInstances]
(
    [WorkflowInstanceId] INT            IDENTITY(1,1) NOT NULL,
    [WorkflowDefinitionId] INT          NOT NULL,
    [EntityType]        NVARCHAR(50)    NOT NULL,
    [EntityId]          INT             NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [StartedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_WorkflowInstances_StartedDate] DEFAULT (SYSUTCDATETIME()),
    [CompletedDate]     DATETIME2(0)    NULL,
    [StartedBy]         INT             NULL,
    CONSTRAINT [PK_WorkflowInstances] PRIMARY KEY CLUSTERED ([WorkflowInstanceId]),
    CONSTRAINT [FK_WorkflowInstances_Definitions] FOREIGN KEY ([WorkflowDefinitionId]) REFERENCES [dbo].[WorkflowDefinitions]([WorkflowDefinitionId])
);
GO

CREATE TABLE [dbo].[WorkflowTasks]
(
    [WorkflowTaskId]    INT             IDENTITY(1,1) NOT NULL,
    [WorkflowInstanceId] INT            NOT NULL,
    [TaskCode]          NVARCHAR(50)    NOT NULL,
    [TaskName]          NVARCHAR(200)   NOT NULL,
    [StatusCode]        NVARCHAR(20)    NOT NULL,
    [PriorityCode]      NVARCHAR(10)    NOT NULL CONSTRAINT [DF_WorkflowTasks_PriorityCode] DEFAULT (N'Normal'),
    [DueDate]           DATETIME2(0)    NULL,
    [CompletedDate]     DATETIME2(0)    NULL,
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_WorkflowTasks_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_WorkflowTasks] PRIMARY KEY CLUSTERED ([WorkflowTaskId]),
    CONSTRAINT [FK_WorkflowTasks_Instances] FOREIGN KEY ([WorkflowInstanceId]) REFERENCES [dbo].[WorkflowInstances]([WorkflowInstanceId])
);
GO

CREATE TABLE [dbo].[WorkflowAssignments]
(
    [AssignmentId]      INT             IDENTITY(1,1) NOT NULL,
    [WorkflowTaskId]    INT             NOT NULL,
    [AssignedToUserId]  INT             NOT NULL,
    [AssignedByUserId]  INT             NULL,
    [AssignedDate]      DATETIME2(0)    NOT NULL CONSTRAINT [DF_WorkflowAssignments_AssignedDate] DEFAULT (SYSUTCDATETIME()),
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_WorkflowAssignments_IsActive] DEFAULT (1),
    CONSTRAINT [PK_WorkflowAssignments] PRIMARY KEY CLUSTERED ([AssignmentId]),
    CONSTRAINT [FK_WorkflowAssignments_Tasks] FOREIGN KEY ([WorkflowTaskId]) REFERENCES [dbo].[WorkflowTasks]([WorkflowTaskId]),
    CONSTRAINT [FK_WorkflowAssignments_AssignedTo] FOREIGN KEY ([AssignedToUserId]) REFERENCES [dbo].[Users]([UserId])
);
GO

CREATE TABLE [dbo].[WorkflowEscalations]
(
    [EscalationId]      INT             IDENTITY(1,1) NOT NULL,
    [WorkflowTaskId]    INT             NOT NULL,
    [EscalationLevel]   INT             NOT NULL,
    [EscalatedToUserId] INT             NOT NULL,
    [EscalationDate]    DATETIME2(0)    NOT NULL CONSTRAINT [DF_WorkflowEscalations_EscalationDate] DEFAULT (SYSUTCDATETIME()),
    [Reason]            NVARCHAR(500)   NULL,
    CONSTRAINT [PK_WorkflowEscalations] PRIMARY KEY CLUSTERED ([EscalationId]),
    CONSTRAINT [FK_WorkflowEscalations_Tasks] FOREIGN KEY ([WorkflowTaskId]) REFERENCES [dbo].[WorkflowTasks]([WorkflowTaskId]),
    CONSTRAINT [FK_WorkflowEscalations_Users] FOREIGN KEY ([EscalatedToUserId]) REFERENCES [dbo].[Users]([UserId])
);
GO

CREATE TABLE [dbo].[SlaDefinitions]
(
    [SlaDefinitionId]   INT             IDENTITY(1,1) NOT NULL,
    [SlaCode]           NVARCHAR(50)    NOT NULL,
    [SlaName]           NVARCHAR(200)   NOT NULL,
    [EntityType]        NVARCHAR(50)    NOT NULL,
    [TargetHours]       INT             NOT NULL,
    [WarningHours]      INT             NULL,
    [IsActive]          BIT             NOT NULL CONSTRAINT [DF_SlaDefinitions_IsActive] DEFAULT (1),
    [CreatedDate]       DATETIME2(0)    NOT NULL CONSTRAINT [DF_SlaDefinitions_CreatedDate] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SlaDefinitions] PRIMARY KEY CLUSTERED ([SlaDefinitionId]),
    CONSTRAINT [UQ_SlaDefinitions_SlaCode] UNIQUE ([SlaCode])
);
GO
