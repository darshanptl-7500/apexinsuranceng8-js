CREATE OR ALTER PROCEDURE [dbo].[usp_WriteOff_Upsert]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'WriteOff' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO