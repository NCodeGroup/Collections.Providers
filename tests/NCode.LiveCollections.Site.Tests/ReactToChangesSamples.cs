// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace NCode.LiveCollections.Site.Tests;

public sealed class ReactToChangesSamples
{
    [Fact]
    public async Task ReactToChanges_WhenTheSourceChangesTwice_CallsBackTwiceWithTheRebuiltCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        var observable = new ObservableCollection<string>();
        using var dataSource = dataSourceFactory.CreateObservable(observable);
        await using var provider = providerFactory.Create(
            items => items.ToList(),
            dataSource,
            owns: false
        );

        // begin-snippet: ReactToChanges
        var rebuilds = 0;
        IReadOnlyList<string> latest = provider.Collection;

        using var subscription = ChangeToken.OnChange(
            provider.GetChangeToken,
            () =>
            {
                rebuilds++;
                latest = provider.Collection;
            }
        );

        observable.Add("alpha");
        observable.Add("beta");
        // end-snippet

        Assert.Equal(2, rebuilds);
        Assert.Equal(["alpha", "beta"], latest);
    }

    [Fact]
    public async Task ExtraChangeTokenProducer_WhenTheSettingsChange_RebuildsTheCollection()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        using var settings = new FilterSettings();
        var dataSource = dataSourceFactory.CreateStatic(["a1", "b1", "a2", "b2"]);
        await using var provider = new FilteredProvider(dataSource, settings);

        Assert.Equal(["a1", "a2"], provider.Collection);

        settings.Update("b");

        Assert.Equal(["b1", "b2"], provider.Collection);
    }

    // begin-snippet: ExtraChangeTokenProducer
    private sealed class FilterSettings : ISupportChangeToken, IDisposable
    {
        private CancellationTokenSource _changes = new();

        public string Prefix { get; private set; } = "a";

        public void Update(string prefix)
        {
            Prefix = prefix;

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

        public void Dispose() => _changes.Dispose();
    }

    private sealed class FilteredProvider(
        ICollectionDataSource<string> dataSource,
        FilterSettings settings
    ) : BaseCollectionProvider<string, IReadOnlyList<string>>(dataSource, [settings])
    {
        protected override IReadOnlyList<string> CreateCollection(IEnumerable<string> items) =>
            items.Where(item => item.StartsWith(settings.Prefix, StringComparison.Ordinal)).ToList();
    }
    // end-snippet
}
