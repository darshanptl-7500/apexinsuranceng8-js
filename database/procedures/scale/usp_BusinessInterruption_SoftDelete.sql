CREATE OR ALTER PROCEDURE [dbo].[usp_BusinessInterruption_SoftDelete]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'BusinessInterruption' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO