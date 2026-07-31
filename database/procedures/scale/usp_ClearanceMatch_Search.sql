CREATE OR ALTER PROCEDURE [dbo].[usp_ClearanceMatch_Search]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'ClearanceMatch' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO