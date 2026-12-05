// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace NCode.LiveCollections.Site.Tests;

public sealed class PushOrReloadSamples
{
    [Fact]
    public async Task MutableSource_WhenItemsArePushed_RebuildsOncePerCall()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        // begin-snippet: MutableSource
        var flags = dataSourceFactory.CreateMutable(["beta"]);
        var rebuilds = 0;

        await using var provider = providerFactory.Create(
            items =>
            {
                rebuilds++;
                return items.ToList();
            },
            flags
        );

        var before = provider.Collection;

        flags.AddRange(["dark-mode", "search", "export"]);
        flags.Update(items => items.Where(flag => flag != "beta"));

        var after = provider.Collection;
        // end-snippet

        Assert.Equal(["beta"], before);
        Assert.Equal(["dark-mode", "search", "export"], after);
        Assert.Equal(3, rebuilds);
    }

    [Fact]
    public async Task ChangeTokenSource_WhenTheTokenSignals_ReloadsTheItems()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        // begin-snippet: ChangeTokenSource
        using var settings = new ReloadingSettings(["beta"]);
        var flags = dataSourceFactory.CreateChangeToken(settings.GetReloadToken, settings.LoadFlags);

        await using var provider = providerFactory.Create(items => items.ToList(), flags);

        var before = provider.Collection;

        settings.Reload(["beta", "search"]);

        var after = provider.Collection;
        // end-snippet

        Assert.Equal(["beta"], before);
        Assert.Equal(["beta", "search"], after);
    }

    [Fact]
    public async Task ChangeTokenSource_WhenAReloadFails_KeepsTheLastItemsAndReloadsAgain()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        // begin-snippet: KeepReloading
        using var settings = new ReloadingSettings(["beta"]);
        var failures = new List<Exception>();
        var flags = dataSourceFactory.CreateChangeToken(settings.GetReloadToken, settings.LoadFlags, failures.Add);

        await using var provider = providerFactory.Create(items => items.ToList(), flags);

        var first = provider.Collection;

        settings.Reload(null);

        var afterFailure = provider.Collection;

        settings.Reload(["export"]);

        var afterFix = provider.Collection;
        // end-snippet

        Assert.Equal(["beta"], first);
        Assert.Equal(["beta"], afterFailure);
        Assert.Equal(["export"], afterFix);
        Assert.IsType<InvalidOperationException>(Assert.Single(failures));
    }

    // begin-snippet: ReloadingSettings
    private sealed class ReloadingSettings(IReadOnlyList<string> flags) : IDisposable
    {
        private CancellationTokenSource _reload = new();

        private IReadOnlyList<string>? Flags { get; set; } = flags;

        public IChangeToken GetReloadToken()
        {
            var reload = Volatile.Read(ref _reload);
            return new CancellationChangeToken(reload.Token);
        }

        public IReadOnlyList<string> LoadFlags() =>
            Flags ?? throw new InvalidOperationException("The settings are not valid.");

        public void Reload(IReadOnlyList<string>? flags)
        {
            Flags = flags;

            var next = new CancellationTokenSource();
            var previous = Interlocked.Exchange(ref _reload, next);
            // Left undisposed on purpose: a reader on another thread may still hold its token,
            // and a cancelled source with no timer holds no resources.
            previous.Cancel();
        }

        public void Dispose() => _reload.Dispose();
    }
    // end-snippet
}
