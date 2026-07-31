using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/policies")]
    [JwtAuthentication]
    public class PoliciesController : BaseApiController
    {
        private readonly IPolicyService _policyService;

        public PoliciesController(IPolicyService policyService)
        {
            _policyService = policyService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_policyService.GetById(id));
        }

        [HttpGet]
        [Route("by-number/{policyNumber}")]
        public IHttpActionResult GetByNumber(string policyNumber)
        {
            return FromResult(_policyService.GetByPolicyNumber(policyNumber));
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetByCustomer([FromUri] Guid customerId)
        {
            return FromResult(_policyService.GetByCustomerId(customerId));
        }

        [HttpGet]
        [Route("expiring")]
        public IHttpActionResult GetExpiring([FromUri] int daysAhead = 30)
        {
            return FromResult(_policyService.GetExpiringPolicies(daysAhead));
        }

        [HttpPost]
        [Route("{id:guid}/bind")]
        public IHttpActionResult Bind(Guid id)
        {
            return FromResult(_policyService.BindPolicy(id));
        }

        [HttpPost]
        [Route("renew")]
        public IHttpActionResult Renew([FromBody] RenewalRequestDto request)
        {
            return FromResult(_policyService.RenewPolicy(request));
        }

        [HttpPost]
        [Route("endorse")]
        public IHttpActionResult Endorse([FromBody] EndorsementRequestDto request)
        {
            return FromResult(_policyService.EndorsePolicy(request));
        }

        [HttpPost]
        [Route("cancel")]
        public IHttpActionResult Cancel([FromBody] CancellationRequestDto request)
        {
            return FromResult(_policyService.CancelPolicy(request));
        }

        [HttpGet]
        [Route("{id:guid}/premium")]
        public IHttpActionResult CalculatePremium(Guid id)
        {
            return FromResult(_policyService.CalculatePremium(id));
        }
    }
}
