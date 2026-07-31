using System.Net;
using System.Net.Http;
using System.Web.Http;
using Apex.Common.Results;

namespace Apex.Api.Controllers
{
    public abstract class BaseApiController : ApiController
    {
        protected IHttpActionResult FromResult<T>(Result<T> result)
        {
            if (result == null)
            {
                return InternalServerError();
            }

            if (result.Success)
            {
                return Ok(result.Data);
            }

            var message = result.Errors != null && result.Errors.Count > 0
                ? string.Join("; ", result.Errors)
                : result.Message ?? "Request failed.";

            return Content(HttpStatusCode.BadRequest, new { error = message });
        }

        protected IHttpActionResult FromResult(Result result)
        {
            if (result == null)
            {
                return InternalServerError();
            }

            if (result.Success)
            {
                return Ok(new { message = result.Message ?? "OK" });
            }

            var message = result.Errors != null && result.Errors.Count > 0
                ? string.Join("; ", result.Errors)
                : result.Message ?? "Request failed.";

            return Content(HttpStatusCode.BadRequest, new { error = message });
        }
    }
}
