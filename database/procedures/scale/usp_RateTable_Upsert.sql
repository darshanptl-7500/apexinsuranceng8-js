CREATE OR ALTER PROCEDURE [dbo].[usp_RateTable_Upsert]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'RateTable' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO