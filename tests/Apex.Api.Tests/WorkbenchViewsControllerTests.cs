using Apex.Api.Controllers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class WorkbenchViewsControllerTests
    {
        private WorkbenchViewsController _controller;

        [TestInitialize]
        public void SetUp()
        {
            _controller = ApiTestHelpers.CreateController<WorkbenchViewsController>();
        }

        [TestMethod]
        public void GetRecord_RejectsInvalidId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetRecord("customer", 0),
                "Invalid entity id.");
        }

        [TestMethod]
        public void GetRecord_RejectsUnsupportedType()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetRecord("invoice", 1),
                "Unsupported entity type.");
        }

        [TestMethod]
        public void GetRelated_RejectsInvalidId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetRelated("policy", -1),
                "Invalid entity id.");
        }

        [TestMethod]
        public void GetRelated_RejectsUnsupportedType()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetRelated("document", 5),
                "Unsupported entity type.");
        }

        [TestMethod]
        public void GetActivity_RejectsInvalidId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetActivity("claim", 0),
                "Invalid entity id.");
        }

        [TestMethod]
        public void GetActivity_RejectsUnsupportedType()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.GetActivity("brokers", 2),
                "Unsupported entity type.");
        }
    }
}
