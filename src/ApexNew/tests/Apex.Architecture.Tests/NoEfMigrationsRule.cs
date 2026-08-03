using System.IO;
using FluentAssertions;

namespace Apex.Architecture.Tests;

/// <summary>
/// CLAUDE.md Guardrail 2: the Azure SQL schema is authoritative in <c>database/</c>.
/// EF Core code must NOT call <c>EnsureCreated</c>, <c>EnsureCreatedAsync</c>, or
/// <c>Database.Migrate</c>. This rule fails the build the moment such a call appears
/// anywhere under <c>src/ApexNew/</c> (excluding this test file itself and this test project,
/// which references the tokens as string literals).
/// </summary>
public class NoEfMigrationsRule
{
    private static readonly string[] Forbidden =
    {
        "EnsureCreated",
        "EnsureCreatedAsync",
        "Database.Migrate"
    };

    [Fact]
    public void No_source_may_call_EnsureCreated_or_Migrate()
    {
        var solutionRoot = FindSolutionRoot();
        var files = Directory.EnumerateFiles(solutionRoot, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            // Skip this test project entirely — it names the forbidden tokens as string literals.
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}Apex.Architecture.Tests{Path.DirectorySeparatorChar}"));

        foreach (var file in files)
        {
            var content = File.ReadAllText(file);
            foreach (var token in Forbidden)
            {
                content.Should().NotContain(token,
                    $"{file} must not call {token} (Guardrail 2 — schema authoritative in /database/)");
            }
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
