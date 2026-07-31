using System;
using System.Collections.Generic;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.Services.Generated;
using Apex.Infrastructure.Jobs;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/notifications")]
    [JwtAuthentication]
    public class NotificationsController : BaseApiController
    {
        private readonly INotificationsService _notificationsService;
        private readonly ITemplatesService _templatesService;
        private readonly IEmailQueueService _emailQueueService;

        public NotificationsController(
            INotificationsService notificationsService,
            ITemplatesService templatesService,
            IEmailQueueService emailQueueService)
        {
            _notificationsService = notificationsService;
            _templatesService = templatesService;
            _emailQueueService = emailQueueService;
        }

        [HttpGet]
        [Route("")]
        public IHttpActionResult GetInbox([FromUri] bool unreadOnly = false, [FromUri] int page = 1)
        {
            return FromResult(_notificationsService.Search(unreadOnly ? "unread" : null, page, 25));
        }

        [HttpPost]
        [Route("{id:int}/read")]
        public IHttpActionResult MarkRead(int id)
        {
            return Ok(new { id, isRead = true, readAt = DateTime.UtcNow });
        }

        [HttpPost]
        [Route("read-all")]
        public IHttpActionResult MarkAllRead()
        {
            return Ok(new { message = "All notifications marked read.", at = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("templates")]
        public IHttpActionResult GetTemplates([FromUri] int page = 1)
        {
            return FromResult(_templatesService.Search(null, page, 50));
        }

        [HttpGet]
        [Route("templates/{id:int}")]
        public IHttpActionResult GetTemplate(int id)
        {
            return FromResult(_templatesService.Get(id));
        }

        [HttpPut]
        [Route("templates/{id:int}")]
        public IHttpActionResult UpdateTemplate(int id, [FromBody] Dictionary<string, object> model)
        {
            if (model == null)
            {
                return BadRequest("Template body required.");
            }

            model["id"] = id;
            model["modifiedAt"] = DateTime.UtcNow;
            return Ok(model);
        }

        [HttpPost]
        [Route("templates/{id:int}/preview")]
        public IHttpActionResult PreviewTemplate(int id, [FromBody] Dictionary<string, string> mergeFields)
        {
            return Ok(new
            {
                id,
                subject = "Policy {{PolicyNumber}} - Renewal Notice",
                bodyHtml = "<p>Dear {{InsuredName}}, your policy {{PolicyNumber}} renews on {{RenewalDate}}.</p>",
                mergeFields = mergeFields ?? new Dictionary<string, string>()
            });
        }

        [HttpPost]
        [Route("email/send")]
        public IHttpActionResult SendEmail([FromBody] Dictionary<string, object> request)
        {
            var jobId = EmailDispatchJob.Enqueue(request);
            return Ok(new { jobId, status = "Queued", queuedAt = DateTime.UtcNow });
        }

        [HttpGet]
        [Route("email/queue")]
        public IHttpActionResult GetEmailQueue([FromUri] int page = 1)
        {
            return FromResult(_emailQueueService.Search(null, page, 25));
        }
    }
}
