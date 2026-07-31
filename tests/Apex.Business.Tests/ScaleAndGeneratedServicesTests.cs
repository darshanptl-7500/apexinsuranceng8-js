using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Apex.Business.Services.Generated;
using Apex.Business.Services.Scale;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Apex.Business.Tests
{
    [TestClass]
    public class ScaleServicesCoverageTests
    {
        private static readonly Type[] ServiceTypes = typeof(CommissionRuleService).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract
                && t.Namespace == "Apex.Business.Services.Scale"
                && t.GetConstructor(Type.EmptyTypes) != null)
            .OrderBy(t => t.Name)
            .ToArray();

        [TestMethod]
        public void AllScaleServices_AreDiscoverable()
        {
            Assert.IsTrue(ServiceTypes.Length >= 100, "Expected many scale services, found " + ServiceTypes.Length);
        }

        [TestMethod]
        public void AllScaleServices_GetAndSearch_ReturnStubPayloads()
        {
            foreach (var type in ServiceTypes)
            {
                var instance = Activator.CreateInstance(type);
                var get = type.GetMethod("Get", BindingFlags.Instance | BindingFlags.Public);
                var search = type.GetMethod("Search", BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(get, type.Name + " missing Get");
                Assert.IsNotNull(search, type.Name + " missing Search");

                var got = get.Invoke(instance, new object[] { 42 });
                Assert.IsNotNull(got, type.Name + " Get returned null");

                var list = search.Invoke(instance, new object[] { "acme" }) as IEnumerable;
                Assert.IsNotNull(list, type.Name + " Search returned null");
                Assert.IsTrue(list.Cast<object>().Any(), type.Name + " Search empty");
            }
        }
    }

    [TestClass]
    public class GeneratedServicesCoverageTests
    {
        private static readonly Type[] ServiceTypes = typeof(IntegrationJobsService).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract
                && t.Namespace == "Apex.Business.Services.Generated"
                && t.Name.EndsWith("Service")
                && t.GetConstructor(Type.EmptyTypes) != null)
            .OrderBy(t => t.Name)
            .ToArray();

        [TestMethod]
        public void AllGeneratedServices_AreDiscoverable()
        {
            Assert.IsTrue(ServiceTypes.Length >= 70, "Expected generated services, found " + ServiceTypes.Length);
        }

        [TestMethod]
        public void AllGeneratedServices_GetRejectsInvalidId_AndSearchReturnsRows()
        {
            foreach (var type in ServiceTypes)
            {
                var instance = Activator.CreateInstance(type);
                var get = type.GetMethod("Get", new[] { typeof(int) });
                var search = type.GetMethod("Search", new[] { typeof(string), typeof(int), typeof(int) });
                Assert.IsNotNull(get, type.Name + " missing Get(int)");
                Assert.IsNotNull(search, type.Name + " missing Search");

                var bad = get.Invoke(instance, new object[] { 0 });
                Assert.IsFalse((bool)bad.GetType().GetProperty("Success").GetValue(bad), type.Name + " should fail id<=0");

                var ok = get.Invoke(instance, new object[] { 7 });
                Assert.IsTrue((bool)ok.GetType().GetProperty("Success").GetValue(ok), type.Name + " should succeed id>0");

                var rows = search.Invoke(instance, new object[] { "q", 1, 5 });
                Assert.IsTrue((bool)rows.GetType().GetProperty("Success").GetValue(rows), type.Name + " Search failed");
                var data = rows.GetType().GetProperty("Data").GetValue(rows) as ICollection;
                Assert.IsNotNull(data, type.Name + " Search data null");
                Assert.IsTrue(data.Count > 0, type.Name + " Search empty");
            }
        }
    }
}
