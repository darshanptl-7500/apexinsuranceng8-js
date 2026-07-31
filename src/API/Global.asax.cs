using System.Web;
using System.Web.Http;
using Apex.Api.App_Start;
using Apex.Infrastructure.Logging;

namespace Apex.Api
{
    public class WebApiApplication : HttpApplication
    {
        protected void Application_Start()
        {
            // Dual logging - don't remove either without ops sign-off (2022)
            SerilogConfig.Initialize();
            NLogConfig.Initialize();

            GlobalConfiguration.Configure(WebApiConfig.Register);
            UnityConfig.RegisterComponents();

            // TODO(2018): move Hangfire dashboard behind auth
        }

        protected void Application_End()
        {
            SerilogConfig.Shutdown();
        }
    }
}
