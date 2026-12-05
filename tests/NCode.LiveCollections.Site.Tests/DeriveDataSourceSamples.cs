// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;

namespace NCode.LiveCollections.Site.Tests;

public sealed class DeriveDataSourceSamples
{
    private sealed record Feature(string Name, bool Enabled);

    [Fact]
    public async Task DeriveItems_WhenTheSourceChanges_FollowsIt()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        // begin-snippet: DeriveItems
        var search = new Feature("search", true);
        var export = new Feature("export", false);
        var features = dataSourceFactory.CreateMutable([search, export]);

        var enabled = features.WhereItems(feature => feature.Enabled);
        await using var names = enabled.SelectItems(feature => feature.Name);

        var before = names.Collection;

        var audit = new Feature("audit", true);
        features.Add(audit);

        var after = names.Collection;
        // end-snippet

        Assert.Equal(["search"], before);
        Assert.Equal(["search", "audit"], after);
    }

    [Fact]
    public async Task TransformWhole_WhenTheSourceChanges_ReshapesIt()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        // begin-snippet: TransformWhole
        var scores = dataSourceFactory.CreateMutable([40, 95, 70, 88]);

        await using var topThree = scores.Transform(items => items.OrderByDescending(score => score).Take(3));

        var before = topThree.Collection;

        scores.Add(99);

        var after = topThree.Collection;
        // end-snippet

        Assert.Equal([95, 88, 70], before);
        Assert.Equal([99, 95, 88], after);
    }

    [Fact]
    public async Task ConcatSources_WhenAnySourceChanges_FollowsIt()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();

        // begin-snippet: ConcatSources
        var builtIn = dataSourceFactory.CreateStatic(["search", "export"]);
        var custom = dataSourceFactory.CreateMutable<string>();

        await using var all = builtIn.ConcatSources([custom]);

        var before = all.Collection;

        custom.Add("audit");

        var after = all.Collection;
        // end-snippet

        Assert.Equal(["search", "export"], before);
        Assert.Equal(["search", "export", "audit"], after);
    }

    [Fact]
    public async Task DeriveFromProvider_WhenItsSourceChanges_FollowsIt()
    {
        var services = new ServiceCollection();
        services.AddLiveCollections();
        await using var serviceProvider = services.BuildServiceProvider();
        var dataSourceFactory = serviceProvider.GetRequiredService<ICollectionDataSourceFactory>();
        var providerFactory = serviceProvider.GetRequiredService<ICollectionProviderFactory>();

        // begin-snippet: DeriveFromProvider
        var flags = dataSourceFactory.CreateMutable(["search"]);

        await using var provider = providerFactory.Create(items => items.ToList(), flags);
        await using var upper = provider.SelectItems(flag => flag.ToUpperInvariant(), owns: false);

        flags.Add("export");

        var derived = upper.Collection;
        // end-snippet

        Assert.Equal(["SEARCH", "EXPORT"], derived);

        await upper.DisposeAsync();

        Assert.Equal(["search", "export"], provider.Collection);
    }
}
