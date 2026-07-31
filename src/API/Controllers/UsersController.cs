using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/users")]
    [JwtAuthentication]
    public class UsersController : BaseApiController
    {
        private readonly IUsersService _usersService;

        public UsersController(IUsersService usersService)
        {
            _usersService = usersService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult Search([FromUri] string q = null, [FromUri] int page = 1, [FromUri] int pageSize = 25)
        {
            return FromResult(_usersService.Search(q, page, pageSize));
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            return FromResult(_usersService.Get(id));
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("User payload required.");
            model["id"] = new Random().Next(1000, 9999);
            model["createdAt"] = DateTime.UtcNow;
            return Ok(model);
        }

        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult Update(int id, [FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("User payload required.");
            model["id"] = id;
            model["modifiedAt"] = DateTime.UtcNow;
            return Ok(model);
        }

        [HttpPost]
        [Route("{id:int}/deactivate")]
        public IHttpActionResult Deactivate(int id)
        {
            return Ok(new { id, isActive = false, deactivatedAt = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("{id:int}/reset-password")]
        public IHttpActionResult ResetPassword(int id)
        {
            return Ok(new { id, resetToken = Guid.NewGuid().ToString("N"), expiresAt = DateTime.UtcNow.AddHours(24) });
        }
    }
}
