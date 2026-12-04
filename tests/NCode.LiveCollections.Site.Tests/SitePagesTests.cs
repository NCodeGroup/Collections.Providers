// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;

namespace NCode.LiveCollections.Site.Tests;

public sealed partial class SitePagesTests
{
    private const string SolutionFileName = "NCode.LiveCollections.slnx";

    private static readonly string BeginMarker = "// begin-" + "snippet: ";

    [GeneratedRegex(@"snippet=([A-Za-z0-9][A-Za-z0-9_.-]*)")]
    private static partial Regex SnippetKeyRegex();

    [GeneratedRegex(@"\]\((/[^)\s]*)\)")]
    private static partial Regex MarkdownLinkRegex();

    [GeneratedRegex("href=\"(/[^\"]*)\"")]
    private static partial Regex HrefRegex();

    [GeneratedRegex(@"link:[ \t]*(/\S*)")]
    private static partial Regex FrontmatterLinkRegex();

    [Fact]
    public void Pages_WhenTheyIncludeASample_NameARegionOfThisProject()
    {
        var root = RepositoryRoot();
        var defined = DefinedKeys(root);
        var failures = new List<string>();

        foreach (var page in PageFiles(root))
        {
            foreach (var key in SnippetKeyRegex().Matches(File.ReadAllText(page)).Select(match => match.Groups[1].Value))
            {
                if (!defined.Contains(key))
                {
                    failures.Add($"{RelativePath(root, page)} names the sample '{key}', which no region of the site tests defines.");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void Samples_WhenDefined_AreShownOnAPage()
    {
        var root = RepositoryRoot();
        var used = PageFiles(root)
            .SelectMany(page => SnippetKeyRegex().Matches(File.ReadAllText(page)).Select(match => match.Groups[1].Value))
            .ToHashSet(StringComparer.Ordinal);

        var failures = DefinedKeys(root)
            .Where(key => !used.Contains(key))
            .Select(key => $"The sample '{key}' is defined but no page shows it.")
            .ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void Guides_WhenWritten_HaveAPitfallsSection()
    {
        var root = RepositoryRoot();
        var guides = Path.Combine(root, "docs", "site", "guides");
        var failures = new List<string>();

        if (Directory.Exists(guides))
        {
            foreach (var guide in Directory.EnumerateFiles(guides, "*.mdx", SearchOption.TopDirectoryOnly))
            {
                var lines = File.ReadAllLines(guide);

                if (!lines.Contains("## Pitfalls", StringComparer.Ordinal))
                {
                    failures.Add($"{RelativePath(root, guide)} has no '## Pitfalls' heading.");
                }

                if (!lines.Contains("<Pitfalls>", StringComparer.Ordinal))
                {
                    failures.Add($"{RelativePath(root, guide)} has no '<Pitfalls>' block.");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void Pages_WhenTheyLinkWithinTheSite_LinkAnExistingPage()
    {
        var root = RepositoryRoot();
        var siteRoot = Path.Combine(root, "docs", "site");
        var failures = new List<string>();

        foreach (var page in PageFiles(root))
        {
            var text = File.ReadAllText(page);
            var targets = MarkdownLinkRegex().Matches(text)
                .Concat(HrefRegex().Matches(text))
                .Concat(FrontmatterLinkRegex().Matches(text))
                .Select(match => match.Groups[1].Value);

            foreach (var target in targets)
            {
                var hashIndex = target.IndexOf('#', StringComparison.Ordinal);
                var path = hashIndex < 0 ? target : target[..hashIndex];

                if (!path.EndsWith('/'))
                {
                    failures.Add($"{RelativePath(root, page)} links '{target}', which does not end with '/'.");
                    continue;
                }

                var relative = path.Trim('/');
                var exists = relative.Length == 0
                    ? File.Exists(Path.Combine(siteRoot, "index.mdx"))
                    : File.Exists(Path.Combine(siteRoot, relative + ".mdx")) ||
                      File.Exists(Path.Combine(siteRoot, relative, "index.mdx"));

                if (!exists)
                {
                    failures.Add($"{RelativePath(root, page)} links '{target}', which names no page.");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"No folder above '{AppContext.BaseDirectory}' holds {SolutionFileName}.");
    }

    private static string RelativePath(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    private static List<string> PageFiles(string root)
    {
        var siteRoot = Path.Combine(root, "docs", "site");

        return Directory.Exists(siteRoot)
            ? Directory.EnumerateFiles(siteRoot, "*.mdx", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList()
            : [];
    }

    private static HashSet<string> DefinedKeys(string root)
    {
        var projectRoot = Path.Combine(root, "tests", "NCode.LiveCollections.Site.Tests");
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var file in Directory.EnumerateFiles(projectRoot, "*.cs", SearchOption.AllDirectories))
        {
            var segments = Path.GetRelativePath(projectRoot, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (segments.Any(segment => segment is "bin" or "obj"))
            {
                continue;
            }

            foreach (var line in File.ReadAllLines(file))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith(BeginMarker, StringComparison.Ordinal))
                {
                    keys.Add(trimmed[BeginMarker.Length..].Trim());
                }
            }
        }

        return keys;
    }
}
