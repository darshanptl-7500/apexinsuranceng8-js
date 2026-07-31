using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/customers")]
    [JwtAuthentication]
    public class CustomersController : BaseApiController
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        [HttpGet]
        [Route("{id:guid}")]
        public IHttpActionResult GetById(Guid id)
        {
            return FromResult(_customerService.GetById(id));
        }

        [HttpGet]
        [Route("search")]
        public IHttpActionResult Search([FromUri] string q, [FromUri] string state = null,
            [FromUri] Guid? brokerId = null, [FromUri] int page = 1, [FromUri] int pageSize = 25)
        {
            return FromResult(_customerService.SearchAdvanced(q, state, brokerId, page, pageSize));
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] CustomerDto dto)
        {
            return FromResult(_customerService.Create(dto));
        }

        [HttpPut]
        [Route("{id:guid}")]
        public IHttpActionResult Update(Guid id, [FromBody] CustomerDto dto)
        {
            return FromResult(_customerService.Update(id, dto));
        }

        [HttpGet]
        [Route("{id:guid}/export")]
        public IHttpActionResult Export(Guid id, [FromUri] string format = "csv")
        {
            var result = _customerService.Export(id, format);
            if (!result.Success)
            {
                return FromResult(result);
            }

            var export = result.Data;
            if (format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
            {
                return ResponseMessage(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(export.Content)
                    {
                        Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") }
                    }
                });
            }

            return ResponseMessage(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(Encoding.UTF8.GetString(export.Content), Encoding.UTF8, "text/csv")
                {
                    Headers = { ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = export.FileName } }
                }
            });
        }

        [HttpGet]
        [Route("reference-data")]
        public IHttpActionResult GetReferenceData()
        {
            return FromResult(_customerService.GetReferenceData());
        }

        [HttpPost]
        [Route("{id:guid}/suspend")]
        public IHttpActionResult Suspend(Guid id)
        {
            return FromResult(_customerService.Suspend(id));
        }

        [HttpPost]
        [Route("{id:guid}/reactivate")]
        public IHttpActionResult Reactivate(Guid id)
        {
            return FromResult(_customerService.Reactivate(id));
        }

        [HttpPost]
        [Route("{id:guid}/sync-legacy")]
        public IHttpActionResult SyncLegacy(Guid id)
        {
            // TODO(2021-06): remove when legacy mainframe decommissioned
            return FromResult(_customerService.SyncLegacy(id));
        }
    }
}
