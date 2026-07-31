using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;
using Apex.Infrastructure.Jobs;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/reports")]
    [JwtAuthentication]
    public class ReportsController : BaseApiController
    {
        private readonly IReportsService _reportsService;
        private readonly IReportSchedulesService _schedulesService;

        public ReportsController(IReportsService reportsService, IReportSchedulesService schedulesService)
        {
            _reportsService = reportsService;
            _schedulesService = schedulesService;
        }

        [HttpGet]
        [Route("catalog")]
        public IHttpActionResult GetCatalog()
        {
            var catalog = new List<object>
            {
                new { id = "rpt-premium-summary", name = "Premium Summary", category = "Operational", chartType = "bar" },
                new { id = "rpt-claims-loss-ratio", name = "Claims Loss Ratio", category = "Claims", chartType = "line" },
                new { id = "rpt-policy-counts", name = "Policy Counts by LOB", category = "Operational", chartType = "doughnut" },
                new { id = "rpt-ar-aging", name = "AR Aging", category = "Billing", chartType = "bar" },
                new { id = "rpt-uw-queue", name = "Underwriting Queue", category = "Underwriting", chartType = "bar" },
                new { id = "rpt-audit-trail", name = "Audit Trail Export", category = "Compliance", chartType = "table" }
            };
            return Ok(new { items = catalog, total = catalog.Count });
        }

        [HttpGet]
        [Route("{reportId}")]
        public IHttpActionResult GetReport(string reportId, [FromUri] string from = null, [FromUri] string to = null)
        {
            return Ok(new
            {
                reportId,
                title = reportId,
                generatedAt = DateTime.UtcNow,
                parameters = new { from, to },
                chart = new
                {
                    type = "bar",
                    labels = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun" },
                    datasets = new[]
                    {
                        new { label = "Written Premium", data = new[] { 1200000, 1350000, 1280000, 1420000, 1500000, 1480000 } },
                        new { label = "Earned Premium", data = new[] { 1100000, 1250000, 1200000, 1380000, 1450000, 1420000 } }
                    }
                },
                rows = new List<object>()
            });
        }

        [HttpPost]
        [Route("{reportId}/generate")]
        public IHttpActionResult GenerateReport(string reportId, [FromBody] Dictionary<string, object> parameters)
        {
            var jobId = ReportGenerationJob.Enqueue(reportId, parameters);
            return Ok(new { reportId, jobId, status = "Queued", queuedAt = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("scheduled")]
        public IHttpActionResult GetScheduled([FromUri] int page = 1)
        {
            return FromResult(_schedulesService.Search(null, page, 25));
        }
    }
}
