# Roadmap

What NCode.LiveCollections intends to do over the next year. Open issues hold the detail and the current state; this page
is the direction. It is reviewed at least once a year and when a release changes it.

## Scope

NCode.LiveCollections covers what [README.md](README.md) describes. A feature outside that starts as an issue, where the
maintainers say whether it fits.

## Next Twelve Months

- **Supported .NET only.** Keep every target an LTS release Microsoft supports, and move to each new LTS before the
  one it replaces reaches its end of support
  ([ADR-0155](docs/decisions/project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md)).
- **Decisions left from the template upgrade.** Settle the decisions
  [#24](https://github.com/NCodeGroup/LiveCollections/issues/24) lists, among them how the packages reach
  nuget.org.
- **Supply chain.** Keep external inputs pinned and current
  ([ADR-0008](docs/decisions/project-template/0008-external-inputs-are-pinned-and-kept-current.md)), with each new
  version waiting out its cooldown
  ([ADR-0009](docs/decisions/project-template/0009-new-dependency-versions-wait-a-cooldown.md)), and raise the OpenSSF
  Scorecard score where the repository controls it
  ([ADR-0020](docs/decisions/project-template/0020-github-projects-are-scored-by-openssf-scorecard.md)).
- **OpenSSF Best Practices.** Keep the passing level the project holds as
  [project 17486](https://www.bestpractices.dev/projects/17486), and reach silver, which needs a second owner for
  continuity ([GOVERNANCE.md](GOVERNANCE.md#continuity),
  [docs/best-practices-badge.md](docs/best-practices-badge.md#where-it-stands)).

## Not Planned

- A target framework on a .NET Standard Term Support release: the packages target only LTS releases Microsoft supports
  ([ADR-0155](docs/decisions/project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md)).
- Pull requests from outside the maintainers that no maintainer asked for: code is by invitation while the design
  settles, and issues and discussion are welcome, as [CONTRIBUTING.md](CONTRIBUTING.md) says.

Nothing else is ruled out: a feature outside the [Scope](#scope) starts as an issue, where the maintainers say whether
it fits.
