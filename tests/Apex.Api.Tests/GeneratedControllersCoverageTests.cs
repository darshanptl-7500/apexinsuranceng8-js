using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web.Http;
using Apex.Api.Controllers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class GeneratedControllersCoverageTests
    {
        private static readonly Type[] ControllerTypes = typeof(HealthController).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract
                && t.Namespace == "Apex.Api.Controllers.Generated"
                && typeof(ApiController).IsAssignableFrom(t)
                && t.GetConstructor(Type.EmptyTypes) != null)
            .OrderBy(t => t.Name)
            .ToArray();

        [TestMethod]
        public void AllGeneratedControllers_AreDiscoverable()
        {
            Assert.IsTrue(ControllerTypes.Length >= 80, "Expected generated controllers, found " + ControllerTypes.Length);
        }

        [TestMethod]
        public void AllGeneratedControllers_GetById_Create_Delete_Covered()
        {
            foreach (var type in ControllerTypes)
            {
                var controller = (ApiController)Activator.CreateInstance(type);
                ApiTestHelpers.WireController(controller);

                var getById = type.GetMethod("GetById", new[] { typeof(int) });
                var create = type.GetMethod("Create", new[] { typeof(Dictionary<string, object>) });
                var delete = type.GetMethod("Delete", new[] { typeof(int) });
                Assert.IsNotNull(getById, type.Name + " missing GetById");
                Assert.IsNotNull(create, type.Name + " missing Create");
                Assert.IsNotNull(delete, type.Name + " missing Delete");

                var bad = (IHttpActionResult)getById.Invoke(controller, new object[] { 0 });
                ApiTestHelpers.AssertBadRequestMessage(bad, "Invalid id");

                var ok = ApiTestHelpers.Execute((IHttpActionResult)getById.Invoke(controller, new object[] { 3 }));
                Assert.AreEqual(HttpStatusCode.OK, ok.StatusCode, type.Name + " GetById");

                var createBad = (IHttpActionResult)create.Invoke(controller, new object[] { null });
                ApiTestHelpers.AssertBadRequestMessage(createBad, "Body required");

                var created = ApiTestHelpers.Execute((IHttpActionResult)create.Invoke(controller,
                    new object[] { new Dictionary<string, object> { { "name", "x" } } }));
                Assert.AreEqual(HttpStatusCode.Created, created.StatusCode, type.Name + " Create");

                var deleted = ApiTestHelpers.Execute((IHttpActionResult)delete.Invoke(controller, new object[] { 9 }));
                Assert.AreEqual(HttpStatusCode.NoContent, deleted.StatusCode, type.Name + " Delete");
            }
        }
    }
}
