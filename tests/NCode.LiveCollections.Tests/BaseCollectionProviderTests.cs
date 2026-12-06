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

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Moq;
using NCode.LiveCollections.DataSources;

namespace NCode.LiveCollections.Tests;

public class BaseCollectionProviderTests
{
    #region Test Helpers

    private sealed class TestCollectionProvider : BaseCollectionProvider<int, IReadOnlyList<int>>
    {
        public int CreateCollectionCallCount { get; private set; }

        public TestCollectionProvider(ICollectionDataSource<int> dataSource, bool owns = true)
            : base(dataSource, owns)
        {
        }

        public TestCollectionProvider(
            ICollectionDataSource<int> dataSource,
            IEnumerable<ISupportChangeToken> additionalChangeTokenProducers,
            bool owns = true)
            : base(dataSource, additionalChangeTokenProducers, owns)
        {
        }

        public TestCollectionProvider(IEnumerable<ICollectionDataSource<int>> dataSources, bool owns = false)
            : base(dataSources, owns)
        {
        }

        public TestCollectionProvider(
            IEnumerable<ICollectionDataSource<int>> dataSources,
            IEnumerable<ISupportChangeToken> additionalChangeTokenProducers,
            bool owns = false)
            : base(dataSources, additionalChangeTokenProducers, owns)
        {
        }

        protected override IReadOnlyList<int> CreateCollection(IEnumerable<int> items)
        {
            CreateCollectionCallCount++;
            return items.ToList();
        }
    }

    private sealed class DefaultOwnershipCollectionProvider : BaseCollectionProvider<int, IReadOnlyList<int>>
    {
        public DefaultOwnershipCollectionProvider(ICollectionDataSource<int> dataSource)
            : base(dataSource)
        {
        }

        public DefaultOwnershipCollectionProvider(IEnumerable<ICollectionDataSource<int>> dataSources)
            : base(dataSources)
        {
        }

        public DefaultOwnershipCollectionProvider(
            ICollectionDataSource<int> dataSource,
            IEnumerable<ISupportChangeToken> additionalChangeTokenProducers)
            : base(dataSource, additionalChangeTokenProducers)
        {
        }

        public DefaultOwnershipCollectionProvider(
            IEnumerable<ICollectionDataSource<int>> dataSources,
            IEnumerable<ISupportChangeToken> additionalChangeTokenProducers)
            : base(dataSources, additionalChangeTokenProducers)
        {
        }

        protected override IReadOnlyList<int> CreateCollection(IEnumerable<int> items) => items.ToList();
    }

    private sealed class DisposeOverridesProvider(ICollectionDataSource<int> dataSource)
        : BaseCollectionProvider<int, IReadOnlyList<int>>(dataSource, owns: false)
    {
        public int DisposeCoreCount { get; private set; }

        public int DisposeAsyncCoreCount { get; private set; }

        protected override IReadOnlyList<int> CreateCollection(IEnumerable<int> items) => items.ToList();

        protected override void DisposeCore()
        {
            DisposeCoreCount++;
            base.DisposeCore();
        }

        protected override async ValueTask DisposeAsyncCore()
        {
            DisposeAsyncCoreCount++;
            await base.DisposeAsyncCore();
        }
    }

    private sealed class ImmutableArrayCollectionProvider(ICollectionDataSource<int> dataSource, bool owns = true)
        : BaseCollectionProvider<int, ImmutableArray<int>>(dataSource, owns)
    {
        private int _createCollectionCallCount;

        public int CreateCollectionCallCount => _createCollectionCallCount;

        protected override ImmutableArray<int> CreateCollection(IEnumerable<int> items)
        {
            Interlocked.Increment(ref _createCollectionCallCount);
            return [..items];
        }
    }

    private static void ResetObservableCollection(ObservableCollection<int> collection, IEnumerable<int> newItems)
    {
        collection.Clear();
        foreach (var item in newItems)
        {
            collection.Add(item);
        }
    }

    private sealed class FailingCollectionProvider(ICollectionDataSource<int> dataSource)
        : BaseCollectionProvider<int, IReadOnlyList<int>>(dataSource, owns: false)
    {
        public bool Fail { get; set; }

        protected override IReadOnlyList<int> CreateCollection(IEnumerable<int> items) =>
            Fail ? throw new InvalidOperationException() : items.ToList();
    }

    private sealed class SelfDisposingCollectionProvider(ICollectionDataSource<int> dataSource, int disposeOnCall = 1)
        : BaseCollectionProvider<int, IReadOnlyList<int>>(dataSource, owns: false)
    {
        private int _callCount;

        protected override IReadOnlyList<int> CreateCollection(IEnumerable<int> items)
        {
            if (++_callCount == disposeOnCall)
            {
                Assert.True(DisposeAsync().AsTask().IsCompletedSuccessfully);
            }

            return items.ToList();
        }
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public async Task Constructor_WithSingleDataSource_CreatesProvider()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);

        await using var provider = new TestCollectionProvider(dataSource);

        Assert.NotNull(provider);
    }

    [Fact]
    public async Task Constructor_WithSingleDataSourceAndOwnsTrue_CreatesProvider()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);

        await using var provider = new TestCollectionProvider(dataSource, owns: true);

        Assert.NotNull(provider);
    }

    [Fact]
    public async Task Constructor_WithSingleDataSourceAndOwnsFalse_CreatesProvider()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);

        await using var provider = new TestCollectionProvider(dataSource, owns: false);

        Assert.NotNull(provider);
        dataSource.Dispose();
    }

    [Fact]
    public async Task Constructor_WithSingleDataSourceAndAdditionalChangeTokenProducers_CreatesProvider()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        using var additionalProducer = new TestChangeTokenProducer();

        await using var provider = new TestCollectionProvider(dataSource, [additionalProducer]);

        Assert.NotNull(provider);
    }

    [Fact]
    public async Task Constructor_WithMultipleDataSources_CreatesProvider()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([1, 2, 3]);
        var dataSource2 = new StaticCollectionDataSource<int>([4, 5, 6]);

        await using var provider = new TestCollectionProvider([dataSource1, dataSource2]);

        Assert.NotNull(provider);
        dataSource1.Dispose();
        dataSource2.Dispose();
    }

    [Fact]
    public async Task Constructor_WithMultipleDataSourcesAndOwnsTrue_CreatesProvider()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([1, 2, 3]);
        var dataSource2 = new StaticCollectionDataSource<int>([4, 5, 6]);

        await using var provider = new TestCollectionProvider([dataSource1, dataSource2], owns: true);

        Assert.NotNull(provider);
    }

    [Fact]
    public async Task Constructor_WithSingleDataSourceAndNoOwns_DisposesItOnDisposeAsync()
    {
        var dataSource = new RecordingDataSource();
        var provider = new DefaultOwnershipCollectionProvider(dataSource);

        await provider.DisposeAsync();

        Assert.Equal(1, dataSource.DisposeAsyncCount);
    }

    [Fact]
    public async Task Constructor_WithMultipleDataSourcesAndNoOwns_DisposesThemOnDisposeAsync()
    {
        var dataSource1 = new RecordingDataSource();
        var dataSource2 = new RecordingDataSource();
        var provider = new DefaultOwnershipCollectionProvider([dataSource1, dataSource2]);

        await provider.DisposeAsync();

        Assert.Equal(1, dataSource1.DisposeAsyncCount);
        Assert.Equal(1, dataSource2.DisposeAsyncCount);
    }

    [Fact]
    public void Constructor_WithMultipleDataSourcesAndNoOwns_DisposesThemOnDispose()
    {
        var dataSource1 = new RecordingDataSource();
        var dataSource2 = new RecordingDataSource();
        var provider = new DefaultOwnershipCollectionProvider([dataSource1, dataSource2]);

        provider.Dispose();

        Assert.Equal(1, dataSource1.DisposeCount);
        Assert.Equal(1, dataSource2.DisposeCount);
    }

    [Fact]
    public async Task Constructor_WithSingleDataSourceProducersAndNoOwns_DisposesTheSourceButNotTheProducer()
    {
        var dataSource = new RecordingDataSource();
        var producer = new RecordingDataSource();
        var provider = new DefaultOwnershipCollectionProvider(dataSource, [producer]);

        await provider.DisposeAsync();

        Assert.Equal(1, dataSource.DisposeAsyncCount);
        Assert.Equal(0, producer.DisposeAsyncCount);
    }

    [Fact]
    public async Task Constructor_WithMultipleDataSourcesProducersAndNoOwns_DisposesTheSourcesButNotTheProducer()
    {
        var dataSource1 = new RecordingDataSource();
        var dataSource2 = new RecordingDataSource();
        var producer = new RecordingDataSource();
        var provider = new DefaultOwnershipCollectionProvider([dataSource1, dataSource2], [producer]);

        await provider.DisposeAsync();

        Assert.Equal(1, dataSource1.DisposeAsyncCount);
        Assert.Equal(1, dataSource2.DisposeAsyncCount);
        Assert.Equal(0, producer.DisposeAsyncCount);
    }

    [Fact]
    public async Task Constructor_WithMultipleDataSourcesAndAdditionalChangeTokenProducers_CreatesProvider()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([1, 2, 3]);
        var dataSource2 = new StaticCollectionDataSource<int>([4, 5, 6]);
        using var additionalProducer = new TestChangeTokenProducer();

        await using var provider = new TestCollectionProvider([dataSource1, dataSource2], [additionalProducer]);

        Assert.NotNull(provider);
        dataSource1.Dispose();
        dataSource2.Dispose();
    }

    [Fact]
    public void Constructor_WhenDataSourceIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider((ICollectionDataSource<int>)null!));

        Assert.Equal("dataSource", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithAdditionalProducers_WhenDataSourceIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider((ICollectionDataSource<int>)null!, []));

        Assert.Equal("dataSource", exception.ParamName);
    }

    [Fact]
    public void Constructor_WhenAdditionalChangeTokenProducersIsNull_ThrowsArgumentNullException()
    {
        var dataSource = new Mock<ICollectionDataSource<int>>(MockBehavior.Strict).Object;

        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider(dataSource, null!));

        Assert.Equal("additionalChangeTokenProducers", exception.ParamName);
    }

    [Fact]
    public void Constructor_WhenDataSourcesIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider((IEnumerable<ICollectionDataSource<int>>)null!));

        Assert.Equal("dataSources", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithMultipleDataSourcesAndAdditionalProducers_WhenDataSourcesIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider((IEnumerable<ICollectionDataSource<int>>)null!, []));

        Assert.Equal("dataSources", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithMultipleDataSources_WhenAdditionalChangeTokenProducersIsNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new TestCollectionProvider([], null!));

        Assert.Equal("additionalChangeTokenProducers", exception.ParamName);
    }

    #endregion

    #region Collection Property Tests

    [Fact]
    public async Task Collection_ReturnsItemsFromDataSource()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var collection = provider.Collection;

        Assert.Equal([1, 2, 3], collection);
    }

    [Fact]
    public async Task Collection_LazilyInitializesCollection()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        Assert.Equal(0, provider.CreateCollectionCallCount);

        _ = provider.Collection;

        Assert.Equal(1, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task Collection_ReturnsCachedCollectionOnSubsequentAccess()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var first = provider.Collection;
        var second = provider.Collection;

        Assert.Same(first, second);
        Assert.Equal(1, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task Collection_AggregatesMultipleDataSources()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([1, 2, 3]);
        var dataSource2 = new StaticCollectionDataSource<int>([4, 5, 6]);
        await using var provider = new TestCollectionProvider([dataSource1, dataSource2], owns: true);

        var collection = provider.Collection;

        Assert.Equal([1, 2, 3, 4, 5, 6], collection);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task ChangeNotification_WhenAnyOfSeveralDataSourcesChanges_RebuildsAndSignalsTheToken(int changedIndex)
    {
        ObservableCollection<int>[] items = [[1], [2]];
        using var dataSource1 = new ObservableCollectionDataSource<int>(items[0]);
        using var dataSource2 = new ObservableCollectionDataSource<int>(items[1]);
        await using var provider = new TestCollectionProvider([dataSource1, dataSource2]);
        _ = provider.Collection;
        var token = provider.GetChangeToken();

        items[changedIndex].Add(3);

        Assert.True(token.HasChanged);
        Assert.Equal(2, provider.CreateCollectionCallCount);
        Assert.Equal(changedIndex == 0 ? [1, 3, 2] : [1, 2, 3], provider.Collection);
    }

    [Fact]
    public async Task ChangeNotification_WhenAnAdditionalProducerOfSeveralDataSourcesSignals_RebuildsAndSignalsTheToken()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([1]);
        var dataSource2 = new StaticCollectionDataSource<int>([2]);
        using var producer = new TestChangeTokenProducer();
        await using var provider = new TestCollectionProvider([dataSource1, dataSource2], [producer], owns: true);
        _ = provider.Collection;
        var token = provider.GetChangeToken();

        producer.TriggerChange();

        Assert.True(token.HasChanged);
        Assert.Equal(2, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task Collection_ThrowsObjectDisposedException_WhenDisposed()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        var provider = new TestCollectionProvider(dataSource);

        await provider.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    [Fact]
    public async Task Collection_WhenCollectionIsStruct_ReturnsSourceItemsOnFirstRead()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new ImmutableArrayCollectionProvider(dataSource);

        var collection = provider.Collection;
        var actual = collection.ToArray();

        Assert.False(collection.IsDefault);
        Assert.Equal<int>([1, 2, 3], actual);
    }

    [Fact]
    public async Task Collection_WhenOnlyCollectionIsRead_PicksUpSourceChange()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new ImmutableArrayCollectionProvider(observableDataSource, owns: false);
        _ = provider.Collection;

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        var actual = provider.Collection.ToArray();

        Assert.Equal<int>([4, 5, 6], actual);
    }

    [Fact]
    public async Task Collection_WhenCollectionIsStructAndDisposed_ThrowsObjectDisposedException()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        var provider = new ImmutableArrayCollectionProvider(dataSource);
        _ = provider.Collection;

        await provider.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    [Fact]
    public void Collection_WhenCreateCollectionDisposesProviderDuringFirstBuild_ThrowsObjectDisposedExceptionAndCachesNothing()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        var provider = new SelfDisposingCollectionProvider(dataSource);

        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    #endregion

    #region ICollectionDataSource Implementation Tests

    [Fact]
    public async Task ICollectionDataSource_Collection_ReturnsItemsFromDataSource()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);
        ICollectionDataSource<int> dataSourceInterface = provider;

        var collection = dataSourceInterface.Collection;

        Assert.Equal([1, 2, 3], collection);
    }

    #endregion

    #region GetChangeToken Tests

    [Fact]
    public async Task GetChangeToken_ReturnsNonNullToken()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var token = provider.GetChangeToken();

        Assert.NotNull(token);
    }

    [Fact]
    public async Task GetChangeToken_ReturnsCachedTokenOnSubsequentCalls()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var first = provider.GetChangeToken();
        var second = provider.GetChangeToken();

        Assert.Same(first, second);
    }

    [Fact]
    public async Task GetChangeToken_HasChangedIsFalse_Initially()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var token = provider.GetChangeToken();

        Assert.False(token.HasChanged);
    }

    [Fact]
    public async Task GetChangeToken_ActiveChangeCallbacksIsTrue()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var token = provider.GetChangeToken();

        Assert.True(token.ActiveChangeCallbacks);
    }

    [Fact]
    public async Task GetChangeToken_ThrowsObjectDisposedException_WhenDisposed()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        var provider = new TestCollectionProvider(dataSource);

        await provider.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => provider.GetChangeToken());
    }

    [Fact]
    public async Task GetChangeToken_WhenCollectionIsStructAndDisposed_ThrowsObjectDisposedException()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        var provider = new ImmutableArrayCollectionProvider(dataSource);
        _ = provider.Collection;

        await provider.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(() => provider.GetChangeToken());
    }

    #endregion

    #region Change Notification Tests

    [Fact]
    public async Task ChangeToken_SignalsChange_WhenDataSourceChanges()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        var token = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        var hasChangedBefore = token.HasChanged;
        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.False(hasChangedBefore);
        Assert.True(token.HasChanged);
    }

    [Fact]
    public async Task ChangeToken_CallbackIsInvoked_WhenDataSourceChanges()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        var token = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(tcs.Task.IsCompleted);
    }

    [Fact]
    public async Task Collection_RefreshesAutomatically_WhenDataSourceChanges()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        var initialCollection = provider.Collection;
        var token = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        Assert.Equal([1, 2, 3], initialCollection);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        var updatedCollection = provider.Collection;

        Assert.Equal([4, 5, 6], updatedCollection);
        Assert.NotSame(initialCollection, updatedCollection);
    }

    [Fact]
    public async Task GetChangeToken_ReturnsNewToken_AfterChange()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        var originalToken = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        originalToken.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        var newToken = provider.GetChangeToken();

        Assert.NotSame(originalToken, newToken);
        Assert.True(originalToken.HasChanged);
        Assert.False(newToken.HasChanged);
    }

    [Fact]
    public async Task CreateCollection_CalledAgain_WhenDataSourceChanges()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        _ = provider.Collection;
        var token = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        Assert.Equal(1, provider.CreateCollectionCallCount);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(provider.CreateCollectionCallCount > 1);
    }

    [Fact]
    public async Task AdditionalChangeTokenProducer_TriggersRefresh_WhenItChanges()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        using var additionalProducer = new TestChangeTokenProducer();
        await using var provider = new TestCollectionProvider(dataSource, [additionalProducer]);
        _ = provider.Collection;
        var originalToken = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        originalToken.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        Assert.Equal(1, provider.CreateCollectionCallCount);

        additionalProducer.TriggerChange();
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.True(originalToken.HasChanged);
        Assert.Equal(2, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task ChangeNotification_WhenCreateCollectionThrows_KeepsPreviousCollection()
    {
        var items = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(items);
        await using var provider = new FailingCollectionProvider(dataSource);
        var previous = provider.Collection;

        provider.Fail = true;
        var exception = Record.Exception(() => items.Add(2));

        Assert.Null(exception);
        Assert.Same(previous, provider.Collection);
        Assert.Equal([1], provider.Collection);
    }

    [Fact]
    public async Task ChangeNotification_WhenCreateCollectionThrows_ThenSucceeds_SignalsTokenTakenBeforeFailure()
    {
        var items = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(items);
        await using var provider = new FailingCollectionProvider(dataSource);
        _ = provider.Collection;
        var token = provider.GetChangeToken();

        provider.Fail = true;
        items.Add(2);

        Assert.False(token.HasChanged);

        provider.Fail = false;
        items.Add(3);

        Assert.True(token.HasChanged);
        Assert.Equal([1, 2, 3], provider.Collection);
        var next = provider.GetChangeToken();

        Assert.False(next.HasChanged);
    }

    [Fact]
    public async Task ChangeNotification_WhenCreateCollectionThrows_KeepsCurrentChangeToken()
    {
        var items = new ObservableCollection<int>([1]);
        using var dataSource = new ObservableCollectionDataSource<int>(items);
        await using var provider = new FailingCollectionProvider(dataSource);
        _ = provider.Collection;
        var token = provider.GetChangeToken();

        provider.Fail = true;
        items.Add(2);

        var current = provider.GetChangeToken();

        Assert.Same(token, current);
    }

    [Fact]
    public void ChangeNotification_WhenCreateCollectionDisposesProviderDuringRebuild_CachesNothingAndSignalsOnlyTheDisposal()
    {
        var items = new ObservableCollection<int>([1]);
        using var source = new ObservableCollectionDataSource<int>(items);
        var provider = new SelfDisposingCollectionProvider(source, disposeOnCall: 2);
        _ = provider.Collection;
        var signals = 0;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        var exception = Record.Exception(() => items.Add(2));

        Assert.Null(exception);
        Assert.Equal(1, signals);
        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }
    #endregion

    #region Consumer Callback Exception Tests

    [Fact]
    public async Task ConsumerCallbackException_DoesNotReachTheSourceThatSignalled()
    {
        using var producer = new TestChangeTokenProducer();
        using var dataSource = new ObservableCollectionDataSource<int>([1]);
        await using var provider = new TestCollectionProvider(dataSource, [producer], owns: false);
        provider.GetChangeToken().RegisterChangeCallback(_ => throw new InvalidOperationException(), null);

        var exception = Record.Exception(producer.TriggerChange);

        Assert.Null(exception);
    }

    [Fact]
    public async Task ConsumerCallbackException_StillSignalsOtherConsumers()
    {
        using var producer = new TestChangeTokenProducer();
        using var dataSource = new ObservableCollectionDataSource<int>([1]);
        await using var provider = new TestCollectionProvider(dataSource, [producer], owns: false);
        var token = provider.GetChangeToken();
        var otherCallbackCount = 0;
        token.RegisterChangeCallback(_ => throw new InvalidOperationException(), null);
        token.RegisterChangeCallback(_ => otherCallbackCount++, null);

        producer.TriggerChange();

        Assert.Equal(1, otherCallbackCount);
    }

    [Fact]
    public async Task ConsumerCallbackException_StillRebuildsCollection()
    {
        using var producer = new TestChangeTokenProducer();
        using var dataSource = new ObservableCollectionDataSource<int>([1]);
        await using var provider = new TestCollectionProvider(dataSource, [producer], owns: false);
        _ = provider.Collection;
        provider.GetChangeToken().RegisterChangeCallback(_ => throw new InvalidOperationException(), null);

        producer.TriggerChange();

        Assert.Equal(2, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task ConsumerCallbackException_StillReplacesChangeToken()
    {
        using var producer = new TestChangeTokenProducer();
        using var dataSource = new ObservableCollectionDataSource<int>([1]);
        await using var provider = new TestCollectionProvider(dataSource, [producer], owns: false);
        var token = provider.GetChangeToken();
        token.RegisterChangeCallback(_ => throw new InvalidOperationException(), null);

        producer.TriggerChange();

        Assert.NotSame(token, provider.GetChangeToken());
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public async Task DisposeAsync_DisposesOwnedDataSource()
    {
        var mockDataSource = new Mock<IDisposableCollectionDataSource<int>>();
        mockDataSource.Setup(ds => ds.Collection).Returns([1, 2, 3]);
        mockDataSource.Setup(ds => ds.GetChangeToken()).Returns(NullChangeToken.Singleton);
        mockDataSource.Setup(ds => ds.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var provider = new TestCollectionProvider(mockDataSource.Object, owns: true);

        await provider.DisposeAsync();

        mockDataSource.Verify(ds => ds.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_DoesNotDisposeUnownedDataSource()
    {
        var mockDataSource = new Mock<IDisposableCollectionDataSource<int>>();
        mockDataSource.Setup(ds => ds.Collection).Returns([1, 2, 3]);
        mockDataSource.Setup(ds => ds.GetChangeToken()).Returns(NullChangeToken.Singleton);
        var provider = new TestCollectionProvider(mockDataSource.Object, owns: false);

        await provider.DisposeAsync();

        mockDataSource.Verify(ds => ds.DisposeAsync(), Times.Never);
    }

    [Fact]
    public async Task DisposeAsync_DisposesOwnedDataSourcesInComposite()
    {
        var mockDataSource1 = new Mock<IDisposableCollectionDataSource<int>>();
        mockDataSource1.Setup(ds => ds.Collection).Returns([1, 2, 3]);
        mockDataSource1.Setup(ds => ds.GetChangeToken()).Returns(NullChangeToken.Singleton);
        mockDataSource1.Setup(ds => ds.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var mockDataSource2 = new Mock<IDisposableCollectionDataSource<int>>();
        mockDataSource2.Setup(ds => ds.Collection).Returns([4, 5, 6]);
        mockDataSource2.Setup(ds => ds.GetChangeToken()).Returns(NullChangeToken.Singleton);
        mockDataSource2.Setup(ds => ds.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var provider = new TestCollectionProvider([mockDataSource1.Object, mockDataSource2.Object], owns: true);

        await provider.DisposeAsync();

        mockDataSource1.Verify(ds => ds.DisposeAsync(), Times.Once);
        mockDataSource2.Verify(ds => ds.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotent()
    {
        var mockDataSource = new Mock<IDisposableCollectionDataSource<int>>();
        mockDataSource.Setup(ds => ds.Collection).Returns([1, 2, 3]);
        mockDataSource.Setup(ds => ds.GetChangeToken()).Returns(NullChangeToken.Singleton);
        mockDataSource.Setup(ds => ds.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var provider = new TestCollectionProvider(mockDataSource.Object, owns: true);

        await provider.DisposeAsync();
        await provider.DisposeAsync();
        await provider.DisposeAsync();

        mockDataSource.Verify(ds => ds.DisposeAsync(), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_DisposesChangeTokenRegistrations()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var provider = new TestCollectionProvider(observableDataSource, owns: false);
        _ = provider.GetChangeToken();

        await provider.DisposeAsync();

        ResetObservableCollection(observableCollection, [4, 5, 6]);

        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    [Fact]
    public void Dispose_DisposesOwnedDataSourceSynchronously()
    {
        var dataSource = new RecordingDataSource();
        var provider = new TestCollectionProvider(dataSource, owns: true);

        provider.Dispose();

        Assert.Equal(1, dataSource.DisposeCount);
        Assert.Equal(0, dataSource.DisposeAsyncCount);
    }

    [Fact]
    public void Dispose_DoesNotDisposeUnownedDataSource()
    {
        var dataSource = new RecordingDataSource();
        var provider = new TestCollectionProvider(dataSource, owns: false);

        provider.Dispose();

        Assert.Equal(0, dataSource.DisposeCount);
    }

    [Fact]
    public void Dispose_DisposesOwnedDataSourcesInComposite()
    {
        var dataSource1 = new RecordingDataSource();
        var dataSource2 = new RecordingDataSource();
        var provider = new TestCollectionProvider([dataSource1, dataSource2], owns: true);

        provider.Dispose();

        Assert.Equal(1, dataSource1.DisposeCount);
        Assert.Equal(1, dataSource2.DisposeCount);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var dataSource = new RecordingDataSource();
        var provider = new TestCollectionProvider(dataSource, owns: true);

        provider.Dispose();
        provider.Dispose();

        Assert.Equal(1, dataSource.DisposeCount);
    }

    [Fact]
    public async Task Dispose_AfterDisposeAsync_DisposesNothingAgain()
    {
        var dataSource = new RecordingDataSource();
        var provider = new TestCollectionProvider(dataSource, owns: true);

        await provider.DisposeAsync();
        provider.Dispose();

        Assert.Equal(1, dataSource.DisposeAsyncCount);
        Assert.Equal(0, dataSource.DisposeCount);
    }

    [Fact]
    public void Dispose_DisposesChangeTokenRegistrations()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        var provider = new TestCollectionProvider(observableDataSource, owns: false);
        _ = provider.GetChangeToken();

        provider.Dispose();

        ResetObservableCollection(observableCollection, [4, 5, 6]);

        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
        Assert.Throws<ObjectDisposedException>(() => provider.GetChangeToken());
    }

    [Fact]
    public void Dispose_WhenAConsumerHoldsTheToken_SignalsItOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1]);
        var provider = new TestCollectionProvider(dataSource, owns: false);
        var signals = 0;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        provider.Dispose();

        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task DisposeAsync_WhenAConsumerHoldsTheToken_SignalsItOnce()
    {
        using var dataSource = new MutableCollectionDataSource<int>([1]);
        var provider = new TestCollectionProvider(dataSource, owns: false);
        var signals = 0;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        await provider.DisposeAsync();

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Dispose_WhenItOwnsASource_SignalsAfterDisposingIt()
    {
        var source = new RecordingDataSource();
        var provider = new TestCollectionProvider(source, owns: true);
        var disposalsSeen = -1;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(
            _ => disposalsSeen = source.DisposeCount,
            null
        );

        provider.Dispose();

        Assert.Equal(1, disposalsSeen);
    }

    [Fact]
    public async Task DisposeAsync_WhenItOwnsASource_SignalsAfterDisposingIt()
    {
        var source = new RecordingDataSource();
        var provider = new TestCollectionProvider(source, owns: true);
        var disposalsSeen = -1;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(
            _ => disposalsSeen = source.DisposeAsyncCount,
            null
        );

        await provider.DisposeAsync();

        Assert.Equal(1, disposalsSeen);
    }

    [Fact]
    public void Dispose_WhenOwnedDataSourceIsOnlyAsyncDisposable_DisposesTheRestThenThrows()
    {
        var asyncOnly = new AsyncOnlyDataSource();
        var recording = new RecordingDataSource();
        var provider = new TestCollectionProvider([asyncOnly, recording], owns: true);

        var exception = Assert.Throws<InvalidOperationException>(() => provider.Dispose());

        Assert.Contains(nameof(IAsyncDisposable), exception.Message);
        Assert.Equal(1, recording.DisposeCount);
        Assert.False(asyncOnly.IsDisposed);
        Assert.Throws<ObjectDisposedException>(() => provider.Collection);
    }

    [Fact]
    public void Dispose_WhenOwnedDataSourceIsOnlyAsyncDisposable_SignalsOnceThenThrows()
    {
        var asyncOnly = new AsyncOnlyDataSource();
        var recording = new RecordingDataSource();
        var provider = new TestCollectionProvider([asyncOnly, recording], owns: true);
        var signals = 0;
        using var registration = provider.GetChangeToken().RegisterChangeCallback(_ => signals++, null);

        Assert.Throws<InvalidOperationException>(provider.Dispose);

        Assert.Equal(1, signals);
    }

    [Fact]
    public async Task DisposeAsync_WhenOwnedDataSourceIsOnlyAsyncDisposable_DisposesIt()
    {
        var asyncOnly = new AsyncOnlyDataSource();
        var provider = new TestCollectionProvider(asyncOnly, owns: true);

        await provider.DisposeAsync();

        Assert.True(asyncOnly.IsDisposed);
    }

    [Fact]
    public async Task Dispose_WhenSubclassOverridesBothCores_EachKindOfDisposalRunsItsOwnCore()
    {
        using var dataSource = new ObservableCollectionDataSource<int>([1]);
        var syncProvider = new DisposeOverridesProvider(dataSource);
        var asyncProvider = new DisposeOverridesProvider(dataSource);

        syncProvider.Dispose();
        await asyncProvider.DisposeAsync();

        Assert.Equal(1, syncProvider.DisposeCoreCount);
        Assert.Equal(0, syncProvider.DisposeAsyncCoreCount);
        Assert.Equal(0, asyncProvider.DisposeCoreCount);
        Assert.Equal(1, asyncProvider.DisposeAsyncCoreCount);
    }

    #endregion

    #region Thread Safety Tests

    [Fact]
    public async Task Collection_IsThreadSafe_ForConcurrentAccess()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() => provider.Collection)).ToArray();
        var results = await Task.WhenAll(tasks);

        var firstCollection = results[0];
        Assert.All(results, r => Assert.Same(firstCollection, r));
        Assert.Equal(1, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task Collection_WhenCollectionIsStruct_IsThreadSafeForConcurrentAccess()
    {
        const int readerCount = 8;
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new ImmutableArrayCollectionProvider(dataSource);
        using var startGate = new ManualResetEventSlim();

        var readers = Enumerable.Range(0, readerCount).Select(_ => Task.Factory.StartNew(
            () =>
            {
                startGate.Wait();
                return provider.Collection;
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default)).ToArray();
        startGate.Set();
        var results = await Task.WhenAll(readers);

        Assert.All(results, result => Assert.Equal(3, result.Length));
        Assert.Equal(1, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task GetChangeToken_IsThreadSafe_ForConcurrentAccess()
    {
        var dataSource = new StaticCollectionDataSource<int>([1, 2, 3]);
        await using var provider = new TestCollectionProvider(dataSource);

        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() => provider.GetChangeToken())).ToArray();
        var results = await Task.WhenAll(tasks);

        var firstToken = results[0];
        Assert.All(results, r => Assert.Same(firstToken, r));
    }

    [Fact]
    public async Task Collection_WhenSourceSignalsDuringConcurrentReads_NeverReturnsNullOrDifferentItems()
    {
        const int signalCount = 500;
        const int readerCount = 4;
        int[] expected = [1, 2, 3, 4, 5];
        var dataSource = new StaticCollectionDataSource<int>(expected);
        using var producer = new TestChangeTokenProducer();
        await using var provider = new TestCollectionProvider(dataSource, [producer]);
        _ = provider.Collection;

        var stop = false;
        var badReads = 0;
        var readCounts = new int[readerCount];
        var readySignals = Enumerable.Range(0, readerCount)
            .Select(_ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();

        var readers = Enumerable.Range(0, readerCount).Select(index => Task.Factory.StartNew(() =>
        {
            var reads = 0;

            void ReadOnce()
            {
                var collection = provider.Collection;
                if (collection is null || !collection.SequenceEqual(expected))
                    Interlocked.Increment(ref badReads);
                reads++;
            }

            ReadOnce();
            readySignals[index].SetResult();

            do
            {
                ReadOnce();
            } while (!Volatile.Read(ref stop));

            readCounts[index] = reads;
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        await Task.WhenAll(readySignals.Select(x => x.Task)).WaitAsync(TimeSpan.FromSeconds(30));

        for (var i = 0; i < signalCount; i++)
        {
            producer.TriggerChange();
        }

        Volatile.Write(ref stop, true);
        await Task.WhenAll(readers).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(0, badReads);
        Assert.All(readCounts, count => Assert.True(count >= 2));
        Assert.True(provider.CreateCollectionCallCount > 1);
        Assert.Equal(expected, provider.Collection);
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public async Task Collection_HandlesEmptyDataSource()
    {
        var dataSource = new StaticCollectionDataSource<int>([]);
        await using var provider = new TestCollectionProvider(dataSource);

        var collection = provider.Collection;

        Assert.Empty(collection);
    }

    [Fact]
    public async Task Collection_HandlesMultipleEmptyDataSources()
    {
        var dataSource1 = new StaticCollectionDataSource<int>([]);
        var dataSource2 = new StaticCollectionDataSource<int>([]);
        await using var provider = new TestCollectionProvider([dataSource1, dataSource2], owns: true);

        var collection = provider.Collection;

        Assert.Empty(collection);
    }

    [Fact]
    public async Task Collection_NotRefreshed_WhenOnlyChangeTokenWasAccessed()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        var token = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        token.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        Assert.Equal(0, provider.CreateCollectionCallCount);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(0, provider.CreateCollectionCallCount);

        var collection = provider.Collection;

        Assert.Equal([4, 5, 6], collection);
        Assert.Equal(1, provider.CreateCollectionCallCount);
    }

    [Fact]
    public async Task ChangeToken_NotRefreshed_WhenOnlyCollectionWasAccessedBeforeChange()
    {
        var observableCollection = new ObservableCollection<int>([1, 2, 3]);
        using var observableDataSource = new ObservableCollectionDataSource<int>(observableCollection);
        await using var provider = new TestCollectionProvider(observableDataSource, owns: false);
        _ = provider.Collection;
        var initialToken = provider.GetChangeToken();
        var tcs = new TaskCompletionSource();
        initialToken.RegisterChangeCallback(_ => tcs.TrySetResult(), null);

        ResetObservableCollection(observableCollection, [4, 5, 6]);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        var token = provider.GetChangeToken();

        Assert.False(token.HasChanged);
    }

    #endregion
}
