using FluentAssertions;

namespace Apex.Domain.Tests;

public class SmokeTests
{
    [Fact]
    public void AssemblyMarker_IsInDomainAssembly()
    {
        typeof(Apex.Domain.AssemblyMarker).Assembly.GetName().Name
            .Should().Be("Apex.Domain");
    }
}
