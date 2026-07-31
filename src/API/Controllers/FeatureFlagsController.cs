using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/feature-flags")]
    [JwtAuthentication]
    public class FeatureFlagsController : BaseApiController
    {
        private readonly IFeatureFlagsService _featureFlagsService;

        public FeatureFlagsController(IFeatureFlagsService featureFlagsService)
        {
            _featureFlagsService = featureFlagsService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetAll([FromUri] int page = 1)
        {
            return FromResult(_featureFlagsService.Search(null, page, 100));
        }

        [HttpGet]
        [Route("{key}")]
        public IHttpActionResult GetByKey(string key)
        {
            return Ok(new { key, enabled = key != "uw-rewrite-beta", description = "Feature flag: " + key });
        }

        [HttpPut]
        [Route("{key}")]
        public IHttpActionResult Update(string key, [FromBody] Dictionary<string, object> model)
        {
            if (model == null) return BadRequest("Flag payload required.");
            model["key"] = key;
            model["modifiedAt"] = DateTime.UtcNow;
            return Ok(model);
        }

        [HttpPost]
        [Route("")]
        public IHttpActionResult Create([FromBody] Dictionary<string, object> model)
        {
            if (model == null || !model.ContainsKey("key"))
            {
                return BadRequest("Flag key is required.");
            }

            model["createdAt"] = DateTime.UtcNow;
            return Ok(model);
        }
    }
}
