using FluentAssertions;

namespace Apex.Application.Tests;

public class SmokeTests
{
    [Fact]
    public void AssemblyMarker_IsInApplicationAssembly()
    {
        typeof(Apex.Application.AssemblyMarker).Assembly.GetName().Name
            .Should().Be("Apex.Application");
    }
}
