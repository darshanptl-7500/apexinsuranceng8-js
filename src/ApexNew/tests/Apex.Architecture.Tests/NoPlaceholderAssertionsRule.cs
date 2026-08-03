using System.IO;
using FluentAssertions;

namespace Apex.Architecture.Tests;

/// <summary>
/// CLAUDE.md §Testing: placeholder assertions (<c>true.Should().BeTrue()</c> / <c>expect(true).toBe(true)</c>)
/// are banned. This test fails the build the moment one appears anywhere under <c>src/ApexNew/tests/</c>.
/// </summary>
public class NoPlaceholderAssertionsRule
{
    private static readonly string[] BannedFragments =
    {
        "true.Should().BeTrue()",
        "expect(true).toBe(true)"
    };

    [Fact]
    public void No_test_source_may_contain_placeholder_assertions()
    {
        var solutionRoot = FindSolutionRoot();
        var testsDir = Path.Combine(solutionRoot, "tests");
        Directory.Exists(testsDir).Should().BeTrue("expected tests directory under {0}", solutionRoot);

        var offenders = Directory.EnumerateFiles(testsDir, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(p => !p.EndsWith("NoPlaceholderAssertionsRule.cs", StringComparison.OrdinalIgnoreCase))
            .Where(p =>
            {
                var content = File.ReadAllText(p);
                return BannedFragments.Any(f => content.Contains(f));
            })
            .ToArray();

        offenders.Should().BeEmpty("placeholder assertions are banned by CLAUDE.md §Testing");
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
