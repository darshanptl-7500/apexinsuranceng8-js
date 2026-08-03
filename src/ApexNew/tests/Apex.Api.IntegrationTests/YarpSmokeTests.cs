using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Apex.Api.IntegrationTests;

/// <summary>
/// Boots <c>Apex.Yarp</c> via <see cref="WebApplicationFactory{TEntryPoint}"/> anchored to
/// <see cref="Apex.Yarp.AssemblyMarker"/> (Program is inaccessible from another project without
/// InternalsVisibleTo). Asserts <c>/healthz</c> returns 200 — no upstream cluster required.
/// </summary>
[Trait("Category", "Integration")]
public sealed class YarpSmokeTests(WebApplicationFactory<Apex.Yarp.AssemblyMarker> factory)
    : IClassFixture<WebApplicationFactory<Apex.Yarp.AssemblyMarker>>
{
    [Fact]
    public async Task Yarp_healthz_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri("/healthz", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
