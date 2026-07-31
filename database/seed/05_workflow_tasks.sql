/*
    Apex Commercial Insurance Platform - Workflow / work-queue seed
    Idempotent sample tasks for the Work Queue dashboard.
*/
USE [ApexInsurance];
GO

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.WorkflowTasks', N'U') IS NULL
BEGIN
    RAISERROR(N'dbo.WorkflowTasks is missing. Run Apply-Database.ps1 first.', 16, 1);
    RETURN;
END;

DECLARE @DefId INT = (SELECT TOP 1 WorkflowDefinitionId FROM dbo.WorkflowDefinitions WHERE IsActive = 1 ORDER BY WorkflowDefinitionId);
IF @DefId IS NULL
BEGIN
    INSERT INTO dbo.WorkflowDefinitions (WorkflowCode, WorkflowName, EntityType, Version, IsActive, DefinitionJson)
    VALUES (N'UW_REVIEW', N'Underwriting Review', N'Submission', 1, 1, N'{}');
    SET @DefId = SCOPE_IDENTITY();
END;

DECLARE @UserId INT = (SELECT TOP 1 UserId FROM dbo.Users WHERE IsActive = 1 AND IsDeleted = 0 ORDER BY UserId);
IF @UserId IS NULL SET @UserId = 1;

DECLARE @EntityId INT;
DECLARE @InstanceId INT;
DECLARE @TaskId INT;
DECLARE @i INT = 1;
DECLARE @TaskCode NVARCHAR(50);
DECLARE @TaskName NVARCHAR(200);
DECLARE @Status NVARCHAR(20);
DECLARE @Priority NVARCHAR(10);
DECLARE @DueHours INT;

WHILE @i <= 30
BEGIN
    SET @TaskCode = N'TASK-SEED-' + RIGHT(N'0000' + CAST(@i AS NVARCHAR(4)), 4);

    IF EXISTS (SELECT 1 FROM dbo.WorkflowTasks WHERE TaskCode = @TaskCode)
    BEGIN
        SET @i = @i + 1;
        CONTINUE;
    END;

    SET @EntityId = @i;
    SET @Status = CASE (@i % 4)
        WHEN 0 THEN N'Completed'
        WHEN 1 THEN N'Pending'
        WHEN 2 THEN N'InProgress'
        ELSE N'Assigned' END;
    SET @Priority = CASE (@i % 3)
        WHEN 0 THEN N'High'
        WHEN 1 THEN N'Normal'
        ELSE N'Low' END;
    SET @DueHours = CASE WHEN @i % 5 = 0 THEN -12 WHEN @i % 4 = 0 THEN 4 ELSE (8 + @i) END;
    SET @TaskName = CASE (@i % 5)
        WHEN 0 THEN N'Review submission clearance'
        WHEN 1 THEN N'Approve referral'
        WHEN 2 THEN N'Update claim reserve'
        WHEN 3 THEN N'Broker appointment follow-up'
        ELSE N'SLA escalation check' END;

    INSERT INTO dbo.WorkflowInstances (WorkflowDefinitionId, EntityType, EntityId, StatusCode, StartedDate, StartedBy)
    VALUES (
        @DefId,
        CASE (@i % 3) WHEN 0 THEN N'Claim' WHEN 1 THEN N'Submission' ELSE N'Policy' END,
        @EntityId,
        CASE WHEN @Status = N'Completed' THEN N'Completed' ELSE N'Running' END,
        DATEADD(HOUR, -(@i * 3), SYSUTCDATETIME()),
        @UserId
    );
    SET @InstanceId = SCOPE_IDENTITY();

    INSERT INTO dbo.WorkflowTasks
    (
        WorkflowInstanceId, TaskCode, TaskName, StatusCode, PriorityCode,
        DueDate, CompletedDate, CreatedDate
    )
    VALUES
    (
        @InstanceId,
        @TaskCode,
        @TaskName,
        @Status,
        @Priority,
        DATEADD(HOUR, @DueHours, SYSUTCDATETIME()),
        CASE WHEN @Status = N'Completed' THEN DATEADD(HOUR, -1, SYSUTCDATETIME()) ELSE NULL END,
        DATEADD(HOUR, -(@i * 3), SYSUTCDATETIME())
    );
    SET @TaskId = SCOPE_IDENTITY();

    IF @Status IN (N'Assigned', N'InProgress', N'Completed')
    BEGIN
        INSERT INTO dbo.WorkflowAssignments (WorkflowTaskId, AssignedToUserId, AssignedByUserId, AssignedDate, IsActive)
        VALUES (@TaskId, @UserId, @UserId, SYSUTCDATETIME(), CASE WHEN @Status = N'Completed' THEN 0 ELSE 1 END);
    END;

    SET @i = @i + 1;
END;

DECLARE @Cnt INT;
SELECT @Cnt = COUNT(*) FROM dbo.WorkflowTasks;
PRINT N'Seeded workflow tasks. Current count: ' + CAST(@Cnt AS NVARCHAR(20));
GO
