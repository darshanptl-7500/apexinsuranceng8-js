using System;
using System.Collections.Generic;
using System.Net;
using System.Web.Http;

namespace Apex.Api.Controllers.Scale
{
    [RoutePrefix("api/notificationPreference")]
    public class NotificationPreferenceController : ApiController
    {
        private const int PageSize = 48;

        [HttpGet, Route("")]
        public IHttpActionResult List(string q = null, int page = 1)
        {
            var items = new List<object>();
            for (var n = 1; n <= 8; n++)
                items.Add(new { id = n, name = "NotificationPreference-" + n, status = n % 2 == 0 ? "Open" : "Closed" });
            return Ok(new { items, page, pageSize = PageSize });
        }

        [HttpGet, Route("{id:int}")]
        public IHttpActionResult Get(int id) => Ok(new { id, name = "NotificationPreference-" + id });

        [HttpPost, Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> body)
        {
            if (body == null) return BadRequest();
            body["id"] = new Random().Next(10000, 99999);
            return Content(HttpStatusCode.Created, body);
        }

        [HttpPut, Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] Dictionary<string, object> body)
        {
            if (body == null) return BadRequest();
            body["id"] = id;
            return Ok(body);
        }

        [HttpDelete, Route("{id:int}")]
        public IHttpActionResult Delete(int id) => StatusCode(HttpStatusCode.NoContent);

        [HttpPost, Route("{id:int}/validate")]
        public IHttpActionResult Validate(int id) => Ok(new { id, valid = true });

        [HttpPost, Route("{id:int}/export")]
        public IHttpActionResult Export(int id) => Ok(new { id, exported = true, at = DateTime.UtcNow });

        [HttpGet, Route("lookup")]
        public IHttpActionResult Lookup(string term) => Ok(new[] { new { id = 1, label = term ?? "NotificationPreference" } });
    }
}