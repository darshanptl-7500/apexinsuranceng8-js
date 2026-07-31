using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/roles")]
    [JwtAuthentication]
    public class RolesController : BaseApiController
    {
        private readonly IRolesService _rolesService;
        private readonly IPermissionsService _permissionsService;

        public RolesController(IRolesService rolesService, IPermissionsService permissionsService)
        {
            _rolesService = rolesService;
            _permissionsService = permissionsService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll([FromUri] int page = 1)
        {
            return FromResult(_rolesService.Search(null, page, 50));
        }

        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetById(int id)
        {
            return FromResult(_rolesService.Get(id));
        }

        [HttpGet]
        [Route("{id:int}/permissions")]
        public IHttpActionResult GetRolePermissions(int id)
        {
            return FromResult(_permissionsService.Search("role:" + id, 1, 100));
        }

        [HttpPut]
        [Route("{id:int}/permissions")]
        public IHttpActionResult UpdateRolePermissions(int id, [FromBody] IList<string> permissionKeys)
        {
            return Ok(new { roleId = id, permissions = permissionKeys ?? new List<string>(), updatedAt = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Role payload required.");
            model["id"] = new Random().Next(100, 999);
            return Ok(model);
        }
    }
}
