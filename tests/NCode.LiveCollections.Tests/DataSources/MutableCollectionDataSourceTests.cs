// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Primitives;
using NCode.LiveCollections.DataSources;

namespace NCode.LiveCollections.Tests.DataSources;

public class MutableCollectionDataSourceTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithoutItems_StartsEmpty()
    {
        using var dataSource = new MutableCollectionDataSource<int>();

        Assert.Empty(dataSource.Collection);
    }

    [Fact]
    public void Constructor_WithItems_CopiesThem()
    {
        List<int> items = [1, 2, 3];
        using var dataSource = new MutableCollectionDataSource<int>(items);

        items.Add(4);
        items[0] = 10;

        Assert.Equal([1, 2, 3], dataSource.Collection);
    }

    [Fact]
    public void Constructor_WhenItemsIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new MutableCollectionDataSource<int>(null!));

        Assert.Equal("items", exception.ParamName);
    }

    #endregion

    #region Collection Property Tests

    [Fact]
    public void Collection_WhenEdited_RejectsEdits()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        var collection = Assert.IsAssignableFrom<ICollection<int>>(dataSource.Collection);

        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collection.Add(4));
        Assert.Equal([1, 2, 3], dataSource.Collection);
    }

    [Fact]
    public void Collection_WhenTheSourceChanges_DoesNotChangeTheSnapshot()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var snapshot = dataSource.Collection;

        dataSource.Add(4);

        Assert.Equal([1, 2, 3], snapshot);
        Assert.Equal([1, 2, 3, 4], dataSource.Collection);
    }

    [Fact]
    public void Collection_WhenDisposed_ThrowsObjectDisposedException()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    #endregion

    #region Replace Tests

    [Fact]
    public void Replace_WhenCalled_SwapsInACopyAndSignalsOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);
        List<int> items = [4, 5];

        dataSource.Replace(items);
        items.Add(6);

        Assert.Equal([4, 5], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void Replace_WithEqualItems_StillSignals()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Replace([1, 2, 3]);

        Assert.Equal([1, 2, 3], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void Replace_WhenEnumerationThrows_KeepsTheItemsAndTheToken()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var token = dataSource.GetChangeToken();

        Assert.Throws<InvalidOperationException>(() => dataSource.Replace(ThrowingItems()));

        Assert.Equal([1, 2, 3], dataSource.Collection);
        Assert.False(token.HasChanged);
        Assert.Same(token, dataSource.GetChangeToken());
    }

    [Fact]
    public void Replace_WhenItemsIsNull_ThrowsArgumentNullException()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentNullException>(() => dataSource.Replace(null!));

        Assert.Equal("items", exception.ParamName);
    }

    #endregion

    #region Update Tests

    [Fact]
    public void Update_WhenCalled_PassesTheCurrentItemsAndKeepsTheResult()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        IReadOnlyList<int>? received = null;
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Update(current =>
        {
            received = current;
            return current.Where(item => item != 2).Append(4);
        });

        Assert.Equal([1, 2, 3], received);
        Assert.Equal([1, 3, 4], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void Update_WhenCalled_EnumeratesTheResultOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var runs = 0;

        dataSource.Update(_ => CountedItems(() => runs++));

        Assert.Equal(1, runs);
        Assert.Equal([7, 8], dataSource.Collection);
    }

    [Fact]
    public void Update_WhenTheFunctionThrows_KeepsTheItemsAndTheToken()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var token = dataSource.GetChangeToken();

        Assert.Throws<InvalidOperationException>(() =>
            dataSource.Update(_ => throw new InvalidOperationException()));

        Assert.Equal([1, 2, 3], dataSource.Collection);
        Assert.False(token.HasChanged);
        Assert.Same(token, dataSource.GetChangeToken());
    }

    [Fact]
    public void Update_WhenUpdateIsNull_ThrowsArgumentNullException()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentNullException>(() => dataSource.Update(null!));

        Assert.Equal("update", exception.ParamName);
    }

    #endregion

    #region Add Tests

    [Fact]
    public void Add_WhenCalled_AppendsTheItemAndSignals()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Add(4);

        Assert.Equal([1, 2, 3, 4], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task Add_WhenCalledFromManyThreads_KeepsEveryItem()
    {
        const int threads = 8;
        const int itemsPerThread = 500;
        using var dataSource = new MutableCollectionDataSource<int>();
        using var start = new ManualResetEventSlim();
        var before = dataSource.Collection;

        var tasks = Enumerable
            .Range(0, threads)
            .Select(thread => Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < itemsPerThread; i++)
                {
                    dataSource.Add(thread * itemsPerThread + i);
                }
            }))
            .ToArray();

        start.Set();
        await Task.WhenAll(tasks);

        Assert.Equal(threads * itemsPerThread, dataSource.Collection.Count());
        Assert.Empty(before);
    }

    #endregion

    #region AddRange Tests

    [Fact]
    public void AddRange_WithItems_AppendsThemAndSignalsOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.AddRange([4, 5, 6]);

        Assert.Equal([1, 2, 3, 4, 5, 6], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void AddRange_WithNoItems_DoesNotSignal()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.AddRange([]);

        Assert.Equal([1, 2, 3], dataSource.Collection);
        Assert.Equal(0, signals);
    }

    [Fact]
    public void AddRange_WhenItemsIsNull_ThrowsArgumentNullException()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentNullException>(() => dataSource.AddRange(null!));

        Assert.Equal("items", exception.ParamName);
    }

    #endregion

    #region Remove Tests

    [Fact]
    public void Remove_WhenTheItemIsPresent_RemovesTheFirstAndSignals()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 1]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Remove(1);

        Assert.Equal([2, 1], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void Remove_WhenTheItemIsAbsent_DoesNotSignal()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Remove(4);

        Assert.Equal([1, 2, 3], dataSource.Collection);
        Assert.Equal(0, signals);
    }

    #endregion

    #region Clear Tests

    [Fact]
    public void Clear_WhenNotEmpty_EmptiesTheSourceAndSignals()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Clear();

        Assert.Empty(dataSource.Collection);
        Assert.Equal(1, signals);
    }

    [Fact]
    public void Clear_WhenEmpty_DoesNotSignal()
    {
        using var dataSource = new MutableCollectionDataSource<int>();
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Clear();

        Assert.Empty(dataSource.Collection);
        Assert.Equal(0, signals);
    }

    #endregion

    #region Provider Rebuild Tests

    [Fact]
    public void AddRange_WhenUnderAProvider_RebuildsItOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var rebuilds = 0;
        using var provider = new CollectionProvider<int, List<int>>(
            items =>
            {
                rebuilds++;
                return items.ToList();
            },
            dataSource,
            owns: false
        );

        Assert.Equal([1, 2, 3], provider.Collection);
        Assert.Equal(1, rebuilds);

        dataSource.AddRange([4, 5, 6]);

        Assert.Equal([1, 2, 3, 4, 5, 6], provider.Collection);
        Assert.Equal(2, rebuilds);
    }

    #endregion

    #region Consumer Callback Exception Tests

    [Fact]
    public void ConsumerCallbackException_WhenTheCallbackThrows_DoesNotReachTheCaller()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1]);
        using var subscription = ChangeToken.OnChange(
            dataSource.GetChangeToken,
            () => throw new InvalidOperationException()
        );

        var exception = Record.Exception(() => dataSource.Add(2));

        Assert.Null(exception);
        Assert.Equal([1, 2], dataSource.Collection);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_WhenEveryMutationFollows_ThrowsObjectDisposedException()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.Replace([4]));
        Assert.Throws<ObjectDisposedException>(() => dataSource.Update(current => current));
        Assert.Throws<ObjectDisposedException>(() => dataSource.Add(4));
        Assert.Throws<ObjectDisposedException>(() => dataSource.AddRange([4]));
        Assert.Throws<ObjectDisposedException>(() => dataSource.Remove(1));
        Assert.Throws<ObjectDisposedException>(() => dataSource.Clear());
    }

    [Fact]
    public void Dispose_WhenGetChangeTokenFollows_ThrowsObjectDisposedException()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.GetChangeToken());
    }

    [Fact]
    public void Dispose_WhenCalledTwice_DoesNotThrow()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();
        var exception = Record.Exception(dataSource.Dispose);

        Assert.Null(exception);
        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    [Fact]
    public void Dispose_WhenAConsumerHoldsTheToken_SignalsItOnce()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var registration = dataSource.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        dataSource.Dispose();

        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task DisposeAsync_WhenAConsumerHoldsTheToken_SignalsItOnce()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var registration = dataSource.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        await dataSource.DisposeAsync();

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Dispose_WhenAChangeTokenOnChangeSubscriptionFollows_EndsWithoutCallingTheConsumer()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var calls = 0;
        Func<IChangeToken> producer = dataSource.GetChangeToken;
        using var registration = ChangeToken.OnChange(producer, () => calls++);

        dataSource.Dispose();

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task DisposeAsync_WhenCalled_DisposesTheSource()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        await dataSource.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
        Assert.Throws<ObjectDisposedException>(() => dataSource.Add(4));
    }

    #endregion

    private static IEnumerable<int> ThrowingItems()
    {
        yield return 1;
        throw new InvalidOperationException();
    }

    private static IEnumerable<int> CountedItems(Action onRun)
    {
        onRun();
        yield return 7;
        yield return 8;
    }
}
