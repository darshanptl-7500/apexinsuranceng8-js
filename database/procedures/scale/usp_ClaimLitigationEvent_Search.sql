CREATE OR ALTER PROCEDURE [dbo].[usp_ClaimLitigationEvent_Search]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'ClaimLitigationEvent' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO