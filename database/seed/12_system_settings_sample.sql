/*
    Extra system settings for Admin → System Configuration demo.
    Idempotent — skips keys that already exist.
*/
USE [ApexInsurance];
GO

IF NOT EXISTS (SELECT 1 FROM app.SystemSettings WHERE SettingKey = N'Document.MaxUploadMb')
BEGIN
    INSERT INTO app.SystemSettings (SettingKey, SettingValue, DataTypeCode, CategoryCode, Description, IsEncrypted)
    VALUES (N'Document.MaxUploadMb', N'25', N'Int', N'Document', N'Maximum document upload size in MB', 0);
END

IF NOT EXISTS (SELECT 1 FROM app.SystemSettings WHERE SettingKey = N'Workflow.SlaWarningHours')
BEGIN
    INSERT INTO app.SystemSettings (SettingKey, SettingValue, DataTypeCode, CategoryCode, Description, IsEncrypted)
    VALUES (N'Workflow.SlaWarningHours', N'48', N'Int', N'Workflow', N'Hours before due date for SLA warning bucket', 0);
END

IF NOT EXISTS (SELECT 1 FROM app.SystemSettings WHERE SettingKey = N'Session.TimeoutMinutes')
BEGIN
    INSERT INTO app.SystemSettings (SettingKey, SettingValue, DataTypeCode, CategoryCode, Description, IsEncrypted)
    VALUES (N'Session.TimeoutMinutes', N'60', N'Int', N'Security', N'Idle session timeout in minutes', 0);
END

IF NOT EXISTS (SELECT 1 FROM app.SystemSettings WHERE SettingKey = N'Integration.OutboundApiKey')
BEGIN
    INSERT INTO app.SystemSettings (SettingKey, SettingValue, DataTypeCode, CategoryCode, Description, IsEncrypted)
    VALUES (N'Integration.OutboundApiKey', N'secret-do-not-edit-in-ui', N'String', N'Integration', N'Outbound integration API key (encrypted)', 1);
END
GO
