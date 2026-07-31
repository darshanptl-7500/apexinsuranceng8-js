using Apex.Business.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class WorkbenchEntityTypesTests
    {
        [TestMethod]
        public void Normalize_MapsPluralAliases()
        {
            Assert.AreEqual("customer", WorkbenchEntityTypes.Normalize("Customers"));
            Assert.AreEqual("policy", WorkbenchEntityTypes.Normalize("POLICIES"));
            Assert.AreEqual("claim", WorkbenchEntityTypes.Normalize("claim"));
            Assert.AreEqual("submission", WorkbenchEntityTypes.Normalize("Submissions"));
            Assert.AreEqual("invoice", WorkbenchEntityTypes.Normalize("invoices"));
            Assert.AreEqual("document", WorkbenchEntityTypes.Normalize("Document"));
        }

        [TestMethod]
        public void Normalize_ReturnsNullForBlankOrUnknown()
        {
            Assert.IsNull(WorkbenchEntityTypes.Normalize(null));
            Assert.IsNull(WorkbenchEntityTypes.Normalize(" "));
            Assert.IsNull(WorkbenchEntityTypes.Normalize("broker"));
        }

        [TestMethod]
        public void IsSupportedWorkbenchType_OnlyPrimaryEntities()
        {
            Assert.IsTrue(WorkbenchEntityTypes.IsSupportedWorkbenchType("customer"));
            Assert.IsTrue(WorkbenchEntityTypes.IsSupportedWorkbenchType("Claims"));
            Assert.IsFalse(WorkbenchEntityTypes.IsSupportedWorkbenchType("invoice"));
            Assert.IsFalse(WorkbenchEntityTypes.IsSupportedWorkbenchType("document"));
            Assert.IsFalse(WorkbenchEntityTypes.IsSupportedWorkbenchType(null));
        }

        [TestMethod]
        public void StatusTone_MapsKnownStatuses()
        {
            Assert.AreEqual("success", WorkbenchEntityTypes.StatusTone("Active"));
            Assert.AreEqual("warning", WorkbenchEntityTypes.StatusTone("Pending"));
            Assert.AreEqual("danger", WorkbenchEntityTypes.StatusTone("Cancelled"));
            Assert.AreEqual("default", WorkbenchEntityTypes.StatusTone("Weird"));
            Assert.AreEqual("default", WorkbenchEntityTypes.StatusTone(null));
        }
    }
}
