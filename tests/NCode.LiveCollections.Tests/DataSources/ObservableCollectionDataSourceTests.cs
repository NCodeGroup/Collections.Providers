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

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using NCode.LiveCollections.DataSources;

namespace NCode.LiveCollections.Tests.DataSources;

public class ObservableCollectionDataSourceTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithObservableCollection_CreatesDataSource()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.NotNull(dataSource);
    }

    [Fact]
    public void Constructor_DisposeItemsDefaultsToFalse()
    {
        var disposableItem = new DisposableItem();
        var observableCollection = new ObservableCollection<DisposableItem>([disposableItem]);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection);
        dataSource.Dispose();

        Assert.False(disposableItem.IsDisposed);
    }

    [Fact]
    public void Constructor_WithDisposeItemsTrue_DisposesItems()
    {
        var disposableItem = new DisposableItem();
        var observableCollection = new ObservableCollection<DisposableItem>([disposableItem]);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);
        dataSource.Dispose();

        Assert.True(disposableItem.IsDisposed);
    }

    [Fact]
    public void Constructor_WithEmptyCollection_CreatesDataSource()
    {
        var observableCollection = new ObservableCollection<int>();

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.NotNull(dataSource);
        Assert.Empty(dataSource.Collection);
    }

    [Fact]
    public void Constructor_WhenObservableCollectionIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new ObservableCollectionDataSource<int>(null!));

        Assert.Equal("observableCollection", exception.ParamName);
    }

    #endregion

    #region Collection Property Tests

    [Fact]
    public void Collection_ReturnsACopy_NotTheObservableCollection()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.NotSame(observableCollection, dataSource.Collection);
        Assert.Equal([1, 2, 3], dataSource.Collection);
    }

    [Fact]
    public void Collection_DoesNotChange_WhenTheObservableCollectionIsEdited()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var snapshot = dataSource.Collection;

        observableCollection.Add(4);
        observableCollection[0] = 10;
        Assert.Equal([10, 2, 3, 4], observableCollection);

        Assert.Equal([1, 2, 3], snapshot);
    }

    [Fact]
    public void Collection_IsReadOnly_RejectsEdits()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var collection = Assert.IsAssignableFrom<ICollection<int>>(dataSource.Collection);

        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collection.Add(4));
        Assert.Equal([1, 2, 3], observableCollection);
    }

    [Fact]
    public void Collection_ReturnsCorrectItems()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.Equal([1, 2, 3], dataSource.Collection);
    }

    [Fact]
    public void Collection_ReflectsChangesToUnderlyingCollection()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        observableCollection.Add(4);

        Assert.Equal([1, 2, 3, 4], dataSource.Collection);
    }

    [Fact]
    public void Collection_ThrowsObjectDisposedException_WhenDisposed()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    #endregion

    #region GetChangeToken Tests

    [Fact]
    public void GetChangeToken_ReturnsNonNullToken()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();

        Assert.NotNull(token);
    }

    [Fact]
    public void GetChangeToken_ReturnsCachedTokenOnSubsequentCalls()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var first = dataSource.GetChangeToken();
        var second = dataSource.GetChangeToken();

        Assert.Same(first, second);
    }

    [Fact]
    public void GetChangeToken_HasChangedIsFalse_Initially()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();

        Assert.False(token.HasChanged);
    }

    [Fact]
    public void GetChangeToken_ThrowsObjectDisposedException_WhenDisposed()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.GetChangeToken());
    }

    #endregion

    #region Change Notification Tests - Add

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemAdded()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        var hasChangedBefore = token.HasChanged;
        observableCollection.Add(4);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.False(hasChangedBefore);
        Assert.True(token.HasChanged);
    }

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemInserted()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.Insert(1, 10);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Equal([1, 10, 2, 3], dataSource.Collection);
    }

    #endregion

    #region Change Notification Tests - Remove

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemRemoved()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.Remove(2);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Equal([1, 3], dataSource.Collection);
    }

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemRemovedAt()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.RemoveAt(0);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Equal([2, 3], dataSource.Collection);
    }

    #endregion

    #region Change Notification Tests - Replace

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemReplaced()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection[1] = 20;
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Equal([1, 20, 3], dataSource.Collection);
    }

    #endregion

    #region Change Notification Tests - Move

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenItemMoved()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.Move(0, 2);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Equal([2, 3, 1], dataSource.Collection);
    }

    #endregion

    #region Change Notification Tests - Clear

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenCollectionCleared()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.Clear();
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(token.HasChanged);
        Assert.Empty(dataSource.Collection);
    }

    #endregion

    #region Change Token Refresh Tests

    [Fact]
    public async Task GetChangeToken_ReturnsNewToken_AfterChange()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var originalToken = dataSource.GetChangeToken();
        var tcs = new TaskCompletionSource();
        originalToken.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        observableCollection.Add(4);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        var newToken = dataSource.GetChangeToken();

        Assert.NotSame(originalToken, newToken);
        Assert.True(originalToken.HasChanged);
        Assert.False(newToken.HasChanged);
    }

    [Fact]
    public async Task ChangeToken_CanBeSubscribedMultipleTimes()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var callbackCount = 0;

        for (var i = 0; i < 3; i++)
        {
            var token = dataSource.GetChangeToken();
            var tcs = new TaskCompletionSource();
            token.RegisterChangeCallback(_ =>
            {
                Interlocked.Increment(ref callbackCount);
                tcs.TrySetResult();
            }, null);

            observableCollection.Add(i + 10);
            await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(3, callbackCount);
    }

    [Fact]
    public async Task ChangeToken_WhenACallbackReadsCollection_SeesTheEdit()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var token = dataSource.GetChangeToken();
        var seen = new TaskCompletionSource<IEnumerable<int>>();
        token.RegisterChangeCallback(_ => seen.TrySetResult(dataSource.Collection), null);

        observableCollection.Add(4);

        var collection = await seen.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal([1, 2, 3, 4], collection);
    }

    #endregion

    #region Consumer Callback Exception Tests

    [Fact]
    public void ConsumerCallbackException_DoesNotReachTheCodeThatEditedTheCollection()
    {
        var observableCollection = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        dataSource.GetChangeToken().RegisterChangeCallback(_ => throw new InvalidOperationException(), null);

        var exception = Record.Exception(() => observableCollection.Add(2));

        Assert.Null(exception);
        Assert.Equal([1, 2], observableCollection);
    }

    [Fact]
    public void ConsumerCallbackException_StillSignalsOtherConsumers()
    {
        var observableCollection = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var token = dataSource.GetChangeToken();
        var otherCallbackCount = 0;
        token.RegisterChangeCallback(_ => throw new InvalidOperationException(), null);
        token.RegisterChangeCallback(_ => otherCallbackCount++, null);

        observableCollection.Add(2);

        Assert.Equal(1, otherCallbackCount);
    }

    [Fact]
    public void ConsumerCallbackException_StillRefreshesChangeToken()
    {
        var observableCollection = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var originalToken = dataSource.GetChangeToken();
        originalToken.RegisterChangeCallback(_ => throw new InvalidOperationException(), null);
        observableCollection.Add(2);
        var newToken = dataSource.GetChangeToken();
        var callbackCount = 0;
        newToken.RegisterChangeCallback(_ => callbackCount++, null);

        observableCollection.Add(3);

        Assert.NotSame(originalToken, newToken);
        Assert.Equal(1, callbackCount);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_WithDisposeItems_DisposesItems()
    {
        var disposableItems = new[] { new DisposableItem(), new DisposableItem(), new DisposableItem() };
        var observableCollection = new ObservableCollection<DisposableItem>(disposableItems);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);
        dataSource.Dispose();

        Assert.All(disposableItems, item => Assert.True(item.IsDisposed));
    }

    [Fact]
    public void Dispose_WithoutDisposeItems_DoesNotDisposeItems()
    {
        var disposableItems = new[] { new DisposableItem(), new DisposableItem(), new DisposableItem() };
        var observableCollection = new ObservableCollection<DisposableItem>(disposableItems);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: false);
        dataSource.Dispose();

        Assert.All(disposableItems, item => Assert.False(item.IsDisposed));
    }

    [Fact]
    public void Dispose_WithDisposeItems_DisposesItems_WhenDeclaredTypeIsObject()
    {
        var disposableItem = new DisposableItem();
        var observableCollection = new ObservableCollection<object> { disposableItem, "text", 42 };

        var dataSource = new ObservableCollectionDataSource<object>(observableCollection, disposeItems: true);
        dataSource.Dispose();

        Assert.True(disposableItem.IsDisposed);
    }

    [Fact]
    public void Dispose_WithDisposeItems_DisposesItems_WhenItemsAreStructs()
    {
        var disposeCount = 0;
        var observableCollection = new ObservableCollection<DisposableStruct>
        {
            new(() => disposeCount++),
            new(() => disposeCount++),
        };

        var dataSource = new ObservableCollectionDataSource<DisposableStruct>(observableCollection, disposeItems: true);
        dataSource.Dispose();

        Assert.Equal(2, disposeCount);
    }

    [Fact]
    public void Dispose_WithoutDisposeItems_DoesNotDisposeItems_WhenDeclaredTypeIsObject()
    {
        var disposableItem = new DisposableItem();
        var observableCollection = new ObservableCollection<object> { disposableItem };

        var dataSource = new ObservableCollectionDataSource<object>(observableCollection, disposeItems: false);
        dataSource.Dispose();

        Assert.False(disposableItem.IsDisposed);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var disposeCount = 0;
        var disposableItem = new DisposableItem { OnDispose = () => disposeCount++ };
        var observableCollection = new ObservableCollection<DisposableItem>([disposableItem]);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);

        dataSource.Dispose();
        dataSource.Dispose();
        dataSource.Dispose();

        Assert.Equal(1, disposeCount);
    }

    [Fact]
    public void Dispose_UnsubscribesFromCollectionChangedEvent()
    {
        var observableCollection = new SubscriberCountingCollection([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.Equal(1, observableCollection.Subscribers);

        dataSource.Dispose();

        Assert.Equal(0, observableCollection.Subscribers);
    }

    [Fact]
    public void Dispose_WhenAConsumerHoldsTheToken_SignalsItOnce()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var signals = 0;
        using var registration = dataSource.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        dataSource.Dispose();

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Dispose_WhenItDisposesItems_SignalsAfterDisposingThem()
    {
        var item = new DisposableItem();
        var observableCollection = new ObservableCollection<DisposableItem>([item]);
        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);
        bool? itemDisposedSeen = null;
        using var registration = dataSource.GetChangeToken().RegisterChangeCallback(
            _ => itemDisposedSeen = item.IsDisposed,
            null
        );

        dataSource.Dispose();

        Assert.True(itemDisposedSeen);
    }

    [Fact]
    public void Dispose_DisposesChangeTokenSource()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        _ = dataSource.GetChangeToken();
        dataSource.Dispose();

        Assert.Throws<ObjectDisposedException>(() => dataSource.GetChangeToken());
    }

    #endregion

    #region DisposeAsync Tests

    [Fact]
    public async Task DisposeAsync_WithDisposeItems_DisposesItems()
    {
        var disposableItems = new[] { new DisposableItem(), new DisposableItem() };
        var observableCollection = new ObservableCollection<DisposableItem>(disposableItems);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);
        await dataSource.DisposeAsync();

        Assert.All(disposableItems, item => Assert.True(item.IsDisposed));
    }

    [Fact]
    public async Task DisposeAsync_WithoutDisposeItems_DoesNotDisposeItems()
    {
        var disposableItems = new[] { new DisposableItem(), new DisposableItem() };
        var observableCollection = new ObservableCollection<DisposableItem>(disposableItems);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: false);
        await dataSource.DisposeAsync();

        Assert.All(disposableItems, item => Assert.False(item.IsDisposed));
    }

    [Fact]
    public async Task DisposeAsync_UnsubscribesAndThrowsObjectDisposedException()
    {
        var observableCollection = new SubscriberCountingCollection([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.Equal(1, observableCollection.Subscribers);

        await dataSource.DisposeAsync();

        Assert.Equal(0, observableCollection.Subscribers);
        Assert.Throws<ObjectDisposedException>(() => dataSource.Collection);
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotent()
    {
        var disposeCount = 0;
        var disposableItem = new DisposableItem { OnDispose = () => disposeCount++ };
        var observableCollection = new ObservableCollection<DisposableItem>([disposableItem]);

        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);

        await dataSource.DisposeAsync();
        await dataSource.DisposeAsync();
        dataSource.Dispose();

        Assert.Equal(1, disposeCount);
    }

    [Fact]
    public async Task DisposeAsync_WhenADisposedItemThrows_ReturnsAFaultedTaskInsteadOfThrowing()
    {
        var observableCollection = new ObservableCollection<DisposableItem>
        {
            new() { OnDispose = () => throw new InvalidOperationException("boom") },
        };
        var dataSource = new ObservableCollectionDataSource<DisposableItem>(observableCollection, disposeItems: true);
        ValueTask task = default;

        var synchronousException = Record.Exception(() => task = dataSource.DisposeAsync());
        var exception = await Record.ExceptionAsync(async () => await task);

        Assert.Null(synchronousException);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal("boom", exception.Message);
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void DataSource_ImplementsICollectionDataSource()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.IsAssignableFrom<ICollectionDataSource<int>>(dataSource);
    }

    [Fact]
    public void DataSource_ImplementsIDisposableCollectionDataSource()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.IsAssignableFrom<IDisposableCollectionDataSource<int>>(dataSource);
    }

    [Fact]
    public void DataSource_ImplementsIDisposable()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);

        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        Assert.IsAssignableFrom<IDisposable>(dataSource);
    }

    #endregion

    #region Thread Safety Tests

    [Fact]
    public async Task Collection_IsThreadSafe_ForConcurrentAccess()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => dataSource.Collection.ToList()))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.All(results, r => Assert.Equal([1, 2, 3], r));
    }

    [Fact]
    public async Task Collection_WhileAnotherThreadEdits_EnumeratesTheSnapshotWithoutThrowing()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);
        using var enumerator = dataSource.Collection.GetEnumerator();
        Assert.True(enumerator.MoveNext());

        await Task.Run(() =>
        {
            observableCollection.RemoveAt(2);
            observableCollection.Add(4);
        });
        Assert.Equal([1, 2, 4], observableCollection);

        List<int> rest = [];
        while (enumerator.MoveNext())
        {
            rest.Add(enumerator.Current);
        }

        Assert.Equal([2, 3], rest);
    }

    [Fact]
    public async Task GetChangeToken_IsThreadSafe_ForConcurrentAccess()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => dataSource.GetChangeToken()))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        var firstToken = results[0];
        Assert.All(results, r => Assert.Same(firstToken, r));
    }

    #endregion

    #region Generic Type Tests

    [Fact]
    public void DataSource_WorksWithStringType()
    {
        var observableCollection = new ObservableCollection<string>(["hello", "world"]);

        using var dataSource = new ObservableCollectionDataSource<string>(observableCollection);

        Assert.Equal(["hello", "world"], dataSource.Collection);
    }

    [Fact]
    public void DataSource_WorksWithComplexType()
    {
        var items = new[] { new TestItem(1, "one"), new TestItem(2, "two") };
        var observableCollection = new ObservableCollection<TestItem>(items);

        using var dataSource = new ObservableCollectionDataSource<TestItem>(observableCollection);

        var collection = dataSource.Collection.ToList();

        Assert.Equal(2, collection.Count);
        Assert.Equal(1, collection[0].Id);
        Assert.Equal("two", collection[1].Name);
    }

    [Fact]
    public void DataSource_WorksWithNullableReferenceType()
    {
        var observableCollection = new ObservableCollection<string?>(["hello", null, "world"]);

        using var dataSource = new ObservableCollectionDataSource<string?>(observableCollection);

        var collection = dataSource.Collection.ToList();

        Assert.Equal(3, collection.Count);
        Assert.Null(collection[1]);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void ChangeNotification_WhenEditedAfterDispose_FiresOnlyForTheDisposal()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var signals = 0;
        var token = dataSource.GetChangeToken();
        token.RegisterChangeCallback(_ => signals++, null);

        dataSource.Dispose();

        observableCollection.Add(4);

        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task ChangeNotification_WorksWithMultipleRapidChanges()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var changeCount = 0;

        for (var i = 0; i < 5; i++)
        {
            var token = dataSource.GetChangeToken();
            var tcs = new TaskCompletionSource();
            token.RegisterChangeCallback(_ =>
            {
                Interlocked.Increment(ref changeCount);
                tcs.TrySetResult();
            }, null);

            observableCollection.Add(i + 10);
            await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(5, changeCount);
        Assert.Equal([1, 2, 3, 10, 11, 12, 13, 14], dataSource.Collection);
    }

    [Fact]
    public void ChangeToken_DoesNotSignal_WhenNoChangesMade()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var dataSource = new ObservableCollectionDataSource<int>(observableCollection);

        var token = dataSource.GetChangeToken();

        Assert.False(token.HasChanged);
    }

    #endregion

    #region Test Helpers

    private sealed class DisposableItem : IDisposable
    {
        public bool IsDisposed { get; private set; }
        public Action? OnDispose { get; init; }

        public void Dispose()
        {
            IsDisposed = true;
            OnDispose?.Invoke();
        }
    }

    private readonly struct DisposableStruct(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }

    private sealed record TestItem(int Id, string Name);

    private sealed class SubscriberCountingCollection(IEnumerable<int> items) : ObservableCollection<int>(items)
    {
        public int Subscribers { get; private set; }

        public override event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add
            {
                Subscribers++;
                base.CollectionChanged += value;
            }
            remove
            {
                Subscribers--;
                base.CollectionChanged -= value;
            }
        }
    }

    #endregion
}
