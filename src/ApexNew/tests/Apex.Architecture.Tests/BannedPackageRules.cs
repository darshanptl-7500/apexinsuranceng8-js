using System.IO;
using FluentAssertions;

namespace Apex.Architecture.Tests;

/// <summary>
/// D-05 / CLAUDE.md §Stack Constraints: fails the build if a banned package sneaks back into any
/// source csproj under <c>src/ApexNew/</c> (excluding the <c>tests/</c> tree). Runs as a plain
/// file scan so it works even when a banned package is not restored — the test does NOT need to
/// reference the offending assembly.
/// </summary>
public class BannedPackageRules
{
    private static readonly string[] BannedTokens =
    {
        "NLog", "Unity.", "Unity\"", "Newtonsoft.Json", "EntityFramework\"",
        "Microsoft.AspNet.", "Microsoft.Owin", "RabbitMQ.Client"
    };

    [Fact]
    public void No_csproj_under_srcApexNew_may_reference_banned_packages()
    {
        var solutionRoot = FindSolutionRoot();
        var csprojFiles = Directory
            .EnumerateFiles(solutionRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToArray();

        csprojFiles.Should().NotBeEmpty("expected source projects under {0}", solutionRoot);

        foreach (var proj in csprojFiles)
        {
            var content = File.ReadAllText(proj);
            foreach (var token in BannedTokens)
            {
                content.Should().NotContain(token,
                    $"banned package token '{token}' must not appear in {proj}");
            }
        }
    }

    [Fact]
    public void Directory_Packages_props_root_must_not_reference_banned_packages()
    {
        var solutionRoot = FindSolutionRoot();
        var propsPath = Path.Combine(solutionRoot, "Directory.Packages.props");
        File.Exists(propsPath).Should().BeTrue("expected Central Package Management file at {0}", propsPath);

        var content = File.ReadAllText(propsPath);
        foreach (var token in BannedTokens)
        {
            content.Should().NotContain(token,
                $"banned package token '{token}' must not appear in Directory.Packages.props");
        }
    }

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Apex.sln")))
        {
            dir = dir.Parent;
        }
        dir.Should().NotBeNull("Apex.sln not found walking up from test bin dir");
        return dir!.FullName;
    }
}
