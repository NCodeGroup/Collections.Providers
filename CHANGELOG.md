# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Public API tracking with `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`.
- `CONTRIBUTING.md`, `SECURITY.md`, `docs/decisions/` and the `build/dod.ps1` Definition of Done gate.

### Changed

- Updated from project-template v0.41.0 to v0.61.2: build settings, analyzers, CI, Dependabot configuration and agent workflow files. The public API is unchanged and is now tracked in `PublicAPI.Shipped.txt`.
- `AssemblyVersion` now moves only with the major version (`<major>.0.0.0`) instead of following the package version, so a 1.x release keeps the assembly identity 1.0.0.0.
- Updated from project-template v0.61.2 to v0.145.1, recording the contribution policy `curated`: issues and discussion are welcome, and code is by invitation while the design settles, as `CONTRIBUTING.md` and `README.md` say ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- Package and assembly versions come from `version.json` through Nerdbank.GitVersioning, and each pack is validated against the published 1.0.0 packages ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- Each package carries a readme of its own, so nuget.org shows the package's usage instead of the repository's README ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- `README.md` opens with the template's header and follows the .NET library layout, and the solution is `NCode.Collections.Providers.slnx` ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).
- `GOVERNANCE.md` names the maintainer and the owners, `ROADMAP.md` lists the plans for the next twelve months and what is ruled out, and `docs/assurance-case.md` states the security requirements, the threat model, the design principles and the weaknesses they counter ([#33](https://github.com/NCodeGroup/Collections.Providers/issues/33)).

### Fixed

- The packages carry their description and tags again: the `project.props` files that set them were imported by no project ([#25](https://github.com/NCodeGroup/Collections.Providers/issues/25)).

### Security

- `main.yml` pins every action it uses by full commit SHA ([#33](https://github.com/NCodeGroup/Collections.Providers/issues/33)).

## [1.0.0] - 2026-01-19

Initial release.

[Unreleased]: https://github.com/NCodeGroup/Collections.Providers/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/NCodeGroup/Collections.Providers/releases/tag/v1.0.0
