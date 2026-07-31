/*
    Indexes - Brokers, Products, Policies
*/
USE [ApexInsurance];
GO

CREATE NONCLUSTERED INDEX [IX_Brokers_BrokerCode] ON [dbo].[Brokers]([BrokerCode]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Brokers_StatusCode] ON [dbo].[Brokers]([StatusCode], [CreatedDate] DESC);
CREATE NONCLUSTERED INDEX [IX_BrokerCommissions_BrokerId] ON [dbo].[BrokerCommissions]([BrokerId], [EffectiveDate] DESC);
CREATE NONCLUSTERED INDEX [IX_BrokerTerritories_State] ON [dbo].[BrokerTerritories]([StateCode], [BrokerId]);

CREATE NONCLUSTERED INDEX [IX_Products_ProductCode] ON [dbo].[Products]([ProductCode]) WHERE [IsActive] = 1;
CREATE NONCLUSTERED INDEX [IX_Products_LOB] ON [dbo].[Products]([LineOfBusinessCode], [IsActive]);
CREATE NONCLUSTERED INDEX [IX_Coverages_ProductId] ON [dbo].[Coverages]([ProductId]);

CREATE NONCLUSTERED INDEX [IX_Policies_PolicyNumber] ON [dbo].[Policies]([PolicyNumber]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Policies_CustomerId] ON [dbo].[Policies]([CustomerId], [StatusCode]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Policies_BrokerId] ON [dbo].[Policies]([BrokerId], [StatusCode]);
CREATE NONCLUSTERED INDEX [IX_Policies_Status_Expiration] ON [dbo].[Policies]([StatusCode], [ExpirationDate]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Policies_EffectiveDate] ON [dbo].[Policies]([EffectiveDate], [ExpirationDate]);
CREATE NONCLUSTERED INDEX [IX_Quotes_CustomerId_Status] ON [dbo].[Quotes]([CustomerId], [StatusCode]);
CREATE NONCLUSTERED INDEX [IX_Submissions_Status] ON [dbo].[Submissions]([StatusCode], [ReceivedDate] DESC);
CREATE NONCLUSTERED INDEX [IX_PolicyCoverages_PolicyId] ON [dbo].[PolicyCoverages]([PolicyId]);
CREATE NONCLUSTERED INDEX [IX_UnderwritingReferrals_Status] ON [dbo].[UnderwritingReferrals]([StatusCode], [PriorityCode]);
GO
