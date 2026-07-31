CREATE OR ALTER PROCEDURE [dbo].[usp_MedicalBillLine_Get]
  @Id INT = NULL,
  @Search NVARCHAR(200) = NULL
AS
BEGIN
  SET NOCOUNT ON;
  SELECT @Id AS Id, @Search AS Search, 'MedicalBillLine' AS ResourceName, GETUTCDATE() AS RanAt;
END
GO