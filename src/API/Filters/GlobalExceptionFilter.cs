using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;
using Apex.Common.Exceptions;
using NLog;

namespace Apex.Api.Filters
{
    public class GlobalExceptionFilter : ExceptionFilterAttribute
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public override void OnException(HttpActionExecutedContext context)
        {
            Logger.Error(context.Exception, "Unhandled API exception");

            if (context.Exception is NotFoundException)
            {
                context.Response = context.Request.CreateErrorResponse(HttpStatusCode.NotFound, context.Exception.Message);
                return;
            }

            if (context.Exception is ValidationException)
            {
                context.Response = context.Request.CreateErrorResponse(HttpStatusCode.BadRequest, context.Exception.Message);
                return;
            }

            context.Response = context.Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "An unexpected error occurred.");
        }
    }
}
