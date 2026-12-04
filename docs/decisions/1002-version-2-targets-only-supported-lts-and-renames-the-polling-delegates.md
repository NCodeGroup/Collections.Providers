# 1002. Version 2 targets only a supported LTS and renames the polling delegates

- **Status:** Accepted (amended by 1005)
- **Date:** 2026-12-04
- **Deciders:** @polewskm (maintainer)

## Context

The packages also target the older LTS, which is past its end of support and which
[ADR-0155](project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md) forbids
([#31](https://github.com/NCodeGroup/Collections.Providers/issues/31)).

`HandleExceptionAsyncDelegate` and `RefreshCollectionAsyncDelegate<TItem, TState>` in
`NCode.Collections.Providers.PeriodicPolling` carry a `SuppressMessage` for CA1711 only to keep their shipped names.

## Decision

2.0.0 breaks exactly these three things.

1. The older LTS's target framework goes, leaving the LTS the packages target.
2. The delegates are `HandleExceptionCallback` and `RefreshCollectionCallback<TItem, TState>`, in the same namespace,
   with the same signatures and parameter names (`refreshCollectionAsync`, `handleExceptionAsync`), and both
   suppressions go. `Callback` is the suffix the .NET Framework Design Guidelines give a delegate that isn't an event
   handler
   ([names of classes, structs and interfaces](https://learn.microsoft.com/dotnet/standard/design-guidelines/names-of-classes-structs-and-interfaces),
   read 2026-12-04).
3. The assembly version is `2.0.0.0` for every 2.x package, from `version.json`'s `{ "precision": "major" }`; the
   project sets no `AssemblyVersion`
   ([ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
   [ADR-0138](project-template/0138-package-versions-come-from-version-json-through-nerdbank-gitversioning.md)).

The renames ship with no `[Obsolete]` 1.x release first. That departs from ADR-0136's deprecate-then-remove rule for
these two types only: they are parameter types of `ICollectionDataSourceFactory.CreatePeriodicPolling`, so a second
name means a second interface member, and the next release is 2.0.0.

## Options considered

- Keep the names and the suppressions. Rejected: the analyzer's finding stays forever.
- `RefreshCollectionAsync` and `HandleExceptionAsync` as type names. Rejected: they clash with the private properties
  of `PeriodicPollingCollectionDataSource`.
- Set `AssemblyVersion` per release. Rejected: it forces binding redirects on minor upgrades.
- `HandleExceptionCallback` and `RefreshCollectionCallback<TItem, TState>` (chosen).

## Consequences

- [#49](https://github.com/NCodeGroup/Collections.Providers/issues/49) builds it and records the intended breaks
  against the 1.0.0 package validation baseline with the suppression file
  [ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md) describes.
- Consumers who name either delegate type rename it.

## References

- [#24](https://github.com/NCodeGroup/Collections.Providers/issues/24),
  [#31](https://github.com/NCodeGroup/Collections.Providers/issues/31),
  [#47](https://github.com/NCodeGroup/Collections.Providers/issues/47),
  [#49](https://github.com/NCodeGroup/Collections.Providers/issues/49)
- [ADR-0131](project-template/0131-public-api-is-tracked-and-evolves-compatibly.md),
  [ADR-0136](project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md),
  [ADR-0138](project-template/0138-package-versions-come-from-version-json-through-nerdbank-gitversioning.md),
  [ADR-0147](project-template/0147-packages-are-validated-against-the-last-published-package.md),
  [ADR-0155](project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md)
