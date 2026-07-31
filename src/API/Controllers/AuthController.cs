using System;
using System.Web.Http;
using Apex.Api.Filters;
using Apex.Business.DTOs;
using Apex.Business.Services;
using Apex.Common.Results;

namespace Apex.Api.Controllers
{
    [RoutePrefix("api/auth")]
    public class AuthController : BaseApiController
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
        public IHttpActionResult Login([FromBody] LoginRequestDto request)
        {
            return FromResult(_authService.Login(request));
        }

        [HttpGet]
        [Route("ping")]
        [AllowAnonymous]
        public IHttpActionResult Ping()
        {
            return Ok(new { status = "ok", service = "Apex.Api.Auth" });
        }

        // TODO(2019-08): MFA endpoints should move to dedicated MfaController
        [HttpPost]
        [Route("mfa/enroll")]
        [AllowAnonymous]
        public IHttpActionResult MfaEnroll([FromBody] MfaEnrollRequestDto request)
        {
            return FromResult(_authService.EnrollMfa(request));
        }

        [HttpGet]
        [Route("mfa/challenge/{challengeId}")]
        [AllowAnonymous]
        public IHttpActionResult GetMfaChallenge(string challengeId)
        {
            return FromResult(_authService.GetMfaChallenge(challengeId));
        }

        [HttpPost]
        [Route("mfa/verify")]
        [AllowAnonymous]
        public IHttpActionResult VerifyMfa([FromBody] MfaVerifyRequestDto request)
        {
            return FromResult(_authService.VerifyMfa(request));
        }

        [HttpPost]
        [Route("mfa/resend")]
        [AllowAnonymous]
        public IHttpActionResult ResendMfa([FromBody] MfaResendRequestDto request)
        {
            return FromResult(_authService.ResendMfaCode(request));
        }

        [HttpGet]
        [Route("mfa/status")]
        public IHttpActionResult GetMfaStatus()
        {
            return FromResult(_authService.GetMfaStatus());
        }

        [HttpPost]
        [Route("password-reset/request")]
        [AllowAnonymous]
        public IHttpActionResult RequestPasswordReset([FromBody] PasswordResetRequestDto request)
        {
            return FromResult(_authService.RequestPasswordReset(request));
        }

        [HttpGet]
        [Route("password-reset/validate/{token}")]
        [AllowAnonymous]
        public IHttpActionResult ValidateResetToken(string token)
        {
            return FromResult(_authService.ValidateResetToken(token));
        }

        [HttpPost]
        [Route("password-reset/confirm")]
        [AllowAnonymous]
        public IHttpActionResult ConfirmPasswordReset([FromBody] PasswordResetConfirmDto request)
        {
            return FromResult(_authService.ConfirmPasswordReset(request));
        }

        [HttpGet]
        [Route("password-reset/captcha")]
        [AllowAnonymous]
        public IHttpActionResult GetCaptcha()
        {
            // FIXME(2020-03): replace with real captcha provider
            return Ok(new
            {
                question = "What is 2 + 2?",
                token = Guid.NewGuid().ToString("N")
            });
        }

        [HttpPost]
        [Route("audit-login")]
        [AllowAnonymous]
        public IHttpActionResult AuditLogin([FromBody] dynamic auditEntry)
        {
            // HACK(2018): audit stub - Hangfire job should handle this
            return Ok(new { logged = true, timestamp = DateTime.UtcNow });
        }
    }
}
