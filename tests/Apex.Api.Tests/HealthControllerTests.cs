using System.Net;
using System.Web.Http;
using Apex.Api.Controllers;
using Apex.Common.Constants;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class HealthControllerTests
    {
        private HealthController _controller;

        [TestInitialize]
        public void SetUp()
        {
            _controller = ApiTestHelpers.CreateController<HealthController>();
        }

        [TestMethod]
        public void Get_ReturnsHealthyPayload()
        {
            var response = ApiTestHelpers.Execute(_controller.Get());
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual("healthy", (string)body["status"]);
            Assert.AreEqual(AppConstants.ApplicationName, (string)body["application"]);
            Assert.IsNotNull(body["version"]);
            Assert.IsNotNull(body["timestampUtc"]);
        }

        [TestMethod]
        public void Ready_ReturnsReadyTrue()
        {
            var response = ApiTestHelpers.Execute(_controller.Ready());
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            var body = ApiTestHelpers.ReadJson(response);
            Assert.AreEqual(true, (bool)body["ready"]);
        }

        [TestMethod]
        public void Controller_HasAnonymousHealthRoutePrefix()
        {
            var route = typeof(HealthController).GetCustomAttributes(typeof(RoutePrefixAttribute), false);
            Assert.AreEqual(1, route.Length);
            Assert.AreEqual("api/health", ((RoutePrefixAttribute)route[0]).Prefix);

            var allow = typeof(HealthController).GetCustomAttributes(typeof(AllowAnonymousAttribute), false);
            Assert.AreEqual(1, allow.Length);
        }
    }
}
