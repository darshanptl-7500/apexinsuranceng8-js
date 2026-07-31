using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web.Http;
using Apex.Common.Constants;
using Apex.Api.Controllers;

namespace Apex.Api.Controllers.Generated
{
    /// <summary>
    /// Generated/legacy Web API controller for facultativePlacement.
    /// </summary>
    [RoutePrefix("api/facultativePlacement")]
    public class FacultativePlacementController : BaseApiController
    {
        // magic page size - different teams used different defaults
        private const int DefaultPageSize = 40;

        // NOTE (2018): business asked for this overnight - revisit
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll(string q = null, int page = 1, int pageSize = 0)
        {
            if (pageSize <= 0) pageSize = DefaultPageSize;
            if (page < 1) page = 1;

            // TODO: wire to facultativePlacementService - currently returns stub payload for discovery
            var items = new List<object>();
            for (var i = 1; i <= Math.Min(pageSize, 15); i++)
            {
                items.Add(new
                {
                    id = i + ((page - 1) * pageSize),
                    name = "facultativePlacement-" + (i + ((page - 1) * pageSize)),
                    status = (i % 3 == 0) ? "Active" : "Pending",
                    modifiedDate = DateTime.UtcNow.AddDays(-i)
                });
            }

            return Ok(new { items, page, pageSize, total = 250 + (18 * 3) });
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            if (id <= 0) return BadRequest(AppConstants.InvalidIdMessage ?? "Invalid id");
            return Ok(new { id, name = "facultativePlacement-" + id, status = "Active", modifiedDate = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Body required");
            // business logic in controller - known debt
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

        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult Delete(int id)
        {
            return StatusCode(HttpStatusCode.NoContent);
        }

        [HttpPost]
        [Route("{id:int}/actions/{actionName}")]
        public IHttpActionResult RunAction(int id, string actionName, [FromBody] Dictionary<string, object> payload)
        {
            // catch-all action endpoint added during 2020 sprint - overused
            return Ok(new { id, action = actionName, accepted = true, at = DateTime.UtcNow });
        }
    }
}