using System;
using System.Collections.Generic;
using System.Net;
using Apex.Api.Controllers;
using Apex.Business.DTOs;
using Apex.Business.Services;
using Apex.Business.Services.Generated;
using Apex.Common.DTOs;
using Apex.Common.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class RemainingControllersCoverageTests
    {
        [TestMethod]
        public void BrokersController_GetById_PropagatesFailure()
        {
            var c = ApiTestHelpers.WireController(new BrokersController(new StubBroker
            {
                ById = Result<BrokerDto>.Fail("Broker not found.")
            }));
            Assert.AreEqual(HttpStatusCode.BadRequest, ApiTestHelpers.Execute(c.GetById(Guid.NewGuid())).StatusCode);
        }

        [TestMethod]
        public void BrokersController_GetAll_ReturnsOk()
        {
            var c = ApiTestHelpers.WireController(new BrokersController(new StubBroker
            {
                All = Result<PagedResultDto<BrokerDto>>.Ok(new PagedResultDto<BrokerDto>
                {
                    Items = new List<BrokerDto>(),
                    TotalCount = 0,
                    PageNumber = 1,
                    PageSize = 25
                })
            }));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetAll()).StatusCode);
        }

        [TestMethod]
        public void InvoicesController_GetById_PropagatesFailure()
        {
            var c = ApiTestHelpers.WireController(new InvoicesController(new StubBilling
            {
                InvoiceById = Result<InvoiceDto>.Fail("Invoice not found.")
            }));
            Assert.AreEqual(HttpStatusCode.BadRequest, ApiTestHelpers.Execute(c.GetById(Guid.NewGuid())).StatusCode);
        }

        [TestMethod]
        public void PaymentsController_ProcessPayment_PropagatesOk()
        {
            var c = ApiTestHelpers.WireController(new PaymentsController(new StubBilling
            {
                Payment = Result<PaymentDto>.Ok(new PaymentDto { Amount = 10m })
            }));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.ProcessPayment(new PaymentDto())).StatusCode);
        }

        [TestMethod]
        public void RefundsController_ProcessRefund_PropagatesFailure()
        {
            var c = ApiTestHelpers.WireController(new RefundsController(new StubBilling
            {
                Refund = Result<RefundDto>.Fail("Refund failed.")
            }));
            Assert.AreEqual(HttpStatusCode.BadRequest, ApiTestHelpers.Execute(c.ProcessRefund(new RefundDto())).StatusCode);
        }

        [TestMethod]
        public void QuotesController_GetById_PropagatesOk()
        {
            var id = Guid.NewGuid();
            var c = ApiTestHelpers.WireController(new QuotesController(new StubQuote
            {
                ById = Result<QuoteDto>.Ok(new QuoteDto { Id = id, QuoteNumber = "Q1" })
            }));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetById(id)).StatusCode);
        }

        [TestMethod]
        public void SubmissionsController_GetById_PropagatesOk()
        {
            var id = Guid.NewGuid();
            var c = ApiTestHelpers.WireController(new SubmissionsController(new StubSubmission
            {
                ById = Result<SubmissionDto>.Ok(new SubmissionDto { Id = id })
            }));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetById(id)).StatusCode);
        }

        [TestMethod]
        public void UsersController_GetById_AndCreateValidation()
        {
            var c = ApiTestHelpers.WireController(new UsersController(new UsersService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetById(2)).StatusCode);
            ApiTestHelpers.AssertBadRequestMessage(c.Create(null), "User payload required.");
        }

        [TestMethod]
        public void DocumentsController_GetById_UsesGeneratedService()
        {
            var c = ApiTestHelpers.WireController(new DocumentsController(new DocumentsService(), new OcrJobsService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetById(5)).StatusCode);
            Assert.AreEqual(HttpStatusCode.BadRequest, ApiTestHelpers.Execute(c.GetById(0)).StatusCode);
        }

        [TestMethod]
        public void RolesController_GetById_Ok()
        {
            var c = ApiTestHelpers.WireController(new RolesController(new RolesService(), new PermissionsService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetById(1)).StatusCode);
        }

        [TestMethod]
        public void NotificationsController_MarkRead_Ok()
        {
            var c = ApiTestHelpers.WireController(new NotificationsController(
                new NotificationsService(), new TemplatesService(), new EmailQueueService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.MarkRead(9)).StatusCode);
        }

        [TestMethod]
        public void WorkflowController_GetTask_Ok()
        {
            var c = ApiTestHelpers.WireController(new WorkflowController(new WorkflowTasksService(), new SlaService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetTask(4)).StatusCode);
        }

        [TestMethod]
        public void AuditController_GetEvent_Ok()
        {
            var c = ApiTestHelpers.WireController(new AuditController(
                new AuditLogsService(), new LoginHistoryService(), new ApiLogsService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetEvent(3)).StatusCode);
        }

        [TestMethod]
        public void ReportsController_GetCatalog_Ok()
        {
            var c = ApiTestHelpers.WireController(new ReportsController(new ReportsService(), new ReportSchedulesService()));
            var body = ApiTestHelpers.ReadJson(ApiTestHelpers.Execute(c.GetCatalog()));
            Assert.IsTrue((int)body["total"] >= 1);
        }

        [TestMethod]
        public void IntegrationsController_GetHealthDashboard_Ok()
        {
            var c = ApiTestHelpers.WireController(new IntegrationsController(
                new IntegrationsService(), new WebhooksService(), new IntegrationJobsService()));
            Assert.AreEqual(HttpStatusCode.OK, ApiTestHelpers.Execute(c.GetHealthDashboard()).StatusCode);
        }

        private sealed class StubBroker : IBrokerService
        {
            public Result<BrokerDto> ById { get; set; }
            public Result<PagedResultDto<BrokerDto>> All { get; set; }
            public Result<PagedResultDto<BrokerDto>> GetAll(int page, int pageSize) => All;
            public Result<BrokerDto> GetById(Guid id) => ById;
            public Result<IList<BrokerDto>> Search(string q) => Result<IList<BrokerDto>>.Fail("n/a");
            public Result<CommissionStatementDto> GetCommissionStatement(Guid brokerId, DateTime start, DateTime end)
                => Result<CommissionStatementDto>.Fail("n/a");
            public Result<decimal> CalculateCommission(Guid brokerId, CommissionCalculationRequestDto request)
                => Result<decimal>.Fail("n/a");
            public Result<BrokerDto> Create(BrokerDto dto) => Result<BrokerDto>.Fail("n/a");
            public Result<BrokerDto> Update(Guid id, BrokerDto dto) => Result<BrokerDto>.Fail("n/a");
        }

        private sealed class StubBilling : IBillingService
        {
            public Result<InvoiceDto> InvoiceById { get; set; }
            public Result<PaymentDto> Payment { get; set; }
            public Result<RefundDto> Refund { get; set; }
            public Result<IList<InvoiceDto>> GetInvoices(Guid? customerId, string status) => Result<IList<InvoiceDto>>.Fail("n/a");
            public Result<InvoiceDto> GetInvoiceById(Guid id) => InvoiceById;
            public Result<PaymentDto> ProcessPayment(PaymentDto payment) => Payment;
            public Result<RefundDto> ProcessRefund(RefundDto refund) => Refund;
            public Result<object> GetAgingReport() => Result<object>.Ok(new { });
        }

        private sealed class StubQuote : IQuoteService
        {
            public Result<QuoteDto> ById { get; set; }
            public Result<QuoteDto> GetById(Guid id) => ById;
            public Result<QuoteDto> Create(QuoteDto dto) => Result<QuoteDto>.Fail("n/a");
            public Result<QuoteDto> Bind(Guid id) => Result<QuoteDto>.Fail("n/a");
            public Result<QuoteDto> Expire(Guid id) => Result<QuoteDto>.Fail("n/a");
            public Result<decimal> RateQuote(Guid id) => Result<decimal>.Fail("n/a");
        }

        private sealed class StubSubmission : ISubmissionService
        {
            public Result<SubmissionDto> ById { get; set; }
            public Result<SubmissionDto> GetById(Guid id) => ById;
            public Result<SubmissionDto> Create(SubmissionDto dto) => Result<SubmissionDto>.Fail("n/a");
            public Result<SubmissionDto> AssignUnderwriter(Guid id, string underwriterId) => Result<SubmissionDto>.Fail("n/a");
            public Result<SubmissionDto> Refer(Guid id, ReferralDto referral) => Result<SubmissionDto>.Fail("n/a");
        }
    }
}
