#region Copyright Preamble

// Copyright @ 2026 NCode Group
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
using Microsoft.Extensions.Primitives;

namespace NCode.LiveCollections.Tests;

public class ChangeSignalingCacheTests
{
    #region Test Helpers

    private sealed class TestProducer : ISupportChangeToken
    {
        private ChangeSignal Signal { get; } = new();

        public IChangeToken GetChangeToken() => Signal.GetOrCreate();

        public void TriggerChange() => ChangeSignal.CancelAndDispose(Signal.Swap());
    }

    private sealed class Counter
    {
        public int Builds { get; private set; }

        public bool Fail { get; set; }

        public int Build()
        {
            Builds++;
            if (Fail) throw new InvalidOperationException("build failed");
            return Builds;
        }
    }

    private static ChangeSignalingCache<int> CreateCache(TestProducer producer, Counter counter) =>
        new(new object(), [producer], counter.Build);

    #endregion

    #region Value Property Tests

    [Fact]
    public void Value_OnFirstRead_BuildsOnceAndCaches()
    {
        var counter = new Counter();
        var cache = CreateCache(new TestProducer(), counter);

        var first = cache.Value;
        var second = cache.Value;

        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Equal(1, counter.Builds);
    }

    [Fact]
    public void Value_WithAValueTypeValue_ReturnsTheBuiltValue()
    {
        var cache = new ChangeSignalingCache<ImmutableArray<int>>(new object(), [], () => [1, 2, 3]);

        Assert.False(cache.Value.IsDefault);
        Assert.True(cache.Value.SequenceEqual([1, 2, 3]));
    }

    [Fact]
    public void Value_ForConcurrentReads_BuildsOnce()
    {
        var counter = new Counter();
        var cache = CreateCache(new TestProducer(), counter);

        Parallel.For(0, 100, _ => Assert.Equal(1, cache.Value));

        Assert.Equal(1, counter.Builds);
    }

    [Fact]
    public void Value_AfterClose_ThrowsObjectDisposedException()
    {
        var cache = new ChangeSignalingCache<int>(new Counter(), [], () => 1);
        cache.Close([]);

        var exception = Assert.Throws<ObjectDisposedException>(() => cache.Value);

        Assert.Contains(nameof(Counter), exception.ObjectName, StringComparison.Ordinal);
    }

    #endregion

    #region GetChangeToken Tests

    [Fact]
    public void GetChangeToken_OnFirstCall_SubscribesWithoutBuilding()
    {
        var counter = new Counter();
        var producer = new TestProducer();
        var cache = CreateCache(producer, counter);
        var token = cache.GetChangeToken();

        producer.TriggerChange();

        Assert.True(token.HasChanged);
        Assert.Equal(0, counter.Builds);
    }

    [Fact]
    public void GetChangeToken_UntilASignal_ReturnsTheSameToken()
    {
        var cache = CreateCache(new TestProducer(), new Counter());

        Assert.Same(cache.GetChangeToken(), cache.GetChangeToken());
    }

    [Fact]
    public void GetChangeToken_AfterClose_ThrowsObjectDisposedException()
    {
        var cache = CreateCache(new TestProducer(), new Counter());
        cache.Close([]);

        Assert.Throws<ObjectDisposedException>(cache.GetChangeToken);
    }

    #endregion

    #region Signal Tests

    [Fact]
    public void Signal_AfterTheFirstRead_RebuildsAndSwapsTheToken()
    {
        var producer = new TestProducer();
        var cache = CreateCache(producer, new Counter());
        _ = cache.Value;
        var oldToken = cache.GetChangeToken();

        producer.TriggerChange();

        Assert.Equal(2, cache.Value);
        Assert.True(oldToken.HasChanged);
        Assert.NotSame(oldToken, cache.GetChangeToken());
        Assert.False(cache.GetChangeToken().HasChanged);
    }

    [Fact]
    public void Signal_SignalsTheOldTokenAfterTheValueIsRebuilt()
    {
        var producer = new TestProducer();
        var cache = CreateCache(producer, new Counter());
        _ = cache.Value;
        var valueSeenByConsumer = 0;
        using var registration = cache.GetChangeToken().RegisterChangeCallback(_ => valueSeenByConsumer = cache.Value, null);

        producer.TriggerChange();

        Assert.Equal(2, valueSeenByConsumer);
    }

    [Fact]
    public void Signal_WhenTheBuildThrows_KeepsTheValueAndTheToken()
    {
        var counter = new Counter();
        var producer = new TestProducer();
        var cache = CreateCache(producer, counter);
        var value = cache.Value;
        var token = cache.GetChangeToken();

        counter.Fail = true;
        producer.TriggerChange();

        Assert.Equal(value, cache.Value);
        Assert.Same(token, cache.GetChangeToken());
        Assert.False(token.HasChanged);

        counter.Fail = false;
        producer.TriggerChange();

        Assert.True(token.HasChanged);
        Assert.Equal(3, cache.Value);
    }

    [Fact]
    public void Signal_WhenAConsumerCallbackThrows_DoesNotThrowIntoTheProducer()
    {
        var producer = new TestProducer();
        var cache = CreateCache(producer, new Counter());
        _ = cache.Value;
        using var registration = cache.GetChangeToken().RegisterChangeCallback(_ => throw new InvalidOperationException("consumer"), null);

        var exception = Record.Exception(producer.TriggerChange);

        Assert.Null(exception);
        Assert.Equal(2, cache.Value);
    }

    [Fact]
    public void Signal_AfterClose_DoesNothing()
    {
        var counter = new Counter();
        var producer = new TestProducer();
        var cache = CreateCache(producer, counter);
        _ = cache.Value;
        cache.Close([]);

        producer.TriggerChange();

        Assert.Equal(1, counter.Builds);
    }

    #endregion

    #region Close Tests

    [Fact]
    public void Close_ReturnsOwnedThenRegistrationsThenTheTokenSource()
    {
        var owned = new object();
        var cache = CreateCache(new TestProducer(), new Counter());
        _ = cache.Value;

        var disposables = cache.Close([owned]);

        Assert.NotNull(disposables);
        Assert.Equal(3, disposables.Count);
        Assert.Same(owned, disposables[0]);
        Assert.IsAssignableFrom<IDisposable>(disposables[1]);
        Assert.IsType<CancellationTokenSource>(disposables[2]);
    }

    [Fact]
    public void Close_BeforeAnyRead_ReturnsOnlyOwned()
    {
        var owned = new object();
        var cache = CreateCache(new TestProducer(), new Counter());

        var disposables = cache.Close([owned]);

        Assert.NotNull(disposables);
        Assert.Same(owned, Assert.Single(disposables));
        Assert.True(cache.IsDisposed);
    }

    [Fact]
    public void Close_Twice_ReturnsNullTheSecondTime()
    {
        var cache = CreateCache(new TestProducer(), new Counter());

        Assert.NotNull(cache.Close([]));
        Assert.Null(cache.Close([]));
    }

    #endregion
}
