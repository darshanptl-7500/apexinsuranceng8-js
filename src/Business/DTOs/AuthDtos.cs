namespace Apex.Business.DTOs

{

    public class LoginRequestDto

    {

        public string UserName { get; set; }

        public string Password { get; set; }

        public bool RememberMe { get; set; }

        public string Domain { get; set; }

    }



    public class LoginResponseDto

    {

        public string Token { get; set; }

        public string UserName { get; set; }

        public string Email { get; set; }

        public string DisplayName { get; set; }

        public int UserId { get; set; }

        public string[] Roles { get; set; }

        public string[] Permissions { get; set; }

        /// <summary>ui-router state name for post-login landing.</summary>

        public string HomeState { get; set; }

        public bool RequiresMfa { get; set; }

        public string ChallengeId { get; set; }

    }



    public class MfaEnrollRequestDto

    {

        public string UserName { get; set; }

    }



    public class MfaEnrollResponseDto

    {

        public string Secret { get; set; }

        public string QrCodeUrl { get; set; }

        public string ChallengeId { get; set; }

    }



    public class MfaChallengeDto

    {

        public string ChallengeId { get; set; }

        public string DeliveryMethod { get; set; }

        public string MaskedDestination { get; set; }

        public int TtlSeconds { get; set; }

    }



    public class MfaVerifyRequestDto

    {

        public string ChallengeId { get; set; }

        public string Code { get; set; }

        public bool IsBackupCode { get; set; }

    }



    public class MfaResendRequestDto

    {

        public string ChallengeId { get; set; }

    }



    public class PasswordResetRequestDto

    {

        public string Identifier { get; set; }

        public string DeliveryMethod { get; set; }

        public string CaptchaToken { get; set; }

        public string CaptchaAnswer { get; set; }

    }



    public class PasswordResetValidationDto

    {

        public bool Valid { get; set; }

        public bool Expired { get; set; }

        public string UserName { get; set; }

    }



    public class PasswordResetConfirmDto

    {

        public string Token { get; set; }

        public string Password { get; set; }

        public string ConfirmPassword { get; set; }

    }

}


