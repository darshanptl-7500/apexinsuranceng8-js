using FluentAssertions;

namespace Apex.Infrastructure.Tests;

public class SmokeTests
{
    [Fact]
    public void AssemblyMarker_IsInInfrastructureAssembly()
    {
        typeof(Apex.Infrastructure.AssemblyMarker).Assembly.GetName().Name
            .Should().Be("Apex.Infrastructure");
    }
}
