CREATE OR ALTER PROCEDURE [dbo].[usp_CommissionRule_SoftDelete]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'CommissionRule' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO