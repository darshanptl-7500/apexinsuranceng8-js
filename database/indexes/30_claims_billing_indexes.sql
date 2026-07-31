/*
    Indexes - Claims, Billing, Workflow, Audit
*/
USE [ApexInsurance];
GO

CREATE NONCLUSTERED INDEX [IX_Claims_ClaimNumber] ON [dbo].[Claims]([ClaimNumber]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Claims_PolicyId] ON [dbo].[Claims]([PolicyId]) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Claims_CustomerId_Status] ON [dbo].[Claims]([CustomerId], [ClaimStatusCode]);
CREATE NONCLUSTERED INDEX [IX_Claims_Status_LossDate] ON [dbo].[Claims]([ClaimStatusCode], [LossDate] DESC) WHERE [IsDeleted] = 0;
CREATE NONCLUSTERED INDEX [IX_Claims_AdjusterId] ON [dbo].[Claims]([AdjusterId], [ClaimStatusCode]);
CREATE NONCLUSTERED INDEX [IX_ClaimPayments_ClaimId] ON [dbo].[ClaimPayments]([ClaimId], [PaymentDate]);
CREATE NONCLUSTERED INDEX [IX_ClaimReserves_ClaimId] ON [dbo].[ClaimReserves]([ClaimId], [EffectiveDate] DESC);

CREATE NONCLUSTERED INDEX [IX_Invoices_CustomerId] ON [dbo].[Invoices]([CustomerId], [StatusCode]);
CREATE NONCLUSTERED INDEX [IX_Invoices_PolicyId] ON [dbo].[Invoices]([PolicyId]);
CREATE NONCLUSTERED INDEX [IX_Invoices_Status_DueDate] ON [dbo].[Invoices]([StatusCode], [DueDate]);
CREATE NONCLUSTERED INDEX [IX_Payments_CustomerId] ON [dbo].[Payments]([CustomerId], [PaymentDate] DESC);
CREATE NONCLUSTERED INDEX [IX_PaymentAllocations_InvoiceId] ON [dbo].[PaymentAllocations]([InvoiceId]);
CREATE NONCLUSTERED INDEX [IX_BillingSchedules_PolicyId] ON [dbo].[BillingSchedules]([PolicyId], [DueDate]);

CREATE NONCLUSTERED INDEX [IX_WorkflowTasks_Status_Due] ON [dbo].[WorkflowTasks]([StatusCode], [DueDate]);
CREATE NONCLUSTERED INDEX [IX_WorkflowInstances_Entity] ON [dbo].[WorkflowInstances]([EntityType], [EntityId], [StatusCode]);
CREATE NONCLUSTERED INDEX [IX_WorkflowAssignments_User] ON [dbo].[WorkflowAssignments]([AssignedToUserId], [IsActive]);

CREATE NONCLUSTERED INDEX [IX_AuditLogs_Table_Record] ON [audit].[AuditLogs]([TableName], [RecordId], [ChangedDate] DESC);
CREATE NONCLUSTERED INDEX [IX_ChangeLog_Table_PK] ON [audit].[ChangeLog]([TableName], [PrimaryKeyValue], [ChangedDate] DESC);
CREATE NONCLUSTERED INDEX [IX_Notifications_UserId] ON [dbo].[Notifications]([UserId], [StatusCode], [CreatedDate] DESC);
CREATE NONCLUSTERED INDEX [IX_EmailQueue_Status] ON [dbo].[EmailQueue]([StatusCode], [ScheduledDate]);
GO
