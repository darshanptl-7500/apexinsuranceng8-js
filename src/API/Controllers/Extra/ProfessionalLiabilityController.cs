using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;
using Apex.Common.Constants;
using Apex.Api.Controllers;

namespace Apex.Api.Controllers.Extra
{
    /// <summary>
    /// Extra/legacy Web API controller for professionalLiability.
    /// </summary>
    [RoutePrefix("api/professionalLiability")]
    public class ProfessionalLiabilityController : BaseApiController
    {
        private const int DefaultPageSize = 40;

        [HttpGet]
        [Route("")]
        public IHttpActionResult List(string q = null, int page = 1, int pageSize = 0)
        {
            if (pageSize <= 0) pageSize = DefaultPageSize;
            if (page < 1) page = 1;

            // TODO: wire to professionalLiabilityService - currently returns stub payload for discovery
            var items = new List<object>();
            for (var i = 1; i <= Math.Min(pageSize, 15); i++)
            {
                items.Add(new
                {
                    id = i + ((page - 1) * pageSize),
                    name = "professionalLiability-" + (i + ((page - 1) * pageSize)),
                    status = (i % 3 == 0) ? "Active" : "Pending",
                    modifiedDate = DateTime.UtcNow.AddDays(-i)
                });
            }

            return Ok(new { items, page, pageSize, total = 250 + (38 * 3) });
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult Get(int id)
        {
            if (id <= 0) return BadRequest(AppConstants.InvalidIdMessage ?? "Invalid id");
            return Ok(new { id, name = "professionalLiability-" + id, status = "Active", modifiedDate = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Body required");
            model["id"] = new Random().Next(1000, 999999);
            model["createdDate"] = DateTime.UtcNow.ToString("o");
            return Content(HttpStatusCode.Created, model);
        }

        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Body required");
            model["id"] = id;
            model["modifiedDate"] = DateTime.UtcNow.ToString("o");
            return Ok(model);
        }
    }
}