// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.Time.Testing;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Site.Tests;

public sealed class PollingSamples
{
    [Fact]
    public async Task PollRemoteSource_WhenTheRemoteDataChanges_RebuildsTheCollection()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var refreshInterval = TimeSpan.FromMinutes(5);
        var directory = new UserDirectory();

        // begin-snippet: PollRemoteSource
        await using var dataSource = factory.CreatePeriodicPolling<string, UserDirectory>(
            state: directory,
            initialCollection: [],
            refreshInterval: refreshInterval,
            refreshCollectionAsync: async (source, current, ct) =>
            {
                var users = await source.GetUsersAsync(ct) ?? current;
                return RefreshCollectionResults.ChangedIfDifferent(current, users);
            },
            handleExceptionAsync: (ex, ct) =>
            {
                Console.Error.WriteLine($"Failed to refresh users: {ex.SourceException.Message}");
                return ValueTask.CompletedTask;
            }
        );
        // end-snippet

        await using var provider = providerFactory.Create(items => items.ToList(), dataSource, owns: false);
        Assert.Empty(provider.Collection);

        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = ChangeToken.OnChange(provider.GetChangeToken, () => changed.TrySetResult());

        directory.Users = ["ada", "grace"];
        time.Advance(refreshInterval);
        var timeout = TimeSpan.FromSeconds(5);
        await changed.Task.WaitAsync(timeout);

        Assert.Equal(["ada", "grace"], provider.Collection);
    }

    [Fact]
    public async Task RefreshOnDemand_AfterAWrite_ServesTheWrittenItems()
    {
        var start = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var time = new FakeTimeProvider(start);
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        var refreshInterval = TimeSpan.FromMinutes(5);
        var directory = new UserDirectory { Users = ["ada"] };
        await using var dataSource = factory.CreatePeriodicPolling<string, UserDirectory>(
            state: directory,
            initialCollection: ["ada"],
            refreshInterval: refreshInterval,
            refreshCollectionAsync: async (source, current, ct) =>
            {
                var users = await source.GetUsersAsync(ct) ?? current;
                return RefreshCollectionResults.ChangedIfDifferent(current, users);
            }
        );

        // begin-snippet: RefreshOnDemand
        directory.AddUser("grace");
        await dataSource.RefreshAsync();
        // end-snippet

        Assert.Equal(["ada", "grace"], dataSource.Collection);
    }

    [Fact]
    public async Task PollWithFakeTime_WhenTimeAdvances_RefreshesTheCollection()
    {
        // begin-snippet: PollWithFakeTime
        var time = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        var refreshInterval = TimeSpan.FromMinutes(5);
        var refreshed = RefreshCollectionResultFactory.Changed<string>(["ada"]);
        await using var dataSource = factory.CreatePeriodicPolling<string, object?>(
            state: null,
            initialCollection: [],
            refreshInterval: refreshInterval,
            refreshCollectionAsync: (state, current, ct) => ValueTask.FromResult(refreshed)
        );

        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => changed.TrySetResult());

        var timeout = TimeSpan.FromSeconds(5);
        time.Advance(refreshInterval);
        await changed.Task.WaitAsync(timeout);
        // end-snippet

        Assert.Equal(["ada"], dataSource.Collection);
    }

    private sealed class UserDirectory
    {
        public IReadOnlyList<string>? Users { get; set; }

        /// <summary>
        /// Adds a user to the directory, which stands in for a write to the remote service.
        /// </summary>
        /// <param name="user">The user to add.</param>
        public void AddUser(string user)
        {
            IReadOnlyList<string> users = Users ?? [];
            Users = [.. users, user];
        }

        public ValueTask<IReadOnlyList<string>?> GetUsersAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(Users);
    }
}
