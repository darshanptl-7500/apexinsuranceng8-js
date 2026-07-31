-- =============================================
-- Author:      ACIP Generated / Team variance
-- Create date: 20110
-- Description: Validate for workflowAssignments
-- =============================================
CREATE OR ALTER PROCEDURE [dbo].[usp_workflowAssignments_Validate]
    @Id INT = NULL,
    @Search NVARCHAR(200) = NULL,
    @Page INT = 1,
    @PageSize INT = 25,
    @Status NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- TODO: replace stub with real domain logic
    IF @Page < 1 SET @Page = 1;
    IF @PageSize < 1 SET @PageSize = 25;

    SELECT TOP (@PageSize)
        @Id AS Id,
        @Search AS Search,
        @Status AS Status,
        GETUTCDATE() AS GeneratedAt;
END
GO