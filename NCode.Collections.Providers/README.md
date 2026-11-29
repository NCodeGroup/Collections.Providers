# NCode.Collections.Providers

Default implementations for dynamic, change-aware collection providers: static, observable, composite and periodic polling data sources with automatic change notifications through `IChangeToken`, and dependency injection integration with Microsoft.Extensions.DependencyInjection.

## Installation

```shell
dotnet add package NCode.Collections.Providers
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

ChangeToken.OnChange(provider.GetChangeToken, () =>
{
    var updatedItems = provider.Collection;
});
```

## More

- [Repository and documentation](https://github.com/NCodeGroup/Collections.Providers): the observable, composite and periodic polling data sources, with examples.
- [Changelog](https://github.com/NCodeGroup/Collections.Providers/blob/main/CHANGELOG.md): what changed in each release.
- [License](https://github.com/NCodeGroup/Collections.Providers/blob/main/LICENSE.txt): Apache-2.0.
