using System;

using System.Collections.Concurrent;

using System.Collections.Generic;

using System.Linq;

using Apex.Business.DTOs;

using Apex.Common.Results;

using Apex.Infrastructure.Auth;

using Apex.Repositories;

using Apex.Repositories.Entities;



namespace Apex.Business.Services

{

    public interface IAuthService

    {

        Result<LoginResponseDto> Login(LoginRequestDto request);

        Result<bool> ValidateCredentials(string userName, string password);

        Result<MfaEnrollResponseDto> EnrollMfa(MfaEnrollRequestDto request);

        Result<MfaChallengeDto> GetMfaChallenge(string challengeId);

        Result<LoginResponseDto> VerifyMfa(MfaVerifyRequestDto request);

        Result<bool> ResendMfaCode(MfaResendRequestDto request);

        Result<object> GetMfaStatus();

        Result<object> RequestPasswordReset(PasswordResetRequestDto request);

        Result<PasswordResetValidationDto> ValidateResetToken(string token);

        Result<bool> ConfirmPasswordReset(PasswordResetConfirmDto request);

    }



    public class AuthService : IAuthService

    {

        private class MfaChallengeState

        {

            public MfaChallengeDto Challenge { get; set; }

            public int UserId { get; set; }

        }



        private static readonly ConcurrentDictionary<string, MfaChallengeState> MfaChallenges =

            new ConcurrentDictionary<string, MfaChallengeState>();

        private static readonly ConcurrentDictionary<string, PasswordResetValidationDto> ResetTokens =

            new ConcurrentDictionary<string, PasswordResetValidationDto>();



        private readonly ApexDbContext _context;

        private readonly IJwtTokenService _jwtTokenService;



        public AuthService(ApexDbContext context, IJwtTokenService jwtTokenService)

        {

            _context = context;

            _jwtTokenService = jwtTokenService;

        }



        public Result<LoginResponseDto> Login(LoginRequestDto request)

        {

            if (request == null || string.IsNullOrWhiteSpace(request.UserName))

            {

                return Result<LoginResponseDto>.Fail("Username is required.");

            }



            var normalized = IdentityConfig.NormalizeUserName(request.UserName);

            var user = _context.Users.FirstOrDefault(u => u.UserName == normalized && u.IsActive && !u.IsDeleted);



            // FIXME: plaintext comparison stub - replace with proper hasher

            if (user == null || user.PasswordHash != request.Password)

            {

                return Result<LoginResponseDto>.Fail("Invalid username or password.");

            }



            // MFA gate - TODO(2020-09): check user.MfaEnabled from DB

            if (request.Domain != "BROKER")

            {

                var challengeId = Guid.NewGuid().ToString("N");

                var challenge = new MfaChallengeDto

                {

                    ChallengeId = challengeId,

                    DeliveryMethod = "SMS",

                    MaskedDestination = "***-***-" + (user.Email != null && user.Email.Length >= 4

                        ? user.Email.Substring(user.Email.Length - 4)

                        : "0000"),

                    TtlSeconds = 300

                };



                MfaChallenges[challengeId] = new MfaChallengeState

                {

                    Challenge = challenge,

                    UserId = user.UserId

                };



                return Result<LoginResponseDto>.Ok(new LoginResponseDto

                {

                    UserName = user.UserName,

                    RequiresMfa = true,

                    ChallengeId = challengeId

                });

            }



            return CompleteLogin(user);

        }



        public Result<bool> ValidateCredentials(string userName, string password)

        {

            var result = Login(new LoginRequestDto { UserName = userName, Password = password, Domain = "BROKER" });

            return result.Success ? Result<bool>.Ok(true) : Result<bool>.Fail(result.Errors.FirstOrDefault());

        }



        public Result<MfaEnrollResponseDto> EnrollMfa(MfaEnrollRequestDto request)

        {

            var challengeId = Guid.NewGuid().ToString("N");

            return Result<MfaEnrollResponseDto>.Ok(new MfaEnrollResponseDto

            {

                Secret = "APEX" + Guid.NewGuid().ToString("N").Substring(0, 16).ToUpperInvariant(),

                QrCodeUrl = "/api/mfa/qr/" + challengeId,

                ChallengeId = challengeId

            });

        }



        public Result<MfaChallengeDto> GetMfaChallenge(string challengeId)

        {

            MfaChallengeState state;

            if (!MfaChallenges.TryGetValue(challengeId, out state) || state == null || state.Challenge == null)

            {

                return Result<MfaChallengeDto>.Fail("Challenge not found or expired.");

            }



            return Result<MfaChallengeDto>.Ok(state.Challenge);

        }



        public Result<LoginResponseDto> VerifyMfa(MfaVerifyRequestDto request)

        {

            if (request == null || string.IsNullOrWhiteSpace(request.Code))

            {

                return Result<LoginResponseDto>.Fail("Verification code required.");

            }



            // HACK(2019): accept any 6-digit code in dev

            if (request.Code.Length != 6 && !request.IsBackupCode)

            {

                return Result<LoginResponseDto>.Fail("Invalid verification code.");

            }



            MfaChallengeState state;

            if (string.IsNullOrWhiteSpace(request.ChallengeId) ||

                !MfaChallenges.TryGetValue(request.ChallengeId, out state) ||

                state == null)

            {

                return Result<LoginResponseDto>.Fail("Challenge not found or expired.");

            }



            var user = _context.Users.FirstOrDefault(u =>

                u.UserId == state.UserId && u.IsActive && !u.IsDeleted);

            if (user == null)

            {

                return Result<LoginResponseDto>.Fail("User not found.");

            }



            MfaChallengeState removed;

            MfaChallenges.TryRemove(request.ChallengeId, out removed);



            return CompleteLogin(user);

        }



        public Result<bool> ResendMfaCode(MfaResendRequestDto request)

        {

            if (request == null || string.IsNullOrWhiteSpace(request.ChallengeId))

            {

                return Result<bool>.Fail("Challenge ID required.");

            }



            MfaChallengeState state;

            if (MfaChallenges.TryGetValue(request.ChallengeId, out state) && state != null && state.Challenge != null)

            {

                state.Challenge.TtlSeconds = 300;

                return Result<bool>.Ok(true);

            }



            return Result<bool>.Fail("Challenge not found.");

        }



        public Result<object> GetMfaStatus()

        {

            return Result<object>.Ok(new { enrolled = false, method = "SMS" });

        }



        public Result<object> RequestPasswordReset(PasswordResetRequestDto request)
        {
            // Always return accepted to reduce user enumeration; include demo token when user exists.
            const string genericMessage = "If an account exists for that identifier, a reset link has been issued.";
            var identifier = request == null ? null : (request.Identifier ?? string.Empty).Trim();
            string demoToken = null;
            DateTime? expiresAt = null;

            if (!string.IsNullOrWhiteSpace(identifier))
            {
                var normalized = IdentityConfig.NormalizeUserName(identifier);
                var user = _context.Users.FirstOrDefault(u =>
                    !u.IsDeleted && u.IsActive &&
                    (u.UserName == normalized || u.Email == normalized || u.UserName == identifier || u.Email == identifier));

                if (user != null)
                {
                    demoToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                    expiresAt = DateTime.UtcNow.AddHours(2);

                    // Invalidate prior unused tokens for this user
                    _context.Database.ExecuteSqlCommand(
                        @"UPDATE dbo.PasswordResetTokens
SET IsUsed = 1, UsedDate = SYSUTCDATETIME()
WHERE UserId = {0} AND IsUsed = 0;",
                        user.UserId);

                    _context.Database.ExecuteSqlCommand(
                        @"INSERT INTO dbo.PasswordResetTokens (UserId, ResetToken, ExpiresDate, IsUsed, CreatedDate)
VALUES ({0}, {1}, {2}, 0, SYSUTCDATETIME());",
                        user.UserId, demoToken, expiresAt.Value);
                }
            }

            return Result<object>.Ok(new
            {
                accepted = true,
                message = genericMessage,
                // LocalDB / demo only — no email sender; SPA shows this link when present
                resetToken = demoToken,
                resetUrl = demoToken == null ? null : ("/#!/auth/reset-password/" + demoToken),
                expiresAtUtc = expiresAt
            });
        }

        public Result<PasswordResetValidationDto> ValidateResetToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return Result<PasswordResetValidationDto>.Ok(new PasswordResetValidationDto
                {
                    Valid = false,
                    Expired = false,
                    UserName = null
                });
            }

            var row = _context.Database.SqlQuery<PasswordResetTokenRow>(
                @"SELECT TOP 1 t.TokenId, t.UserId, u.UserName, t.ExpiresDate, t.IsUsed
FROM dbo.PasswordResetTokens t
INNER JOIN dbo.Users u ON u.UserId = t.UserId
WHERE t.ResetToken = {0}
ORDER BY t.TokenId DESC",
                token).FirstOrDefault();

            if (row == null)
            {
                return Result<PasswordResetValidationDto>.Ok(new PasswordResetValidationDto
                {
                    Valid = false,
                    Expired = false,
                    UserName = null
                });
            }

            var expired = row.ExpiresDate < DateTime.UtcNow || row.IsUsed;
            return Result<PasswordResetValidationDto>.Ok(new PasswordResetValidationDto
            {
                Valid = !expired,
                Expired = expired,
                UserName = expired ? null : row.UserName
            });
        }

        public Result<bool> ConfirmPasswordReset(PasswordResetConfirmDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Token))
            {
                return Result<bool>.Fail("Reset token is required.");
            }

            if (string.IsNullOrEmpty(request.Password) || request.Password != request.ConfirmPassword)
            {
                return Result<bool>.Fail("Passwords do not match.");
            }

            if (request.Password.Length < 8)
            {
                return Result<bool>.Fail("Password must be at least 8 characters.");
            }

            var row = _context.Database.SqlQuery<PasswordResetTokenRow>(
                @"SELECT TOP 1 t.TokenId, t.UserId, u.UserName, t.ExpiresDate, t.IsUsed
FROM dbo.PasswordResetTokens t
INNER JOIN dbo.Users u ON u.UserId = t.UserId
WHERE t.ResetToken = {0}
ORDER BY t.TokenId DESC",
                request.Token).FirstOrDefault();

            if (row == null)
            {
                return Result<bool>.Fail("Invalid or unknown reset token.");
            }

            if (row.IsUsed || row.ExpiresDate < DateTime.UtcNow)
            {
                return Result<bool>.Fail("This reset link has expired or was already used.");
            }

            // Match current Login stub: store password plaintext in PasswordHash column
            _context.Database.ExecuteSqlCommand(
                @"UPDATE dbo.Users
SET PasswordHash = {0},
    PasswordChangedDate = SYSUTCDATETIME(),
    ModifiedDate = SYSUTCDATETIME(),
    MustChangePassword = 0
WHERE UserId = {1};",
                request.Password, row.UserId);

            _context.Database.ExecuteSqlCommand(
                @"UPDATE dbo.PasswordResetTokens
SET IsUsed = 1, UsedDate = SYSUTCDATETIME()
WHERE TokenId = {0};",
                row.TokenId);

            return Result<bool>.Ok(true);
        }

        private class PasswordResetTokenRow
        {
            public int TokenId { get; set; }
            public int UserId { get; set; }
            public string UserName { get; set; }
            public DateTime ExpiresDate { get; set; }
            public bool IsUsed { get; set; }
        }

        private Result<LoginResponseDto> CompleteLogin(User user)
        {

            var roles = LoadRoleCodes(user.UserId);

            var permissions = LoadPermissionCodes(user.UserId);



            if (roles.Any(r => string.Equals(r, "ADMIN", StringComparison.OrdinalIgnoreCase)))

            {

                var all = new HashSet<string>(permissions, StringComparer.OrdinalIgnoreCase) { "*" };

                permissions = all.ToArray();

            }



            var token = _jwtTokenService.GenerateToken(user.UserId.ToString(), user.UserName, roles);



            user.LastLoginAt = DateTime.UtcNow;

            try

            {

                _context.SaveChanges();

            }

            catch

            {

                // Legacy schema drift — do not fail login if audit timestamp write fails

            }



            var displayName = ((user.FirstName ?? string.Empty) + " " + (user.LastName ?? string.Empty)).Trim();

            if (string.IsNullOrEmpty(displayName))

            {

                displayName = user.UserName;

            }



            return Result<LoginResponseDto>.Ok(new LoginResponseDto

            {

                Token = token,

                UserId = user.UserId,

                UserName = user.UserName,

                Email = user.Email ?? user.UserName,

                DisplayName = displayName,

                Roles = roles,

                Permissions = permissions,

                HomeState = ResolveHomeState(roles),

                RequiresMfa = false

            });

        }



        private string[] LoadRoleCodes(int userId)

        {

            return _context.Database.SqlQuery<string>(

                @"SELECT r.RoleCode

                  FROM dbo.UserRoles ur

                  INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId

                  WHERE ur.UserId = @p0

                    AND r.IsActive = 1

                    AND (ur.ExpiresDate IS NULL OR ur.ExpiresDate > SYSUTCDATETIME())

                  ORDER BY r.RoleCode",

                userId).ToArray();

        }



        private string[] LoadPermissionCodes(int userId)

        {

            return _context.Database.SqlQuery<string>(

                @"SELECT DISTINCT p.PermissionCode

                  FROM dbo.UserRoles ur

                  INNER JOIN dbo.RolePermissions rp ON rp.RoleId = ur.RoleId

                  INNER JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId

                  INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId

                  WHERE ur.UserId = @p0

                    AND r.IsActive = 1

                    AND (ur.ExpiresDate IS NULL OR ur.ExpiresDate > SYSUTCDATETIME())

                  ORDER BY p.PermissionCode",

                userId).ToArray();

        }



        internal static string ResolveHomeState(IEnumerable<string> roles)

        {

            var set = new HashSet<string>(

                (roles ?? Enumerable.Empty<string>()).Where(r => !string.IsNullOrWhiteSpace(r)),

                StringComparer.OrdinalIgnoreCase);



            if (set.Contains("ADMIN")) return "app.dashboard.executive";

            if (set.Contains("UNDERWRITER")) return "app.dashboard.underwriter";

            if (set.Contains("ADJUSTER")) return "app.dashboard.claims";

            if (set.Contains("BROKER_USER")) return "app.dashboard.broker";

            if (set.Contains("BILLING")) return "app.billing.invoices";

            if (set.Contains("CSR")) return "app.dashboard.workQueue";

            if (set.Contains("READONLY")) return "app.dashboard.executive";

            return "app.dashboard.underwriter";

        }

    }

}


