using System;
using System.Collections.Generic;
using System.Net;
using Apex.Api.Controllers;
using Apex.Business.DTOs;
using Apex.Business.Services;
using Apex.Common.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class AuthControllerTests
    {
        [TestMethod]
        public void Ping_ReturnsOkPayload()
        {
            var controller = ApiTestHelpers.WireController(new AuthController(new StubAuthService()));
            var response = ApiTestHelpers.Execute(controller.Ping());
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual("ok", (string)body["status"]);
            Assert.AreEqual("Apex.Api.Auth", (string)body["service"]);
        }

        [TestMethod]
        public void Login_MapsServiceFailureToBadRequest()
        {
            var controller = ApiTestHelpers.WireController(new AuthController(new StubAuthService
            {
                LoginResult = Result<LoginResponseDto>.Fail("Invalid credentials")
            }));
            var response = ApiTestHelpers.Execute(controller.Login(new LoginRequestDto()));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual("Invalid credentials", (string)body["error"]);
        }

        [TestMethod]
        public void Login_MapsServiceSuccessToOk()
        {
            var controller = ApiTestHelpers.WireController(new AuthController(new StubAuthService
            {
                LoginResult = Result<LoginResponseDto>.Ok(new LoginResponseDto { UserName = "uw1" })
            }));
            var response = ApiTestHelpers.Execute(controller.Login(new LoginRequestDto { UserName = "uw1" }));
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        [TestMethod]
        public void GetCaptcha_ReturnsQuestion()
        {
            var controller = ApiTestHelpers.WireController(new AuthController(new StubAuthService()));
            var response = ApiTestHelpers.Execute(controller.GetCaptcha());
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var body = ApiTestHelpers.ReadJson(response);
            Assert.IsFalse(string.IsNullOrEmpty((string)body["question"]));
            Assert.IsFalse(string.IsNullOrEmpty((string)body["token"]));
        }

        private sealed class StubAuthService : IAuthService
        {
            public Result<LoginResponseDto> LoginResult { get; set; } =
                Result<LoginResponseDto>.Fail("not configured");

            public Result<LoginResponseDto> Login(LoginRequestDto request) => LoginResult;
            public Result<bool> ValidateCredentials(string userName, string password) => Result<bool>.Fail("n/a");
            public Result<MfaEnrollResponseDto> EnrollMfa(MfaEnrollRequestDto request) => Result<MfaEnrollResponseDto>.Fail("n/a");
            public Result<MfaChallengeDto> GetMfaChallenge(string challengeId) => Result<MfaChallengeDto>.Fail("n/a");
            public Result<LoginResponseDto> VerifyMfa(MfaVerifyRequestDto request) => Result<LoginResponseDto>.Fail("n/a");
            public Result<bool> ResendMfaCode(MfaResendRequestDto request) => Result<bool>.Fail("n/a");
            public Result<object> GetMfaStatus() => Result<object>.Fail("n/a");
            public Result<object> RequestPasswordReset(PasswordResetRequestDto request) => Result<object>.Fail("n/a");
            public Result<PasswordResetValidationDto> ValidateResetToken(string token) => Result<PasswordResetValidationDto>.Fail("n/a");
            public Result<bool> ConfirmPasswordReset(PasswordResetConfirmDto request) => Result<bool>.Fail("n/a");
        }
    }

    [TestClass]
    public class CustomersControllerTests
    {
        [TestMethod]
        public void GetById_ReturnsNotFoundFromService()
        {
            var id = Guid.NewGuid();
            var controller = ApiTestHelpers.WireController(new CustomersController(new StubCustomerService
            {
                GetByIdResult = Result<CustomerDto>.Fail("Customer not found.")
            }));
            var response = ApiTestHelpers.Execute(controller.GetById(id));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public void GetById_ReturnsCustomer()
        {
            var id = Guid.NewGuid();
            var controller = ApiTestHelpers.WireController(new CustomersController(new StubCustomerService
            {
                GetByIdResult = Result<CustomerDto>.Ok(new CustomerDto { Id = id, CompanyName = "Acme" })
            }));
            var response = ApiTestHelpers.Execute(controller.GetById(id));
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual("Acme", (string)body["CompanyName"]);
        }

        private sealed class StubCustomerService : ICustomerService
        {
            public Result<CustomerDto> GetByIdResult { get; set; }
            public Result<CustomerDto> GetById(Guid id) => GetByIdResult;
            public Result<CustomerDto> GetByCustomerNumber(string customerNumber) => Result<CustomerDto>.Fail("n/a");
            public Result<IList<CustomerDto>> Search(string nameFragment) => Result<IList<CustomerDto>>.Fail("n/a");
            public Result<Apex.Common.DTOs.PagedResultDto<CustomerDto>> SearchAdvanced(string q, string state, Guid? brokerId, int page, int pageSize)
                => Result<Apex.Common.DTOs.PagedResultDto<CustomerDto>>.Fail("n/a");
            public Result<CustomerDto> Create(CustomerDto dto) => Result<CustomerDto>.Fail("n/a");
            public Result<CustomerDto> Update(Guid id, CustomerDto dto) => Result<CustomerDto>.Fail("n/a");
            public Result<CustomerExportDto> Export(Guid id, string format) => Result<CustomerExportDto>.Fail("n/a");
            public Result<CustomerReferenceDataDto> GetReferenceData() => Result<CustomerReferenceDataDto>.Fail("n/a");
            public Result<bool> Suspend(Guid id) => Result<bool>.Fail("n/a");
            public Result<bool> Reactivate(Guid id) => Result<bool>.Fail("n/a");
            public Result<bool> SyncLegacy(Guid id) => Result<bool>.Fail("n/a");
        }
    }

    [TestClass]
    public class PoliciesControllerTests
    {
        [TestMethod]
        public void Bind_PropagatesServiceFailure()
        {
            var controller = ApiTestHelpers.WireController(new PoliciesController(new StubPolicyService
            {
                BindResult = Result<PolicyDto>.Fail("Policy cannot be bound in current status: Active")
            }));
            var response = ApiTestHelpers.Execute(controller.Bind(Guid.NewGuid()));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public void GetByNumber_ReturnsPolicy()
        {
            var controller = ApiTestHelpers.WireController(new PoliciesController(new StubPolicyService
            {
                ByNumberResult = Result<PolicyDto>.Ok(new PolicyDto { PolicyNumber = "POL-1" })
            }));
            var response = ApiTestHelpers.Execute(controller.GetByNumber("POL-1"));
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        private sealed class StubPolicyService : IPolicyService
        {
            public Result<PolicyDto> BindResult { get; set; }
            public Result<PolicyDto> ByNumberResult { get; set; }
            public Result<PolicyDto> GetByPolicyNumber(string policyNumber) => ByNumberResult;
            public Result<PolicyDto> GetById(Guid id) => Result<PolicyDto>.Fail("n/a");
            public Result<IList<PolicyDto>> GetByCustomerId(Guid customerId) => Result<IList<PolicyDto>>.Fail("n/a");
            public Result<IList<PolicyDto>> GetExpiringPolicies(int daysAhead) => Result<IList<PolicyDto>>.Fail("n/a");
            public Result<PolicyDto> BindPolicy(Guid policyId) => BindResult;
            public Result<PolicyDto> RenewPolicy(RenewalRequestDto request) => Result<PolicyDto>.Fail("n/a");
            public Result<PolicyDto> EndorsePolicy(EndorsementRequestDto request) => Result<PolicyDto>.Fail("n/a");
            public Result<PolicyDto> CancelPolicy(CancellationRequestDto request) => Result<PolicyDto>.Fail("n/a");
            public Result<decimal> CalculatePremium(Guid policyId) => Result<decimal>.Fail("n/a");
        }
    }

    [TestClass]
    public class ClaimsControllerTests
    {
        [TestMethod]
        public void CreateFnol_PropagatesPolicyMissing()
        {
            var controller = ApiTestHelpers.WireController(new ClaimsController(new StubClaimService
            {
                FnolResult = Result<ClaimDto>.Fail("Policy not found.")
            }));
            var response = ApiTestHelpers.Execute(controller.CreateFnol(new FnolRequestDto()));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public void ProcessPayment_PropagatesReserveFailure()
        {
            var controller = ApiTestHelpers.WireController(new ClaimsController(new StubClaimService
            {
                PaymentResult = Result<ClaimDto>.Fail("Payment exceeds available reserve.")
            }));
            var response = ApiTestHelpers.Execute(controller.ProcessPayment(new ClaimPaymentRequestDto()));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        private sealed class StubClaimService : IClaimService
        {
            public Result<ClaimDto> FnolResult { get; set; }
            public Result<ClaimDto> PaymentResult { get; set; }
            public Result<ClaimDto> GetById(Guid id) => Result<ClaimDto>.Fail("n/a");
            public Result<ClaimDto> CreateFnol(FnolRequestDto request) => FnolResult;
            public Result<ClaimDto> UpdateReserve(ReserveRequestDto request) => Result<ClaimDto>.Fail("n/a");
            public Result<ClaimDto> ProcessPayment(ClaimPaymentRequestDto request) => PaymentResult;
            public Result<IList<ClaimDto>> GetByCustomerId(Guid customerId) => Result<IList<ClaimDto>>.Fail("n/a");
        }
    }

    [TestClass]
    public class FeatureFlagsControllerTests
    {
        [TestMethod]
        public void GetByKey_DisablesUwRewriteBeta()
        {
            var controller = ApiTestHelpers.WireController(new FeatureFlagsController(null));
            var response = ApiTestHelpers.Execute(controller.GetByKey("uw-rewrite-beta"));
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(false, (bool)ApiTestHelpers.ReadJson(response)["enabled"]);
        }

        [TestMethod]
        public void Create_RequiresKey()
        {
            var controller = ApiTestHelpers.WireController(new FeatureFlagsController(null));
            ApiTestHelpers.AssertBadRequestMessage(controller.Create(null), "Flag key is required.");
            ApiTestHelpers.AssertBadRequestMessage(
                controller.Create(new Dictionary<string, object>()),
                "Flag key is required.");
        }

        [TestMethod]
        public void Update_RequiresPayload()
        {
            var controller = ApiTestHelpers.WireController(new FeatureFlagsController(null));
            ApiTestHelpers.AssertBadRequestMessage(controller.Update("x", null), "Flag payload required.");
        }
    }

    [TestClass]
    public class SearchControllerTests
    {
        [TestMethod]
        public void SaveSearch_RequiresPayload()
        {
            var controller = ApiTestHelpers.WireController(new SearchController(null, null));
            ApiTestHelpers.AssertBadRequestMessage(controller.SaveSearch(null), "Saved search payload required.");
        }

        [TestMethod]
        public void DeleteSavedSearch_ReturnsDeletedFlag()
        {
            var controller = ApiTestHelpers.WireController(new SearchController(null, null));
            var response = ApiTestHelpers.Execute(controller.DeleteSavedSearch("abc"));
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual(true, (bool)body["deleted"]);
            Assert.AreEqual("abc", (string)body["id"]);
        }
    }
}
