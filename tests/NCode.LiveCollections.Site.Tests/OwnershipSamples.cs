// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;

namespace NCode.LiveCollections.Site.Tests;

public sealed class OwnershipSamples
{
    [Fact]
    public async Task OwnsSingleSource_WhenTheProviderIsDisposed_DisposesTheSource()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        // begin-snippet: OwnsSingleSource
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var observable = new ObservableCollection<string> { "alpha" };
        var dataSource = dataSourceFactory.CreateObservable(observable);

        // Without owns, a provider owns the sources it is given, so it disposes the source.
        var provider = providerFactory.Create(items => items.ToList(), dataSource);

        await provider.DisposeAsync();
        // end-snippet

        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    [Fact]
    public async Task SharedSourcesStayOpen_WhenTheProviderIsDisposed_LeavesTheSourcesReadable()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        // begin-snippet: SharedSourcesStayOpen
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var firstItems = new ObservableCollection<string> { "alpha" };
        var secondItems = new ObservableCollection<string> { "beta" };
        using var first = dataSourceFactory.CreateObservable(firstItems);
        using var second = dataSourceFactory.CreateObservable(secondItems);

        // Sources you dispose yourself are passed with owns: false, so the provider leaves them open.
        var provider = providerFactory.Create(items => items.ToList(), dataSources: [first, second], owns: false);

        await provider.DisposeAsync();

        var stillReadable = first.Collection.Concat(second.Collection).ToList();
        // end-snippet

        Assert.Equal(["alpha", "beta"], stillReadable);
    }

    [Fact]
    public async Task OwnedItems_WhenTheProviderIsDisposed_DisposesTheItems()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        // begin-snippet: OwnedItems
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var connection = new Connection();

        // With disposeItems: true the static source disposes its items, and the provider owns the source.
        var dataSource = dataSourceFactory.CreateStatic([connection], disposeItems: true);
        var provider = providerFactory.Create(items => items.ToList(), dataSource);

        await provider.DisposeAsync();
        // end-snippet

        Assert.True(connection.IsDisposed);
    }

    [Fact]
    public void DisposeSynchronously_WhenTheContainerIsDisposed_DisposesTheProviderAndItsSource()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        services.AddSingleton<ICollectionProvider<string, IReadOnlyList<string>>>(serviceProvider =>
        {
            var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
            var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

            return providerFactory.Create<string, IReadOnlyList<string>>(
                items => items.ToList(),
                dataSourceFactory.CreateStatic(["alpha"])
            );
        });

        // begin-snippet: DisposeSynchronously
        var serviceProvider = services.BuildServiceProvider();
        var provider = serviceProvider.GetRequiredService<ICollectionProvider<string, IReadOnlyList<string>>>();
        var items = provider.Collection;

        // A container disposed synchronously, with Dispose() or a using statement, disposes the provider and the
        // source it owns. No DisposeAsync is needed.
        serviceProvider.Dispose();
        // end-snippet

        Assert.Equal(["alpha"], items);
        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    private sealed class Connection : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }
}
