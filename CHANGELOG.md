# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Public API tracking with `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`.
- `CONTRIBUTING.md`, `SECURITY.md`, `docs/decisions/` and the `build/dod.ps1` Definition of Done gate.
- A dev container, `.devcontainer/devcontainer.json` and `.devcontainer/Dockerfile`, so a GitHub Codespace or VS Code's Dev Containers opens with PowerShell 7 and the .NET SDK installed ([ADR-0062](docs/decisions/project-template/0062-a-projects-dev-container-is-set-up-as-copilots-runner-is.md)).
- CI's `Markdown checks` job fails on a relative link or heading anchor in a tracked Markdown file that points nowhere, `dependency-review.yml` fails a pull request that adds a dependency with a known vulnerability of moderate severity or above, and `merge-gate.yml` checks the default branch's merge gate every week ([ADR-0064](docs/decisions/project-template/0064-the-merge-gate-keeps-defects-off-the-default-branch-and-is-held-to-that-all-the-time.md)).

### Changed

- Updated from project-template v0.41.0 to v0.61.2: build settings, analyzers, CI, Dependabot configuration and agent workflow files. The public API is unchanged and is now tracked in `PublicAPI.Shipped.txt`.
- `AssemblyVersion` now moves only with the major version (`<major>.0.0.0`) instead of following the package version, so a 1.x release keeps the assembly identity 1.0.0.0.
- Updated from project-template v0.61.2 to v0.145.1, recording the contribution policy `curated`: issues and discussion are welcome, and code is by invitation while the design settles, as `CONTRIBUTING.md` and `README.md` say ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- Package and assembly versions come from `version.json` through Nerdbank.GitVersioning, and each pack is validated against the published 1.0.0 packages ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- Each package carries a readme of its own, so nuget.org shows the package's usage instead of the repository's README ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- `README.md` opens with the template's header and follows the .NET library layout, and the solution is `NCode.Collections.Providers.slnx` ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- `GOVERNANCE.md` names the maintainer and the owners, `ROADMAP.md` lists the plans for the next twelve months and what is ruled out, and `docs/assurance-case.md` states the security requirements, the threat model, the design principles and the weaknesses they counter ([#33](https://github.com/NCodeGroup/Collections.Providers/issues/33)).
- Updated from project-template v0.145.1 to v0.153.0: agent workflow commands, decision records and CI; `AGENTS.md`'s Landing section names `merge: person`, so a person still merges every pull request.
- Each package readme opens with the template's header block, the package id with its CI, target framework and license badges, and `README.md`'s `## Project` list opens with the template's block; CI fails on a gap in either ([ADR-0061](docs/decisions/project-template/0061-a-librarys-package-readmes-and-project-list-are-template-owned-blocks.md)).
- `.github/workflows/code-review.yml` drops its commented ADR-0009 exception for the NCode Review v1.7.0 pin, which is past the three-day cooldown, and `ROADMAP.md` no longer lists that work ([#30](https://github.com/NCodeGroup/Collections.Providers/issues/30), [ADR-0009](docs/decisions/project-template/0009-new-dependency-versions-wait-a-cooldown.md)).
- Updated from project-template v0.153.0 to v0.154.1: agent workflow commands, decision records, CI and comment lines wrapped at 120 columns; `README.md`'s `## Project` list links `CHANGELOG.md`; the template's update script ends with the command that brings the repository's GitHub settings up to the template version, which derives the required checks from the repository's answers, Landing section and workflows ([ADR-0068](docs/decisions/project-template/0068-a-repositorys-answers-are-its-manifest-and-the-baseline-needs-only-its-name.md)).
- Updated from project-template v0.154.1 to v0.154.5: agent workflow commands, the template's update, plan-state and merge-gate scripts, and `codeql.yml`'s comment on why its language detection skips scripts in folders whose names start with a dot.
- Updated from project-template v0.154.5 to v0.156.0: agent workflow commands; `/run-epic` takes an epic in this repository from open to closed, one pass at a time; merge recommendations open with `Autopilot: ready to merge at <head commit>.`; and `/plan-template-update` and `/ship-plan` judge every open follow-up issue against a template update, so its pull request closes each one the update completes.
- Updated from project-template v0.156.0 to v0.158.0: agent workflow commands, decision records and the template's release and update scripts; Stop the Line leaves Dependabot's update jobs out of the default branch's runs ([ADR-0069](docs/decisions/project-template/0069-a-dependabot-update-job-doesnt-stop-the-line.md)), `/plan-template-update` takes a project-owned hunk an open follow-up deferred once its wait has passed, and `/run-epic` runs an epic in another repository and holds a story until its blocker's release is published ([ADR-0070](docs/decisions/project-template/0070-a-story-blocked-by-a-release-starts-once-the-release-is-published.md)).
- Updated from project-template v0.158.0 to v0.162.0: agent workflow commands, decision records, the template's release, plan-state, merge-gate and update scripts, and workflows; `code-review-auto-merge.yml` turns auto-merge on for an NCode Review pin bump only where the default branch's rules require a status check, `tag-release.yml` reads whether the repository is public through the REST API, a Claude Code cloud session's clone runs `.githooks/pre-push`, and Stop the Line counts a push workflow that never ran on a merge commit within two hours as failed ([ADR-0080](docs/decisions/project-template/0080-a-push-workflow-that-doesnt-run-on-a-merge-commit-stops-the-line.md)).
- Updated from project-template v0.162.0 to v0.165.0: agent workflow commands, decision records ADR-0081 to ADR-0086, and the template's release, plan-state, merge-gate and update scripts; each plan now writes its changelog entries to a file of its own in `changelog.d/` ([ADR-0081](docs/decisions/project-template/0081-changelog-entries-are-a-file-per-plan-and-the-merge-settles-the-version.md)), `codeql.yml` skips its jobs in a merge queue ([ADR-0084](docs/decisions/project-template/0084-a-merge-queues-codeql-run-analyzes-nothing.md)), and Stop the Line also counts a push workflow with no run on a merge commit two hours after it landed ([ADR-0080](docs/decisions/project-template/0080-a-push-workflow-that-doesnt-run-on-a-merge-commit-stops-the-line.md)).
- Updated from project-template v0.165.0 to v0.166.0: agent workflow commands, decision record ADR-0087, the template's release and update scripts, and the comments on the visibility step in `scorecard.yml`, `dependency-review.yml` and `tag-release.yml`; under `release: none`, `.template/Publish-Release.ps1 -Fold` also writes the changelog entry files no release published into `CHANGELOG.md`'s `## [Unreleased]`, and `-Notes <version> -OutFile <file>` writes a release's notes for a release made by hand ([ADR-0087](docs/decisions/project-template/0087-notes-come-from-publish-release-and-release-none-folds-every-entry-file.md)).

### Fixed

- The packages carry their description and tags again: the `project.props` files that set them were imported by no project ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).

### Security

- `main.yml` pins every action it uses by full commit SHA ([#33](https://github.com/NCodeGroup/Collections.Providers/issues/33)).

## [1.0.0] - 2026-01-19

Initial release.

[Unreleased]: https://github.com/NCodeGroup/Collections.Providers/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/NCodeGroup/Collections.Providers/releases/tag/v1.0.0
