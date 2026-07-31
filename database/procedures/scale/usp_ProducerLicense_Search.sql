CREATE OR ALTER PROCEDURE [dbo].[usp_ProducerLicense_Search]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'ProducerLicense' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO