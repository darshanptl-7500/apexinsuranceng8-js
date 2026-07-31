using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/claims")]
    [JwtAuthentication]
    public class ClaimsController : BaseApiController
    {
        private readonly IClaimService _claimService;

        public ClaimsController(IClaimService claimService)
        {
            _claimService = claimService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_claimService.GetById(id));
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetByCustomer([FromUri] Guid customerId)
        {
            return FromResult(_claimService.GetByCustomerId(customerId));
        }

        [HttpPost]
        [Route("fnol")]
        public IHttpActionResult CreateFnol([FromBody] FnolRequestDto request)
        {
            return FromResult(_claimService.CreateFnol(request));
        }

        [HttpPost]
        [Route("reserves")]
        public IHttpActionResult UpdateReserve([FromBody] ReserveRequestDto request)
        {
            return FromResult(_claimService.UpdateReserve(request));
        }

        [HttpPost]
        [Route("payments")]
        public IHttpActionResult ProcessPayment([FromBody] ClaimPaymentRequestDto request)
        {
            return FromResult(_claimService.ProcessPayment(request));
        }
    }
}
