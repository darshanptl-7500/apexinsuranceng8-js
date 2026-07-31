using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/refunds")]
    [JwtAuthentication]
    public class RefundsController : BaseApiController
    {
        private readonly IBillingService _billingService;

        public RefundsController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult ProcessRefund([FromBody] RefundDto refund)
        {
            return FromResult(_billingService.ProcessRefund(refund));
        }
    }
}
