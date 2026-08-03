using System.Reflection;
using FluentAssertions;
using NetArchTest.Rules;

namespace Apex.Architecture.Tests;

/// <summary>
/// D-05: dependency direction Api → Infrastructure → Application → Domain.
/// Any regression fails these facts and therefore the PR gate defined in plan 01-06.
/// </summary>
public class LayerDependencyRules
{
    private static readonly Assembly Domain         = typeof(Apex.Domain.AssemblyMarker).Assembly;
    private static readonly Assembly Application    = typeof(Apex.Application.AssemblyMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(Apex.Infrastructure.AssemblyMarker).Assembly;
    private static readonly Assembly Api            = typeof(Apex.Api.AssemblyMarker).Assembly;
    private static readonly Assembly Yarp           = typeof(Apex.Yarp.AssemblyMarker).Assembly;

    [Fact]
    public void Domain_should_not_depend_on_Application_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(Domain)
            .Should()
            .NotHaveDependencyOnAny("Apex.Application", "Apex.Infrastructure", "Apex.Api", "Apex.Yarp")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Application_should_only_depend_on_Domain_among_solution_projects()
    {
        var result = Types.InAssembly(Application)
            .Should()
            .NotHaveDependencyOnAny("Apex.Infrastructure", "Apex.Api", "Apex.Yarp")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Infrastructure_may_depend_on_Domain_and_Application_but_not_Api()
    {
        var result = Types.InAssembly(Infrastructure)
            .Should()
            .NotHaveDependencyOnAny("Apex.Api", "Apex.Yarp")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Api_controllers_must_not_reference_Infrastructure_types_directly()
    {
        var api = Types.InAssembly(Api)
            .That().ResideInNamespace("Apex.Api.Controllers");

        // No controllers exist in phase 1 (the Api is a Serilog + /healthz bootstrap); the rule is
        // encoded so it fires the moment any controller is added by a later phase.
        var result = api.Should()
            .NotHaveDependencyOn("Apex.Infrastructure")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Domain_must_not_reference_EntityFrameworkCore()
    {
        var result = Types.InAssembly(Domain)
            .Should()
            .NotHaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Application_must_not_reference_EntityFrameworkCore()
    {
        var result = Types.InAssembly(Application)
            .Should()
            .NotHaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    [Fact]
    public void Yarp_must_not_reference_any_domain_assembly()
    {
        // D-06: Apex.Yarp is a pure reverse-proxy host — never links business assemblies.
        var result = Types.InAssembly(Yarp)
            .Should()
            .NotHaveDependencyOnAny("Apex.Domain", "Apex.Application", "Apex.Infrastructure", "Apex.Api")
            .GetResult();
        result.IsSuccessful.Should().BeTrue(FailingTypes(result));
    }

    private static string FailingTypes(TestResult r) =>
        r.FailingTypes is null ? string.Empty : string.Join(", ", r.FailingTypes.Select(t => t.FullName));
}
