CREATE OR ALTER PROCEDURE [dbo].[usp_WebhookSubscription_Search]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'WebhookSubscription' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO