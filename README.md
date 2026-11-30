<!-- template:readme-header -->
<p align="center">
  <img src="NCodeGroup.png" alt="NCode Group" width="96" height="96">
</p>

<h1 align="center">NCode.Collections.Providers</h1>

<p align="center">
  A .NET library for building dynamic, change-aware collection providers that aggregate multiple data sources with automatic change notifications.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/NCode.Collections.Providers/"><img alt="NuGet version" src="https://img.shields.io/nuget/v/NCode.Collections.Providers?logo=nuget"></a>
  <a href="https://www.nuget.org/packages/NCode.Collections.Providers/"><img alt="NuGet downloads" src="https://img.shields.io/nuget/dt/NCode.Collections.Providers?logo=nuget"></a>
  <a href="https://github.com/NCodeGroup/Collections.Providers/actions/workflows/ci.yml?query=branch%3Amain"><img alt="CI" src="https://github.com/NCodeGroup/Collections.Providers/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://www.nuget.org/packages/NCode.Collections.Providers#supportedframeworks-body-tab"><img alt="Target framework" src="https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FCollections.Providers%2Fmain%2FNCode.Collections.Providers%2FNCode.Collections.Providers.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4"></a>
  <a href="LICENSE.txt"><img alt="License" src="https://img.shields.io/github/license/NCodeGroup/Collections.Providers"></a>
  <a href="https://scorecard.dev/viewer/?uri=github.com/NCodeGroup/Collections.Providers"><img alt="OpenSSF Scorecard" src="https://api.scorecard.dev/projects/github.com/NCodeGroup/Collections.Providers/badge"></a>
</p>
<!-- /template:readme-header -->

Issues and discussion are welcome, and code is by invitation while the design settles, as [CONTRIBUTING.md](CONTRIBUTING.md) says.

A collection provider gives consumers one collection built from several data sources, and an `IChangeToken` that signals when any of them changes, so the collection is rebuilt only when its data does. Data sources can be static, wrap an `ObservableCollection<T>`, combine other sources, or poll an external system such as an API, a database or a file.

## Installation

```shell
dotnet add package NCode.Collections.Providers
```

Or for abstractions only:

```shell
dotnet add package NCode.Collections.Providers.Abstractions
```

## Quick start

Register the factories, create a data source and aggregate it in a provider:

```csharp
services.AddCollectionProviders();

var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
var dataSource = dataSourceFactory.CreateStatic(new[] { "item1", "item2", "item3" });

var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();
var provider = providerFactory.Create(
    collectionFactory: items => items.ToList(),
    dataSource: dataSource
);

var items = provider.Collection;
```

## Usage

### Core Abstractions (`NCode.Collections.Providers.Abstractions`)

- **`ICollectionDataSource<T>`** - Interface for data sources that provide a collection of items with change token support
- **`ICollectionProvider<TItem, TCollection>`** - Interface for providers that aggregate multiple data sources into a unified collection
- **`ISupportChangeToken`** - Interface for objects that support change notification via `IChangeToken`
- **`INullChangeToken`** - Marker interface for change tokens that never signal changes

### Data Source Implementations (`NCode.Collections.Providers`)

- **Static Data Source** - Wraps an immutable collection that never changes
- **Observable Data Source** - Wraps an `ObservableCollection<T>` with automatic change notifications when items are added, removed, or modified
- **Composite Data Source** - Aggregates multiple data sources into a single unified collection with consolidated change notifications
- **Periodic Polling Data Source** - Periodically fetches data from external sources (APIs, databases, files) with configurable refresh intervals and error handling

### Factory Interfaces

- **`ICollectionDataSourceFactory`** - Creates data source instances for different scenarios
- **`ICollectionProviderFactory`** - Creates collection provider instances that aggregate data sources

### Change Token Support

- Automatic propagation of change notifications from data sources to consumers
- Lazy initialization of change tokens for efficiency
- Thread-safe collection updates when changes are detected
- Support for additional change token producers beyond data sources (e.g., configuration changes)

### Dependency Injection Integration

- `AddCollectionProviders()` extension method for `IServiceCollection`
- Singleton registration of factories for optimal performance
- Support for DI-managed data source lifetimes

### Register Services

```csharp
services.AddCollectionProviders();
```

### Create a Static Data Source

```csharp
var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
var dataSource = factory.CreateStatic(new[] { "item1", "item2", "item3" });
```

### Create an Observable Data Source

```csharp
var observableCollection = new ObservableCollection<string>();
var dataSource = factory.CreateObservable(observableCollection);

// Changes to observableCollection will trigger change notifications
observableCollection.Add("new item");
```

### Create a Periodic Polling Data Source

```csharp
var dataSource = factory.CreatePeriodicPolling(
    state: httpClient,
    initialCollection: Array.Empty<User>(),
    refreshInterval: TimeSpan.FromMinutes(5),
    refreshCollectionAsync: async (client, current, ct) =>
    {
        var users = await client.GetFromJsonAsync<List<User>>("/api/users", ct);
        return RefreshCollectionResultFactory.Changed(users);
    },
    handleExceptionAsync: async (ex, ct) =>
    {
        logger.LogError(ex.SourceException, "Failed to refresh users");
    }
);
```

### Create a Collection Provider

```csharp
var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();
var provider = providerFactory.Create(
    collectionFactory: items => items.ToList(),
    dataSources: serviceProvider.GetServices<ICollectionDataSource<User>>()
);

// Access the aggregated collection
var users = provider.Collection;

// Subscribe to changes
ChangeToken.OnChange(provider.GetChangeToken, () =>
{
    Console.WriteLine("Collection changed!");
    var updatedUsers = provider.Collection;
});
```

## Target Frameworks

The packages target the .NET LTS releases listed in each project file's `TargetFrameworks`, as the target framework badge above shows.

## Release Notes
* v1.0.0 - Initial release

## Project

<!-- template:readme-project -->
- [Issues](https://github.com/NCodeGroup/Collections.Providers/issues): report a bug or ask for a feature.
- [CONTRIBUTING.md](CONTRIBUTING.md): how to set up, build, test and propose a change.
- [SECURITY.md](SECURITY.md): how to report a vulnerability privately.
- [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [GOVERNANCE.md](GOVERNANCE.md) and [ROADMAP.md](ROADMAP.md): how we work together, who decides, and where the project is going.
- [docs/architecture.md](docs/architecture.md) and [docs/assurance-case.md](docs/assurance-case.md): how the project is built, and why it meets its security requirements.
- [docs/decisions/](docs/decisions/README.md): the decisions behind the design, the project's and the template's.
- [docs/replies.md](docs/replies.md): the replies the maintainers post to people outside the project.
- `CHANGELOG.md`: in the Keep a Changelog format, what the product does until its first stable release, and what changed in each release from then on. The first plan creates it.
- [LICENSE.txt](LICENSE.txt): the license.
<!-- /template:readme-project -->

- [CHANGELOG.md](CHANGELOG.md): what changed in each release, in the Keep a Changelog format.

## License

Licensed under the Apache License, Version 2.0. See [LICENSE.txt](LICENSE.txt) for details.
