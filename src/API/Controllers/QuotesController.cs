using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/quotes")]
    [JwtAuthentication]
    public class QuotesController : BaseApiController
    {
        private readonly IQuoteService _quoteService;

        public QuotesController(IQuoteService quoteService)
        {
            _quoteService = quoteService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_quoteService.GetById(id));
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] QuoteDto dto)
        {
            return FromResult(_quoteService.Create(dto));
        }

        [HttpPost]
        [Route("{id:guid}/bind")]
        public IHttpActionResult Bind(Guid id)
        {
            return FromResult(_quoteService.Bind(id));
        }

        [HttpPost]
        [Route("{id:guid}/expire")]
        public IHttpActionResult Expire(Guid id)
        {
            return FromResult(_quoteService.Expire(id));
        }

        [HttpGet]
        [Route("{id:guid}/rate")]
        public IHttpActionResult Rate(Guid id)
        {
            return FromResult(_quoteService.RateQuote(id));
        }
    }
}
