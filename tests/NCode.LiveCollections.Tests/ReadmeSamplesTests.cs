#region Copyright Preamble

// Copyright @ 2024 NCode Group
//
//    Licensed under the Apache License, Version 2.0 (the "License");
//    you may not use this file except in compliance with the License.
//    You may obtain a copy of the License at
//
//        http://www.apache.org/licenses/LICENSE-2.0
//
//    Unless required by applicable law or agreed to in writing, software
//    distributed under the License is distributed on an "AS IS" BASIS,
//    WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//    See the License for the specific language governing permissions and
//    limitations under the License.

#endregion

using System.Collections.ObjectModel;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Tests;

public class ReadmeSamplesTests
{
    #region QuickStart Tests

    [Fact]
    public async Task QuickStart_BuildsTheCollectionFromTheStaticDataSource()
    {
        var services = new ServiceCollection();

        // begin-snippet: QuickStart
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();

        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var dataSource = dataSourceFactory.CreateStatic(["item1", "item2", "item3"]);

        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();
        await using var provider = providerFactory.Create(
            collectionFactory: items => items.ToList(),
            dataSource: dataSource
        );

        var items = provider.Collection;

        using var subscription = ChangeToken.OnChange(provider.GetChangeToken, () =>
        {
            var updatedItems = provider.Collection;
        });
        // end-snippet

        Assert.Equal(["item1", "item2", "item3"], items);
    }

    #endregion

    #region RegisterServices Tests

    [Fact]
    public async Task RegisterServices_RegistersTheFactories()
    {
        var services = new ServiceCollection();

        // begin-snippet: RegisterServices
        services.AddLiveCollections();
        // end-snippet

        await using var serviceProvider = services.BuildServiceProvider();
        Assert.IsType<DefaultCollectionDataSourceFactory>(serviceProvider.GetRequiredService<ICollectionDataSourceFactory>());
        Assert.IsType<DefaultCollectionProviderFactory>(serviceProvider.GetRequiredService<ICollectionProviderFactory>());
    }

    #endregion

    #region CreateStatic Tests

    [Fact]
    public async Task CreateStatic_HoldsTheGivenItems()
    {
        await using var serviceProvider = new ServiceCollection().AddLiveCollections().BuildServiceProvider();

        // begin-snippet: CreateStaticDataSource
        var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var dataSource = factory.CreateStatic(["item1", "item2", "item3"]);
        // end-snippet

        Assert.Equal(["item1", "item2", "item3"], dataSource.Collection);
    }

    #endregion

    #region CreateObservable Tests

    [Fact]
    public void CreateObservable_WhenItemIsAdded_SignalsTheChangeToken()
    {
        var factory = new DefaultCollectionDataSourceFactory();

        // begin-snippet: CreateObservableDataSource
        var observableCollection = new ObservableCollection<string>();
        using var dataSource = factory.CreateObservable(observableCollection);

        // Changes to observableCollection will trigger change notifications
        var changeToken = dataSource.GetChangeToken();
        observableCollection.Add("new item");
        // end-snippet

        Assert.True(changeToken.HasChanged);
        Assert.Equal(["new item"], dataSource.Collection);
    }

    #endregion

    #region CreatePeriodicPolling Tests

    [Fact]
    public async Task CreatePeriodicPolling_StartsWithTheInitialCollection()
    {
        var factory = new DefaultCollectionDataSourceFactory();
        using var httpClient = new HttpClient();

        // begin-snippet: CreatePeriodicPollingDataSource
        await using var dataSource = factory.CreatePeriodicPolling(
            state: httpClient,
            initialCollection: Array.Empty<User>(),
            refreshInterval: TimeSpan.FromMinutes(5),
            refreshCollectionAsync: async (client, current, ct) =>
            {
                var users = await client.GetFromJsonAsync<List<User>>("/api/users", ct);
                return users is null
                    ? RefreshCollectionResultFactory.Unchanged<User>()
                    : RefreshCollectionResultFactory.Changed(users);
            },
            handleExceptionAsync: (ex, ct) =>
            {
                Console.Error.WriteLine($"Failed to refresh users: {ex.SourceException.Message}");
                return ValueTask.CompletedTask;
            }
        );
        // end-snippet

        Assert.Empty(dataSource.Collection);
    }

    #endregion

    #region CreateCollectionProvider Tests

    [Fact]
    public async Task CreateCollectionProvider_AggregatesTheRegisteredDataSources()
    {
        var factory = new DefaultCollectionDataSourceFactory();
        await using var serviceProvider = new ServiceCollection()
            .AddLiveCollections()
            .AddSingleton(factory.CreateStatic<User>([new User(1, "Ada")]))
            .AddSingleton(factory.CreateStatic<User>([new User(2, "Grace")]))
            .BuildServiceProvider();

        // begin-snippet: CreateCollectionProvider
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();
        await using var provider = providerFactory.Create(
            collectionFactory: items => items.ToList(),
            dataSources: serviceProvider.GetServices<ICollectionDataSource<User>>()
        );

        // Access the aggregated collection
        var users = provider.Collection;

        // Subscribe to changes
        using var subscription = ChangeToken.OnChange(provider.GetChangeToken, () =>
        {
            Console.WriteLine("Collection changed!");
            var updatedUsers = provider.Collection;
        });
        // end-snippet

        Assert.Equal([new User(1, "Ada"), new User(2, "Grace")], users);
    }

    #endregion

    #region ImplementDataSource Tests

    [Fact]
    public void ImplementDataSource_ReturnsItsItems()
    {
        using var dataSource = new MyDataSource();

        Assert.Equal(["item1", "item2"], dataSource.Collection);
        Assert.False(dataSource.GetChangeToken().HasChanged);
    }

    #endregion

    public sealed record User(int Id, string Name);
}

// begin-snippet: ImplementDataSource
public sealed class MyDataSource : ICollectionDataSource<string>, IDisposable
{
    private CancellationTokenSource Changed { get; } = new();

    public IEnumerable<string> Collection { get; } = ["item1", "item2"];

    public IChangeToken GetChangeToken() => new CancellationChangeToken(Changed.Token);

    public void Dispose() => Changed.Dispose();
}
// end-snippet
