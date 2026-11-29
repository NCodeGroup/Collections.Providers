# Architecture

How NCode.Collections.Providers is built. [assurance-case.md](assurance-case.md) explains why the design meets its security
requirements.

## Components

```mermaid
flowchart LR
    App[Application] -->|AddCollectionProviders| DI[Service collection]
    DI --> DSF[DefaultCollectionDataSourceFactory]
    DI --> PF[DefaultCollectionProviderFactory]
    DSF --> Static[StaticCollectionDataSource]
    DSF --> Observable[ObservableCollectionDataSource]
    DSF --> Composite[CompositeCollectionDataSource]
    DSF --> Polling[PeriodicPollingCollectionDataSource]
    PF --> Provider[CollectionProvider]
    Static & Observable & Composite & Polling -->|items and change token| Provider
    Provider -->|Collection and GetChangeToken| App
```

| Component | Role |
| --- | --- |
| `NCode.Collections.Providers.Abstractions` | The contracts: `ICollectionDataSource<T>`, `ICollectionProvider<TItem, TCollection>`, `ISupportChangeToken`, `INullChangeToken`, the two factory interfaces and the periodic polling delegates and results. |
| `NCode.Collections.Providers` | The default implementations of those contracts and their dependency injection registration. |
| `StaticCollectionDataSource<T>` | A data source over a collection that never changes; its change token never signals. |
| `ObservableCollectionDataSource<T>` | A data source over an `ObservableCollection<T>`, whose change token signals when items are added, removed, replaced or moved, or the collection is cleared. |
| `CompositeCollectionDataSource<T>` | Aggregates several data sources into one collection, with one change token that signals when any of them changes. |
| `PeriodicPollingCollectionDataSource<TItem, TState>` | Refreshes its collection on an interval from a delegate, such as a call to an API, a database or a file, and signals a change only when the refresh reports one; a delegate handles refresh errors. |
| `CollectionProvider<TItem, TCollection>` | Builds its collection from its data sources with a factory delegate, lazily, and rebuilds it when their change tokens signal. |
| `DefaultCollectionDataSourceFactory` and `DefaultCollectionProviderFactory` | Create the data sources and providers above, behind `ICollectionDataSourceFactory` and `ICollectionProviderFactory`. |
| `AddCollectionProviders()` | Registers both factories, and `NullChangeToken.Singleton` as `INullChangeToken`, as singletons in an `IServiceCollection`. |

## Design Rules

- Decisions the design rests on are recorded in [decisions/](decisions/README.md).
- Warnings are errors ([ADR-0100](decisions/project-template/0100-warnings-are-errors-in-every-project.md)), and
  disallowed APIs are banned at build time
  ([ADR-0102](decisions/project-template/0102-disallowed-apis-are-banned-at-build-time.md)).
- The public API is tracked and evolves compatibly
  ([ADR-0131](decisions/project-template/0131-public-api-is-tracked-and-evolves-compatibly.md)), and each package is
  validated against the last published package
  ([ADR-0147](decisions/project-template/0147-packages-are-validated-against-the-last-published-package.md)).

## Build and Release

CI runs the project's commands on every pull request
(`.github/workflows/ci.yml`). Releases are tagged when `AGENTS.md`'s Landing section sets `release: tag`, and published too with
`tag+release`, as
[ADR-0016](decisions/project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md)
records. The project's own workflow, `.github/workflows/main.yml`, publishes the packages to nuget.org.
