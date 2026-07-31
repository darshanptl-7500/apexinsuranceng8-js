using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/audit")]
    [JwtAuthentication]
    public class AuditController : BaseApiController
    {
        private readonly IAuditLogsService _auditLogsService;
        private readonly ILoginHistoryService _loginHistoryService;
        private readonly IApiLogsService _apiLogsService;

        public AuditController(
            IAuditLogsService auditLogsService,
            ILoginHistoryService loginHistoryService,
            IApiLogsService apiLogsService)
        {
            _auditLogsService = auditLogsService;
            _loginHistoryService = loginHistoryService;
            _apiLogsService = apiLogsService;
        }

        [HttpGet]
        [Route("events")]
        public IHttpActionResult GetEvents(
            [FromUri] string entityType = null,
            [FromUri] string entityId = null,
            [FromUri] string userId = null,
            [FromUri] int page = 1)
        {
            var q = string.Join("|", new[] { entityType, entityId, userId });
            return FromResult(_auditLogsService.Search(q, page, 50));
        }

        [HttpGet]
        [Route("events/{id:int}")]
        public IHttpActionResult GetEvent(int id)
        {
            return FromResult(_auditLogsService.Get(id));
        }

        [HttpGet]
        [Route("login-history")]
        public IHttpActionResult GetLoginHistory([FromUri] string userId = null, [FromUri] int page = 1)
        {
            return FromResult(_loginHistoryService.Search(userId, page, 50));
        }

        [HttpGet]
        [Route("api-logs")]
        public IHttpActionResult GetApiLogs([FromUri] string path = null, [FromUri] int page = 1)
        {
            return FromResult(_apiLogsService.Search(path, page, 50));
        }

        [HttpGet]
        [Route("export")]
        public IHttpActionResult ExportAudit([FromUri] string from = null, [FromUri] string to = null)
        {
            return Ok(new
            {
                exportId = Guid.NewGuid().ToString("N"),
                from,
                to,
                status = "Queued",
                requestedAt = DateTime.UtcNow
            });
        }
    }
}
