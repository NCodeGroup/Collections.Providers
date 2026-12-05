// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Tests;

public class DefaultRegistrationTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private static readonly ServiceProviderOptions ValidationOptions = new()
    {
        ValidateOnBuild = true,
        ValidateScopes = true,
    };

    #region AddLiveCollections Tests

    [Fact]
    public void AddLiveCollections_RegistersOnlyTheTimeProviderAndTheFactories()
    {
        var services = new ServiceCollection();

        services.AddLiveCollections();
        var serviceTypes = services.Select(descriptor => descriptor.ServiceType);

        Assert.Equal<Type>(
            [typeof(TimeProvider), typeof(ICollectionDataSourceFactory), typeof(ICollectionProviderFactory)],
            serviceTypes
        );
    }

    [Fact]
    public async Task AddLiveCollections_WhenNoTimeProviderIsRegistered_RegistersSystemTimeProvider()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider(ValidationOptions);

        var resolved = provider.GetRequiredService<TimeProvider>();

        Assert.Same(TimeProvider.System, resolved);
    }

    [Fact]
    public async Task AddLiveCollections_WhenTimeProviderIsRegistered_KeepsIt()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider(ValidationOptions);

        var resolved = provider.GetRequiredService<TimeProvider>();

        Assert.Same(time, resolved);
    }

    [Fact]
    public async Task AddLiveCollections_WhenTimeProviderIsRegistered_PollingSourcesTickOnIt()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider(ValidationOptions);
        var factory = provider.GetRequiredService<ICollectionDataSourceFactory>();
        using var refreshed = new SemaphoreSlim(0);
        var refreshInterval = TimeSpan.FromHours(1);
        var unchanged = RefreshCollectionResultFactory.Unchanged<string>();

        await using var dataSource = factory.CreatePeriodicPolling<string, object?>(
            state: null,
            initialCollection: [],
            refreshInterval: refreshInterval,
            refreshCollectionAsync: (_, _, _) =>
            {
                refreshed.Release();
                return ValueTask.FromResult(unchanged);
            }
        );

        time.Advance(refreshInterval);

        var signaled = await refreshed.WaitAsync(Deadline);

        Assert.True(signaled);
    }

    #endregion

    #region Synchronous Disposal Tests

    [Fact]
    public void BuildServiceProvider_WhenProviderOwnsStaticSource_DisposesThemSynchronously() =>
        AssertDisposedSynchronously(factory => factory.CreateStatic<int>([1, 2, 3]));

    [Fact]
    public void BuildServiceProvider_WhenProviderOwnsObservableSource_DisposesThemSynchronously() =>
        AssertDisposedSynchronously(factory => factory.CreateObservable<int>([1, 2, 3]));

    [Fact]
    public void BuildServiceProvider_WhenProviderOwnsCompositeSource_DisposesThemSynchronously() =>
        AssertDisposedSynchronously(factory => factory.CreateComposite<int>(
            [factory.CreateStatic<int>([1]), factory.CreateStatic<int>([2, 3])],
            owns: true
        ));

    [Fact]
    public void BuildServiceProvider_WhenProviderOwnsPollingSource_DisposesThemSynchronously() =>
        AssertDisposedSynchronously(factory => factory.CreatePeriodicPolling<int, object?>(
            state: null,
            initialCollection: [1, 2, 3],
            refreshInterval: TimeSpan.FromHours(1),
            refreshCollectionAsync: (_, _, _) => ValueTask.FromResult(RefreshCollectionResultFactory.Unchanged<int>())
        ));

    private static void AssertDisposedSynchronously(
        Func<ICollectionDataSourceFactory, IDisposableCollectionDataSource<int>> createDataSource
    )
    {
        IDisposableCollectionDataSource<int>? dataSource = null;
        var services = new ServiceCollection();
        services.AddLiveCollections();
        services.AddSingleton<ICollectionProvider<int, IReadOnlyList<int>>>(serviceProvider =>
        {
            dataSource = createDataSource(serviceProvider.GetRequiredService<ICollectionDataSourceFactory>());
            return serviceProvider
                .GetRequiredService<ICollectionProviderFactory>()
                .Create<int, IReadOnlyList<int>>(items => items.ToList(), dataSource);
        });
        var container = services.BuildServiceProvider(ValidationOptions);
        var provider = container.GetRequiredService<ICollectionProvider<int, IReadOnlyList<int>>>();
        Assert.Equal([1, 2, 3], provider.Collection);

        var exception = Record.Exception(container.Dispose);

        Assert.Null(exception);
        Assert.NotNull(dataSource);
        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    #endregion
}
