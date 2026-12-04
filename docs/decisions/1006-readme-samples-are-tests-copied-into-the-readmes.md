# 1006. The readme samples are tests that MarkdownSnippets copies into the readmes

- **Status:** Accepted
- **Date:** 2026-12-04
- **Deciders:** @polewskm (maintainer)

## Context

The C# samples in `README.md` and the package readmes, which nuget.org shows, are code a reader copies, and nothing
checks that they compile or match the code.
[#50](https://github.com/NCodeGroup/Collections.Providers/issues/50) asks for samples that build.

## Decision

- Each sample is a passing xUnit test in `tests/NCode.LiveCollections.Tests/ReadmeSamplesTests.cs`, between
  `// begin-snippet: <Name>` and `// end-snippet`.
- MarkdownSnippets.Tool, pinned in `.config/dotnet-tools.json`, copies each sample into the readme in place. The
  manifest sits there, with `"rollForward": false`, because `build/dod.ps1`, CI's cache key and
  `copilot-setup-steps.yml` look there
  ([ADR-0148](project-template/0148-csharp-is-formatted-in-the-gate-and-files-carry-the-spdx-header.md)).
  `mdsnippets.json` sets `InPlaceOverwrite`, no header, no snippet links, and excludes `.claude/worktrees` and
  `artifacts`. Its markers are HTML comments, which nuget.org doesn't show
  ([ADR-0061](project-template/0061-a-librarys-package-readmes-and-project-list-are-template-owned-blocks.md)).
- `build/Assert-Markdown.ps1` fails when a readme differs from its test, and `-Fix` copies the samples in.
- `build/Test-AssertMarkdown.ps1` proves that check.
- `build/gate.ps1` runs both, then `build/dod.ps1`, as
  [ADR-0117](project-template/0117-one-definition-of-done-gates-every-change.md) has a project wrap the Definition of
  Done for a stage of its own. CI and the Landing section's `gate` run it.
- The scripts are PowerShell 7, glue around `dotnet` commands, as
  [ADR-0021](project-template/0021-tooling-is-written-in-nodejs-then-go-then-powershell.md) orders.

## Options considered

- Samples kept by hand. Rejected: nothing checks them.
- `.source.md` files that mdsnippets renders into the readmes. Rejected: a package's readme is the `README.md` beside its
  project file, and two files per readme drift.
- A Node.js script that copies the snippets. Rejected: it re-implements MarkdownSnippets.
- MarkdownSnippets in place, with a check that restores the files (chosen).

## Consequences

- A sample changes in the test file, then `./build/Assert-Markdown.ps1 -Fix` copies it into the readmes.
- The gate fails on a readme edited by hand.
- A sample can't call the network, so the polling test proves construction, not refresh.
- The template's `ci.yml` and `AGENTS.md` changes merge with this project's `gate.ps1` line on a template update.
- The documentation site's samples are [#51](https://github.com/NCodeGroup/Collections.Providers/issues/51).

## References

- [#50](https://github.com/NCodeGroup/Collections.Providers/issues/50)
- `build/gate.ps1`, `build/Assert-Markdown.ps1`, `build/Test-AssertMarkdown.ps1`,
  `tests/NCode.LiveCollections.Tests/ReadmeSamplesTests.cs`
- [ADR-0021](project-template/0021-tooling-is-written-in-nodejs-then-go-then-powershell.md),
  [ADR-0061](project-template/0061-a-librarys-package-readmes-and-project-list-are-template-owned-blocks.md),
  [ADR-0117](project-template/0117-one-definition-of-done-gates-every-change.md),
  [ADR-0148](project-template/0148-csharp-is-formatted-in-the-gate-and-files-carry-the-spdx-header.md)
