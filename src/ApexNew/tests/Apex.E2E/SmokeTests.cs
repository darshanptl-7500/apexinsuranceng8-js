using FluentAssertions;
using Microsoft.Playwright;

namespace Apex.E2E;

/// <summary>
/// Foundation smoke — asserts the deployed staging slot responds. D-17: E2E runs against the
/// deployed staging slot, NOT against a WebApplicationFactory host.
/// </summary>
[Trait("Category", "Smoke")]
[Trait("Feature", "Foundation")]
public sealed class SmokeTests : IAsyncLifetime
{
    private IPlaywright? _pw;
    private IBrowser? _browser;

    public async Task InitializeAsync()
    {
        _pw = await Playwright.CreateAsync();
        _browser = await _pw.Chromium.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }
        _pw?.Dispose();
    }

    [Fact]
    public async Task Healthz_returns_ok()
    {
        var context = await _browser!.NewContextAsync();
        var page = await context.NewPageAsync();
        var response = await page.GotoAsync($"{PlaywrightConfig.BaseUrl}/healthz");
        response.Should().NotBeNull();
        response!.Ok.Should().BeTrue();
    }
}
