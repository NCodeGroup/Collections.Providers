// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace NCode.LiveCollections.Site.Tests;

public sealed class CustomDataSourceSamples
{
    [Fact]
    public async Task CustomDataSource_WhenItemsAreReplaced_RebuildsTheProviderCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var dataSource = new InMemoryDataSource();
        await using var provider = providerFactory.Create(items => items.ToList(), dataSource);

        Assert.Equal(["a"], provider.Collection);

        dataSource.Replace(["b"]);

        Assert.Equal(["b"], provider.Collection);
    }

    [Fact]
    public void CustomDataSource_WhenDisposed_SignalsItsTokenOnce()
    {
        var dataSource = new InMemoryDataSource();
        var signals = 0;
        using var registration = dataSource.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        dataSource.Dispose();

        Assert.Equal(1, signals);
    }

    // begin-snippet: CustomDataSource
    private sealed class InMemoryDataSource : ICollectionDataSource<string>, IDisposable
    {
        private IReadOnlyList<string> _items = ["a"];
        private CancellationTokenSource _changes = new();

        public IEnumerable<string> Collection => Volatile.Read(ref _items);

        public void Replace(IEnumerable<string> items)
        {
            // Store the new items first, so a callback that runs on the signal reads them.
            var snapshot = items.ToArray();
            Volatile.Write(ref _items, snapshot);

            var next = new CancellationTokenSource();
            var previous = Interlocked.Exchange(ref _changes, next);
            // Left undisposed on purpose: a reader on another thread may still hold its token,
            // and a cancelled source with no timer holds no resources.
            previous.Cancel();
        }

        public IChangeToken GetChangeToken()
        {
            var source = Volatile.Read(ref _changes);
            return new CancellationChangeToken(source.Token);
        }

        public void Dispose()
        {
            var changes = Volatile.Read(ref _changes);
            if (changes.IsCancellationRequested) return;

            // Signal once more, so a consumer waiting on the token learns that the source is gone.
            try
            {
                changes.Cancel();
            }
            finally
            {
                changes.Dispose();
            }
        }
    }
    // end-snippet
}
