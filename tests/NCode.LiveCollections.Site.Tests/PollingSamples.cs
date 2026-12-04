// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Site.Tests;

public sealed class PollingSamples
{
    [Fact]
    public async Task PollRemoteSource_WhenTheRemoteDataChanges_RebuildsTheCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var refreshInterval = TimeSpan.FromMilliseconds(50);
        var directory = new UserDirectory();

        // begin-snippet: PollRemoteSource
        await using var dataSource = factory.CreatePeriodicPolling<string, UserDirectory>(
            state: directory,
            initialCollection: [],
            refreshInterval: refreshInterval,
            refreshCollectionAsync: async (source, current, ct) =>
            {
                var users = await source.GetUsersAsync(ct);
                return users is null || users.SequenceEqual(current)
                    ? RefreshCollectionResultFactory.Unchanged<string>()
                    : RefreshCollectionResultFactory.Changed(users);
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
        var timeout = TimeSpan.FromSeconds(5);
        await changed.Task.WaitAsync(timeout);

        Assert.Equal(["ada", "grace"], provider.Collection);
    }

    private sealed class UserDirectory
    {
        public IReadOnlyList<string>? Users { get; set; }

        public ValueTask<IReadOnlyList<string>?> GetUsersAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult(Users);
    }
}
