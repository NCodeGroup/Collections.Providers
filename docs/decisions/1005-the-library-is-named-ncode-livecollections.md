# 1005. The library is named NCode.LiveCollections

- **Status:** Accepted
- **Date:** 2026-12-04
- **Deciders:** @polewskm (maintainer)
- **Amends:** 1001, 1002, 1003

## Context

The packages `NCode.Collections.Providers` and `NCode.Collections.Providers.Abstractions` are named for one of their types, the collection provider, not for what a consumer gets: one collection built from several data sources that stays current, rebuilt whenever a source's `IChangeToken` signals. A NuGet package ID can't be renamed: a new name is a new package ID, and nuget.org can deprecate an old ID and name its alternate package. 2.0.0 breaks consumers already ([ADR-1002](1002-version-2-targets-only-supported-lts-and-renames-the-polling-delegates.md)).

## Decision

From 2.0.0 the library is NCode.LiveCollections.

1. The packages are `NCode.LiveCollections` and `NCode.LiveCollections.Abstractions`. Their assemblies and project folders, the test project `NCode.LiveCollections.Tests`, the solution `NCode.LiveCollections.slnx` and the `InternalsVisibleTo` attribute take the same name.
2. The namespaces are `NCode.LiveCollections`, `NCode.LiveCollections.DataSources` and `NCode.LiveCollections.PeriodicPolling`. Type names don't change.
3. The registration extension is `AddLiveCollections()`.
4. The repository is `NCodeGroup/LiveCollections`, and the nuget.org trusted publishing policy [ADR-1001](1001-packages-are-published-through-the-templates-publish-workflow-and-trusted-publishing.md) describes names it, so the repository is renamed before that policy is created.
5. The README, the package readmes and the package descriptions open with what the name leaves out: the library combines several data sources into one collection and rebuilds it whenever their `IChangeToken`s signal.
6. The new package IDs have no package validation baseline until nuget.org lists 2.0.0. A maintainer then sets 2.0.0
   as the baseline ([ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md)),
   and from then on the workflow
   [ADR-0150](project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md)
   describes raises it after each release.
7. Once 2.0.0 is published, both old IDs are deprecated on nuget.org as legacy, each naming its `NCode.LiveCollections` counterpart as the alternate package.
8. The documentation site is served at `https://livecollections.ncode.io/`, the host
   [ADR-1003](1003-narrative-guides-are-served-at-collections-providers-ncode-io.md)'s rule gives for the new package
   ID, and its `site.url` is `https://livecollections.ncode.io`.

## Options considered

- Keep `NCode.Collections.Providers`: no break, but the name keeps describing an internal type instead of the outcome.
- Rename the types as well, such as `ICollectionProvider<TItem, TCollection>`: a larger break that makes no type clearer; the types keep their names.
- Rename in a later major version: consumers take a second break. Renaming with 2.0.0 makes it the only one.

## Consequences

- Consumers change their package references, `using` directives and the `AddCollectionProviders()` call once, in 2.0.0; the changelog lists each mapping.
- The 1.x packages stay on nuget.org, deprecated, so existing builds keep restoring them.
- Links to the old repository name keep working through GitHub's redirect once the repository is renamed.

## References

- [#55](https://github.com/NCodeGroup/LiveCollections/issues/55)
- [ADR-1001](1001-packages-are-published-through-the-templates-publish-workflow-and-trusted-publishing.md), [ADR-1002](1002-version-2-targets-only-supported-lts-and-renames-the-polling-delegates.md), [ADR-1003](1003-narrative-guides-are-served-at-collections-providers-ncode-io.md)
- [ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md), [ADR-0150](project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md)
- [Deprecating packages on nuget.org](https://learn.microsoft.com/nuget/nuget-org/deprecate-packages)
