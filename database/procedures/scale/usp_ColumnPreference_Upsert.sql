CREATE OR ALTER PROCEDURE [dbo].[usp_ColumnPreference_Upsert]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'ColumnPreference' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO