# NCode.Collections.Providers.Abstractions

Abstractions for building dynamic, change-aware collection providers: interfaces for collection data sources with change token support, collection providers that aggregate several data sources, and the factory contracts that create static, observable, composite and periodic polling data sources.

Reference this package from a library that consumes or implements collection providers; an application adds [NCode.Collections.Providers](https://www.nuget.org/packages/NCode.Collections.Providers/), which carries the implementations.

## Installation

```shell
dotnet add package NCode.Collections.Providers.Abstractions
```

## Quick start

Implement a data source of your own; its change token signals when its collection changes:

```csharp
public sealed class MyDataSource : ICollectionDataSource<string>
{
    private readonly CancellationTokenSource _changed = new();

    public IEnumerable<string> Collection { get; } = new[] { "item1", "item2" };

    public IChangeToken GetChangeToken() => new CancellationChangeToken(_changed.Token);
}
```

## The Abstractions

- `ICollectionDataSource<T>`: a source of items with change token support.
- `ICollectionProvider<TItem, TCollection>`: aggregates several data sources into one collection.
- `ISupportChangeToken`: an object that signals changes through `IChangeToken`.
- `INullChangeToken`: a change token that never signals.
- `ICollectionDataSourceFactory` and `ICollectionProviderFactory`: create data sources and providers.

## More

- [Repository and documentation](https://github.com/NCodeGroup/Collections.Providers): usage of every data source, with examples.
- [Changelog](https://github.com/NCodeGroup/Collections.Providers/blob/main/CHANGELOG.md): what changed in each release.
- [License](https://github.com/NCodeGroup/Collections.Providers/blob/main/LICENSE.txt): Apache-2.0.
