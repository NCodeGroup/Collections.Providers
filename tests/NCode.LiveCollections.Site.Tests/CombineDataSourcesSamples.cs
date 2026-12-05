// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.LiveCollections.Site.Tests;

public sealed class CombineDataSourcesSamples
{
    [Fact]
    public async Task CombineDataSources_WhenAnObservableSourceChanges_RebuildsTheCombinedCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        // begin-snippet: CombineDataSources
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var a = dataSourceFactory.CreateStatic(["alpha"]);
        var b = dataSourceFactory.CreateStatic(["beta"]);

        var observable = new ObservableCollection<string> { "gamma" };
        using var c = dataSourceFactory.CreateObservable(observable);

        await using var provider = providerFactory.Create(
            items => items.ToList(),
            dataSources: [a, b, c]
        );

        var before = provider.Collection;

        observable.Add("delta");

        var after = provider.Collection;
        // end-snippet

        Assert.Equal(["alpha", "beta", "gamma"], before);
        Assert.Equal(["alpha", "beta", "gamma", "delta"], after);
    }

    [Fact]
    public async Task CustomCombineFunc_WhenSourcesOverlap_RemovesDuplicates()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        var a = dataSourceFactory.CreateStatic(["alpha", "beta"]);
        var b = dataSourceFactory.CreateStatic(["beta", "gamma"]);

        // begin-snippet: CustomCombineFunc
        await using var combined = dataSourceFactory.CreateComposite(
            [a, b],
            owns: true,
            new CompositeCollectionDataSourceOptions<string>
            {
                CombineFunc = sources => sources.SelectMany(s => s).Distinct(),
            }
        );

        var items = combined.Collection.ToList();
        // end-snippet

        Assert.Equal(["alpha", "beta", "gamma"], items);
    }

    [Fact]
    public async Task ProviderAsDataSource_WhenTheInnerSourceChanges_ReachesTheOuterCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        // begin-snippet: ProviderAsDataSource
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var observable = new ObservableCollection<string> { "alpha" };
        var source = dataSourceFactory.CreateObservable(observable);

        // A provider is a data source, whatever its collection type, so it feeds another provider as it is.
        var inner = providerFactory.Create(items => items.ToImmutableArray(), source);

        // The outer provider owns the inner one by default, so disposing it disposes the inner provider and its source.
        await using var outer = providerFactory.Create(items => items.ToList(), inner);

        var before = outer.Collection;

        observable.Add("beta");

        var after = outer.Collection;
        // end-snippet

        Assert.Equal(["alpha"], before);
        Assert.Equal(["alpha", "beta"], after);

        await outer.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => inner.Collection);
        Assert.Throws<ObjectDisposedException>(() => source.Collection);
    }
}
