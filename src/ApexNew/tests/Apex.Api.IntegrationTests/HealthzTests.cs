using System.Net;
using System.Net.Http.Json;
using Apex.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace Apex.Api.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class HealthzTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Healthz_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri("/healthz", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["status"].Should().Be("ok");
    }
}
