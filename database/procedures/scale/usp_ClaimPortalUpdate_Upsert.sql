CREATE OR ALTER PROCEDURE [dbo].[usp_ClaimPortalUpdate_Upsert]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'ClaimPortalUpdate' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO