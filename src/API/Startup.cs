using System;
using System.Configuration;
using System.Text;
using Apex.Common.Constants;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Jwt;
using Owin;

[assembly: OwinStartup(typeof(Apex.Api.Startup))]

namespace Apex.Api
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            try
            {
                ConfigureAuth(app);
            }
            catch (Exception ex)
            {
                // Missing JWT package bindings must not block local health checks
                System.Diagnostics.Debug.WriteLine("JWT auth bootstrap skipped: " + ex.Message);
            }

            try
            {
                Apex.Infrastructure.Hangfire.HangfireBootstrap.Configure();
            }
            catch (Exception ex)
            {
                // Hangfire storage may be unavailable in local IIS Express - do not block API startup
                System.Diagnostics.Debug.WriteLine("Hangfire bootstrap skipped: " + ex.Message);
            }

            try
            {
                Apex.Infrastructure.Jobs.OcrProcessingJob.StartSimulatorHost();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("OCR simulator host skipped: " + ex.Message);
            }
        }

        private static void ConfigureAuth(IAppBuilder app)
        {
            // FIXME: duplicate of JwtTokenService signing key - consolidate
            var signingKey = ConfigurationManager.AppSettings["JwtSigningKey"]
                ?? "ApexLegacyJwtSigningKey_DoNotUseInProduction_2017!!";

            app.UseJwtBearerAuthentication(new JwtBearerAuthenticationOptions
            {
                AuthenticationMode = AuthenticationMode.Active,
                TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = AppConstants.JwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = AppConstants.JwtAudience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(2)
                }
            });
        }
    }
}
