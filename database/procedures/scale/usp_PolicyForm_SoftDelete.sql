CREATE OR ALTER PROCEDURE [dbo].[usp_PolicyForm_SoftDelete]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'PolicyForm' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO