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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Tests;

public class DefaultRegistrationTests
{
    #region AddLiveCollections Tests

    [Fact]
    public async Task AddLiveCollections_WhenNoTimeProviderIsRegistered_RegistersSystemTimeProvider()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider();

        Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public async Task AddLiveCollections_WhenTimeProviderIsRegistered_KeepsIt()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider();

        Assert.Same(time, provider.GetRequiredService<TimeProvider>());
    }

    [Fact]
    public async Task AddLiveCollections_WhenTimeProviderIsRegistered_PollingSourcesTickOnIt()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<ICollectionDataSourceFactory>();
        using var refreshed = new SemaphoreSlim(0);

        await using var dataSource = factory.CreatePeriodicPolling<string, object?>(
            state: null,
            initialCollection: [],
            refreshInterval: TimeSpan.FromHours(1),
            refreshCollectionAsync: (_, _, _) =>
            {
                refreshed.Release();
                return ValueTask.FromResult(RefreshCollectionResultFactory.Unchanged<string>());
            }
        );

        time.Advance(TimeSpan.FromHours(1));

        Assert.True(await refreshed.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    #endregion
}
