using System;
using System.Reflection;
using System.Web.Http;
using Apex.Common.Constants;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/health")]
    [AllowAnonymous]
    public class HealthController : ApiController
    {
        [HttpGet]
        [Route("")]
        public IHttpActionResult Get()
        {
            return Ok(new
            {
                status = "healthy",
                application = AppConstants.ApplicationName,
                version = Assembly.GetExecutingAssembly().GetName().Version.ToString(),
                timestampUtc = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("ready")]
        public IHttpActionResult Ready()
        {
            // TODO(2021): add DB/Redis/Hangfire checks
            return Ok(new { ready = true });
        }
    }
}
