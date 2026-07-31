using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/brokers")]
    [JwtAuthentication]
    public class BrokersController : BaseApiController
    {
        private readonly IBrokerService _brokerService;

        public BrokersController(IBrokerService brokerService)
        {
            _brokerService = brokerService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll([FromUri] int page = 1, [FromUri] int pageSize = 25)
        {
            return FromResult(_brokerService.GetAll(page, pageSize));
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_brokerService.GetById(id));
        }

        [HttpGet]
        [Route("search")]
        public IHttpActionResult Search([FromUri] string q)
        {
            return FromResult(_brokerService.Search(q));
        }

        [HttpGet]
        [Route("{id:guid}/commission-statement")]
        public IHttpActionResult GetCommissionStatement(Guid id, [FromUri] DateTime start, [FromUri] DateTime end)
        {
            return FromResult(_brokerService.GetCommissionStatement(id, start, end));
        }

        [HttpPost]
        [Route("{id:guid}/calculate-commission")]
        public IHttpActionResult CalculateCommission(Guid id, [FromBody] CommissionCalculationRequestDto request)
        {
            return FromResult(_brokerService.CalculateCommission(id, request));
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] BrokerDto dto)
        {
            return FromResult(_brokerService.Create(dto));
        }

        [HttpPut]
        [Route("{id:guid}")]
        public IHttpActionResult Update(Guid id, [FromBody] BrokerDto dto)
        {
            return FromResult(_brokerService.Update(id, dto));
        }
    }
}
