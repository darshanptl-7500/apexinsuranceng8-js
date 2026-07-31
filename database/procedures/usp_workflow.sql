/*
    Workflow stored procedures
*/
USE [ApexInsurance];
GO

CREATE PROCEDURE [dbo].[usp_Workflow_StartInstance]
    @WorkflowCode NVARCHAR(50),
    @EntityType NVARCHAR(50),
    @EntityId INT,
    @StartedBy INT = NULL,
    @WorkflowInstanceId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @DefId INT;
    SELECT TOP 1 @DefId = [WorkflowDefinitionId]
    FROM [dbo].[WorkflowDefinitions]
    WHERE [WorkflowCode] = @WorkflowCode AND [IsActive] = 1
    ORDER BY [Version] DESC;

    INSERT INTO [dbo].[WorkflowInstances] ([WorkflowDefinitionId], [EntityType], [EntityId], [StatusCode], [StartedBy])
    VALUES (@DefId, @EntityType, @EntityId, N'Active', @StartedBy);
    SET @WorkflowInstanceId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Workflow_CompleteTask]
    @WorkflowTaskId INT,
    @CompletedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[WorkflowTasks]
    SET [StatusCode] = N'Completed', [CompletedDate] = SYSUTCDATETIME()
    WHERE [WorkflowTaskId] = @WorkflowTaskId;

    UPDATE [dbo].[WorkflowAssignments] SET [IsActive] = 0 WHERE [WorkflowTaskId] = @WorkflowTaskId AND [IsActive] = 1;
END;
GO

CREATE PROCEDURE [dbo].[usp_Workflow_AssignTask]
    @WorkflowTaskId INT,
    @AssignedToUserId INT,
    @AssignedByUserId INT = NULL,
    @AssignmentId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE [dbo].[WorkflowAssignments] SET [IsActive] = 0 WHERE [WorkflowTaskId] = @WorkflowTaskId;
    UPDATE [dbo].[WorkflowTasks] SET [StatusCode] = N'Assigned' WHERE [WorkflowTaskId] = @WorkflowTaskId;

    INSERT INTO [dbo].[WorkflowAssignments] ([WorkflowTaskId], [AssignedToUserId], [AssignedByUserId])
    VALUES (@WorkflowTaskId, @AssignedToUserId, @AssignedByUserId);
    SET @AssignmentId = SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE [dbo].[usp_Workflow_Escalate]
    @WorkflowTaskId INT,
    @EscalatedToUserId INT,
    @EscalationLevel INT = 1,
    @Reason NVARCHAR(500) = NULL,
    @EscalationId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO [dbo].[WorkflowEscalations] ([WorkflowTaskId], [EscalationLevel], [EscalatedToUserId], [Reason])
    VALUES (@WorkflowTaskId, @EscalationLevel, @EscalatedToUserId, @Reason);
    SET @EscalationId = SCOPE_IDENTITY();

    DECLARE @AssignmentId INT;
    EXEC [dbo].[usp_Workflow_AssignTask] @WorkflowTaskId, @EscalatedToUserId, NULL, @AssignmentId OUTPUT;
END;
GO

CREATE PROCEDURE [dbo].[usp_Workflow_GetPendingTasks]
    @AssignedToUserId INT = NULL,
    @EntityType NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT wt.*, wi.[EntityType], wi.[EntityId], wa.[AssignedToUserId]
    FROM [dbo].[WorkflowTasks] wt
    INNER JOIN [dbo].[WorkflowInstances] wi ON wi.[WorkflowInstanceId] = wt.[WorkflowInstanceId]
    LEFT JOIN [dbo].[WorkflowAssignments] wa ON wa.[WorkflowTaskId] = wt.[WorkflowTaskId] AND wa.[IsActive] = 1
    WHERE wt.[StatusCode] IN (N'Pending', N'Assigned', N'InProgress')
      AND (@AssignedToUserId IS NULL OR wa.[AssignedToUserId] = @AssignedToUserId)
      AND (@EntityType IS NULL OR wi.[EntityType] = @EntityType)
    ORDER BY wt.[DueDate], wt.[PriorityCode];
END;
GO
