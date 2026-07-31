using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/submissions")]
    [JwtAuthentication]
    public class SubmissionsController : BaseApiController
    {
        private readonly ISubmissionService _submissionService;

        public SubmissionsController(ISubmissionService submissionService)
        {
            _submissionService = submissionService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_submissionService.GetById(id));
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] SubmissionDto dto)
        {
            return FromResult(_submissionService.Create(dto));
        }

        [HttpPost]
        [Route("{id:guid}/assign")]
        public IHttpActionResult Assign(Guid id, [FromBody] dynamic body)
        {
            string underwriterId = body.underwriterId;
            return FromResult(_submissionService.AssignUnderwriter(id, underwriterId));
        }

        [HttpPost]
        [Route("{id:guid}/refer")]
        public IHttpActionResult Refer(Guid id, [FromBody] ReferralDto referral)
        {
            return FromResult(_submissionService.Refer(id, referral));
        }
    }
}
