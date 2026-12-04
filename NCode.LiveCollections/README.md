<!-- template:package-header -->
# NCode.Collections.Providers

[![CI](https://github.com/NCodeGroup/Collections.Providers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Collections.Providers/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FCollections.Providers%2Fmain%2FNCode.Collections.Providers%2FNCode.Collections.Providers.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Collections.Providers#supportedframeworks-body-tab) [![License](https://img.shields.io/github/license/NCodeGroup/Collections.Providers)](https://github.com/NCodeGroup/Collections.Providers/blob/main/LICENSE.txt)
<!-- /template:package-header -->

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
