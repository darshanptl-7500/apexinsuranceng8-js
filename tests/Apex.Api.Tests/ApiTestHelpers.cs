using System.Net;
using System.Net.Http;
using System.Threading;
using System.Web.Http;
using System.Web.Http.Results;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace Apex.Api.Tests
{
    internal static class ApiTestHelpers
    {
        public static T CreateController<T>() where T : ApiController, new()
        {
            return WireController(new T());
        }

        public static T WireController<T>(T controller) where T : ApiController
        {
            var config = new HttpConfiguration();
            var request = new HttpRequestMessage();
            request.SetConfiguration(config);
            controller.Configuration = config;
            controller.Request = request;
            return controller;
        }

        public static HttpResponseMessage Execute(IHttpActionResult result)
        {
            Assert.IsNotNull(result);
            return result.ExecuteAsync(CancellationToken.None).Result;
        }

        public static JObject ReadJson(HttpResponseMessage response)
        {
            Assert.IsNotNull(response.Content);
            var json = response.Content.ReadAsStringAsync().Result;
            return JObject.Parse(json);
        }

        public static void AssertBadRequestMessage(IHttpActionResult result, string expectedMessage)
        {
            var bad = result as BadRequestErrorMessageResult;
            Assert.IsNotNull(bad, "Expected BadRequestErrorMessageResult, got " + result.GetType().Name);
            Assert.AreEqual(expectedMessage, bad.Message);
        }

        public static void AssertOkStatus(IHttpActionResult result)
        {
            var response = Execute(result);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
