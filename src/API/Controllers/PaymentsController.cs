using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/payments")]
    [JwtAuthentication]
    public class PaymentsController : BaseApiController
    {
        private readonly IBillingService _billingService;

        public PaymentsController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult ProcessPayment([FromBody] PaymentDto payment)
        {
            return FromResult(_billingService.ProcessPayment(payment));
        }
    }
}
