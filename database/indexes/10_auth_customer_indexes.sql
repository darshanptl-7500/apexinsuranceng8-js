/*
    Indexes - Auth & Customers
*/
USE [ApexInsurance];
GO

CREATE NONCLUSTERED INDEX [IX_Users_Email] ON [dbo].[Users]([Email]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Users_Status] ON [dbo].[Users]([IsActive], [IsLocked]) INCLUDE ([Email], [LastName]);
CREATE NONCLUSTERED INDEX [IX_UserRoles_UserId] ON [dbo].[UserRoles]([UserId]) INCLUDE ([RoleId]);
CREATE NONCLUSTERED INDEX [IX_UserRoles_RoleId] ON [dbo].[UserRoles]([RoleId]);
CREATE NONCLUSTERED INDEX [IX_LoginHistory_UserId_Date] ON [dbo].[LoginHistory]([UserId], [LoginDate] DESC);
CREATE NONCLUSTERED INDEX [IX_UserSessions_UserId] ON [dbo].[UserSessions]([UserId], [ExpiresDate]) WHERE [IsRevoked] = 0;

CREATE NONCLUSTERED INDEX [IX_Customers_CustomerNumber] ON [dbo].[Customers]([CustomerNumber]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Customers_StatusCode] ON [dbo].[Customers]([StatusCode], [CreatedDate] DESC) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Customers_LegalName] ON [dbo].[Customers]([LegalName]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Customers_PrimaryBrokerId] ON [dbo].[Customers]([PrimaryBrokerId]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_CustomerContacts_CustomerId] ON [dbo].[CustomerContacts]([CustomerId]) INCLUDE ([Email], [IsPrimary]);
CREATE NONCLUSTERED INDEX [IX_CustomerAddresses_CustomerId] ON [dbo].[CustomerAddresses]([CustomerId], [StateCode]);
CREATE NONCLUSTERED INDEX [IX_CustomerNotes_CustomerId] ON [dbo].[CustomerNotes]([CustomerId], [CreatedDate] DESC);
GO
