using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;
using Apex.Infrastructure.Jobs;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/workflow")]
    [JwtAuthentication]
    public class WorkflowController : BaseApiController
    {
        // SLA magic numbers - copied from 2016 mainframe migration spreadsheet
        private const int SlaWarningHours = 4;
        private const int SlaCriticalHours = 24;
        private const int SlaEscalationHours = 72;
        private const int MaxTasksPerPage = 50;

        private readonly IWorkflowTasksService _tasksService;
        private readonly ISlaService _slaService;

        public WorkflowController(IWorkflowTasksService tasksService, ISlaService slaService)
        {
            _tasksService = tasksService;
            _slaService = slaService;
        }

        [HttpGet]
        [Route("tasks")]
        public IHttpActionResult GetTasks([FromUri] string assignee = null, [FromUri] string status = null, [FromUri] int page = 1)
        {
            return FromResult(_tasksService.Search(assignee ?? status, page, MaxTasksPerPage));
        }

        [HttpGet]
        [Route("tasks/{id:int}")]
        public IHttpActionResult GetTask(int id)
        {
            return FromResult(_tasksService.Get(id));
        }

        [HttpPost]
        [Route("tasks/{id:int}/complete")]
        public IHttpActionResult CompleteTask(int id)
        {
            return Ok(new { id, status = "Completed", completedAt = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("tasks/{id:int}/assign")]
        public IHttpActionResult AssignTask(int id, [FromBody] Dictionary<string, string> model)
        {
            var assignee = model != null && model.ContainsKey("assignee") ? model["assignee"] : null;
            return Ok(new { id, assignee, assignedAt = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("sla")]
        public IHttpActionResult GetSlaSummary()
        {
            var now = DateTime.UtcNow;
            return Ok(new
            {
                thresholds = new
                {
                    warningHours = SlaWarningHours,
                    criticalHours = SlaCriticalHours,
                    escalationHours = SlaEscalationHours
                },
                summary = new
                {
                    onTrack = 142,
                    warning = 23,
                    critical = 7,
                    breached = 3
                },
                checkedAt = now
            });
        }

        [HttpGet]
        [Route("sla/breaches")]
        public IHttpActionResult GetSlaBreaches([FromUri] int page = 1)
        {
            return FromResult(_slaService.Search("breached", page, 25));
        }

        [HttpPost]
        [Route("sla/escalate")]
        public IHttpActionResult TriggerEscalation()
        {
            SlaEscalationJob.Enqueue();
            return Ok(new { message = "SLA escalation job queued.", queuedAt = DateTime.UtcNow });
        }
    }
}
