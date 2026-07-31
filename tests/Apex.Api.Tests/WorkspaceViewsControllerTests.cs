using Apex.Api.Controllers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Api.Tests
{
    [TestClass]
    public class WorkspaceViewsControllerTests
    {
        private WorkspaceViewsController _controller;

        [TestInitialize]
        public void SetUp()
        {
            _controller = ApiTestHelpers.CreateController<WorkspaceViewsController>();
        }

        [TestMethod]
        public void UpsertRecent_RequiresEntityTypeAndId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.UpsertRecent(new WorkspaceViewsController.WorkspaceItemRequest { EntityType = null, EntityId = 0 }),
                "entityType and entityId are required.");
        }

        [TestMethod]
        public void UpsertRecent_RejectsUnsupportedType()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.UpsertRecent(new WorkspaceViewsController.WorkspaceItemRequest { EntityType = "widget", EntityId = 10 }),
                "entityType and entityId are required.");
        }

        [TestMethod]
        public void AddFavorite_RequiresEntityTypeAndId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.AddFavorite(new WorkspaceViewsController.WorkspaceItemRequest()),
                "entityType and entityId are required.");
        }

        [TestMethod]
        public void RemoveFavorite_RejectsInvalidKey()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.RemoveFavorite("widget", 1),
                "Invalid favorite key.");
        }

        [TestMethod]
        public void IsFavorite_RejectsInvalidId()
        {
            ApiTestHelpers.AssertBadRequestMessage(
                _controller.IsFavorite("customer", 0),
                "Invalid favorite key.");
        }
    }
}
