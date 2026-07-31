using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/invoices")]
    [JwtAuthentication]
    public class InvoicesController : BaseApiController
    {
        private readonly IBillingService _billingService;

        public InvoicesController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetInvoices([FromUri] Guid? customerId = null, [FromUri] string status = null)
        {
            return FromResult(_billingService.GetInvoices(customerId, status));
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_billingService.GetInvoiceById(id));
        }

        [HttpGet]
        [Route("aging")]
        public IHttpActionResult GetAgingReport()
        {
            return FromResult(_billingService.GetAgingReport());
        }
    }
}
