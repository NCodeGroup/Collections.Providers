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
        var items = new List<int> { 1, 2, 3 };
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
    public void Collection_IsReadOnly_RejectsEdits()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        var collection = Assert.IsAssignableFrom<ICollection<int>>(dataSource.Collection);

        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collection.Add(4));
        Assert.Equal([1, 2, 3], dataSource.Collection);
    }

    [Fact]
    public void Collection_DoesNotChange_WhenTheSourceChanges()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var snapshot = dataSource.Collection;

        dataSource.Add(4);

        Assert.Equal([1, 2, 3], snapshot);
        Assert.Equal([1, 2, 3, 4], dataSource.Collection);
    }

    [Fact]
    public void Collection_ThrowsObjectDisposedException_WhenDisposed()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    #endregion

    #region Replace Tests

    [Fact]
    public void Replace_SwapsInACopyOfTheItems_AndSignalsOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);
        var items = new List<int> { 4, 5 };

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
    public void Update_PassesTheCurrentItems_AndKeepsTheResult()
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
    public void Update_EnumeratesTheResultOnce()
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
    public void Add_AppendsTheItem_AndSignals()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);
        var signals = 0;
        using var subscription = ChangeToken.OnChange(dataSource.GetChangeToken, () => signals++);

        dataSource.Add(4);

        Assert.Equal([1, 2, 3, 4], dataSource.Collection);
        Assert.Equal(1, signals);
    }

    #endregion

    #region AddRange Tests

    [Fact]
    public void AddRange_AppendsTheItems_AndSignalsOnce()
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
    public void Remove_RemovesTheFirstEqualItem_AndSignals()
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
    public void Clear_EmptiesTheSource_AndSignals()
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
    public void AddRange_UnderAProvider_RebuildsItOnce()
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
    public void ConsumerCallbackException_DoesNotReachTheCaller()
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
    public void Dispose_ThenEveryMutation_ThrowsObjectDisposedException()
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
    public void Dispose_ThenGetChangeToken_ThrowsObjectDisposedException()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.GetChangeToken());
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var dataSource = new MutableCollectionDataSource<int>([1, 2, 3]);

        dataSource.Dispose();
        var exception = Record.Exception(dataSource.Dispose);

        Assert.Null(exception);
        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    [Fact]
    public async Task DisposeAsync_DisposesTheSource()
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
