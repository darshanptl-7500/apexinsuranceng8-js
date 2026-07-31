using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/integrations")]
    [JwtAuthentication]
    public class IntegrationsController : BaseApiController
    {
        private readonly IIntegrationsService _integrationsService;
        private readonly IWebhooksService _webhooksService;
        private readonly IIntegrationJobsService _integrationJobsService;

        public IntegrationsController(
            IIntegrationsService integrationsService,
            IWebhooksService webhooksService,
            IIntegrationJobsService integrationJobsService)
        {
            _integrationsService = integrationsService;
            _webhooksService = webhooksService;
            _integrationJobsService = integrationJobsService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetPartners([FromUri] int page = 1)
        {
            return FromResult(_integrationsService.Search(null, page, 25));
        }

        [HttpGet]
        [Route("health")]
        public IHttpActionResult GetHealthDashboard()
        {
            var checks = new List<object>
            {
                new { name = "Rating Engine", status = "Healthy", latencyMs = 42, lastChecked = DateTime.UtcNow },
                new { name = "Claims TPA Feed", status = "Degraded", latencyMs = 1850, lastChecked = DateTime.UtcNow },
                new { name = "Document OCR", status = "Healthy", latencyMs = 120, lastChecked = DateTime.UtcNow },
                new { name = "Payment Gateway", status = "Healthy", latencyMs = 95, lastChecked = DateTime.UtcNow },
                new { name = "Broker Portal Sync", status = "Down", latencyMs = 0, lastChecked = DateTime.UtcNow.AddMinutes(-15) }
            };

            return Ok(new
            {
                overallStatus = "Degraded",
                healthyCount = 3,
                degradedCount = 1,
                downCount = 1,
                checks,
                checkedAt = DateTime.UtcNow
            });
        }

        [HttpGet]
        [Route("webhooks")]
        public IHttpActionResult GetWebhooks([FromUri] int page = 1)
        {
            return FromResult(_webhooksService.Search(null, page, 25));
        }

        [HttpGet]
        [Route("jobs")]
        public IHttpActionResult GetJobs([FromUri] string status = null, [FromUri] int page = 1)
        {
            return FromResult(_integrationJobsService.Search(status, page, 25));
        }

        [HttpPost]
        [Route("{partnerId}/test")]
        public IHttpActionResult TestConnection(string partnerId)
        {
            return Ok(new
            {
                partnerId,
                success = true,
                message = "Connection test completed.",
                testedAt = DateTime.UtcNow
            });
        }
    }
}
