CREATE OR ALTER PROCEDURE [dbo].[usp_BindAuthority_SoftDelete]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'BindAuthority' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO