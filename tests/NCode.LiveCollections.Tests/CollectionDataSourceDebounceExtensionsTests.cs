// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.Time.Testing;
using NCode.LiveCollections.DataSources;

namespace NCode.LiveCollections.Tests;

public class CollectionDataSourceDebounceExtensionsTests
{
    private static TimeSpan QuietPeriod { get; } = TimeSpan.FromMilliseconds(200);

    private static RecordingTimeProvider CreateTimeProvider()
    {
        var start = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var fake = new FakeTimeProvider(start);
        return new RecordingTimeProvider(fake);
    }

    #region Debounce Tests

    [Fact]
    public void Debounce_WhenCreated_NeitherReadsNorSubscribes()
    {
        var time = CreateTimeProvider();
        using var inner = new MutableCollectionDataSource<int>([1, 2]);
        var source = new ControlledDataSource(inner);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);

        Assert.Equal(0, source.Reads);
        Assert.Equal(0, source.TokenRequests);
        Assert.Empty(time.Timers);
    }

    [Fact]
    public void Debounce_WhenABurstEnds_SignalsOnceAfterTheQuietPeriod()
    {
        var time = CreateTimeProvider();
        using var source = new MutableCollectionDataSource<int>([1, 2]);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);
        var signals = 0;
        using var registration = ChangeToken.OnChange(debounced.GetChangeToken, () => signals++);

        for (var item = 3; item < 8; item++)
        {
            source.Add(item);
        }

        time.Advance(QuietPeriod);

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Debounce_BeforeTheQuietPeriodEnds_DoesNotSignal()
    {
        var time = CreateTimeProvider();
        using var source = new MutableCollectionDataSource<int>([1, 2]);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);
        var signals = 0;
        using var registration = ChangeToken.OnChange(debounced.GetChangeToken, () => signals++);
        var almost = TimeSpan.FromMilliseconds(199);

        source.Add(3);
        time.Advance(almost);

        Assert.Equal(0, signals);
    }

    [Fact]
    public void Debounce_WhenTheSourceSignalsDuringTheQuietPeriod_RestartsIt()
    {
        var time = CreateTimeProvider();
        using var source = new MutableCollectionDataSource<int>([1, 2]);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);
        var signals = 0;
        using var registration = ChangeToken.OnChange(debounced.GetChangeToken, () => signals++);
        var step = TimeSpan.FromMilliseconds(150);

        source.Add(3);
        time.Advance(step);
        source.Add(4);
        time.Advance(step);

        Assert.Equal(0, signals);
    }

    [Fact]
    public void Debounce_WhenTheRestartedQuietPeriodEnds_SignalsOnce()
    {
        var time = CreateTimeProvider();
        using var source = new MutableCollectionDataSource<int>([1, 2]);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);
        var signals = 0;
        using var registration = ChangeToken.OnChange(debounced.GetChangeToken, () => signals++);
        var step = TimeSpan.FromMilliseconds(150);
        var rest = TimeSpan.FromMilliseconds(50);

        source.Add(3);
        time.Advance(step);
        source.Add(4);
        time.Advance(step);
        time.Advance(rest);

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Debounce_WhenOnlyTheTokenWasRead_SignalsWithoutReadingTheSource()
    {
        var time = CreateTimeProvider();
        using var inner = new MutableCollectionDataSource<int>([1, 2]);
        var source = new ControlledDataSource(inner);
        using var debounced = source.Debounce(QuietPeriod, time, owns: false);
        var signals = 0;
        using var registration = ChangeToken.OnChange(debounced.GetChangeToken, () => signals++);

        inner.Add(3);
        time.Advance(QuietPeriod);

        Assert.Equal(1, signals);
        Assert.Equal(0, source.Reads);
    }

    [Fact]
    public void Debounce_WhenTheSourceIsAProvider_FollowsTheProvider()
    {
        var time = CreateTimeProvider();
        using var source = new MutableCollectionDataSource<int>([1, 2]);
        using var provider = new CollectionProvider<int, List<int>>(
            items => items.ToList(),
            source,
            owns: false);
        using var debounced = provider.Debounce(QuietPeriod, time, owns: false);
        Assert.Equal([1, 2], debounced.Collection);
        var token = debounced.GetChangeToken();

        source.Add(3);
        time.Advance(QuietPeriod);

        Assert.True(token.HasChanged);
        Assert.Equal([1, 2, 3], debounced.Collection);
    }

    #endregion

    private sealed class RecordingTimeProvider(FakeTimeProvider inner) : TimeProvider
    {
        public List<RecordingTimer> Timers { get; } = [];

        public void Advance(TimeSpan delta) => inner.Advance(delta);

        public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = inner.CreateTimer(callback, state, dueTime, period);
            var recording = new RecordingTimer(timer);
            Timers.Add(recording);
            return recording;
        }
    }

    private sealed class RecordingTimer(ITimer inner) : ITimer
    {
        public int DisposeCount { get; private set; }

        public int DisposeAsyncCount { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period) => inner.Change(dueTime, period);

        public void Dispose()
        {
            DisposeCount++;
            inner.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            DisposeAsyncCount++;
            return inner.DisposeAsync();
        }
    }

    private sealed class ControlledDataSource(MutableCollectionDataSource<int> inner) : ICollectionDataSource<int>
    {
        public int Reads { get; private set; }

        public int TokenRequests { get; private set; }

        public bool ThrowOnRead { get; set; }

        public Action? OnRead { get; set; }

        public IEnumerable<int> Collection
        {
            get
            {
                Reads++;
                OnRead?.Invoke();
                if (ThrowOnRead) throw new InvalidOperationException("The source failed.");
                return inner.Collection;
            }
        }

        public IChangeToken GetChangeToken()
        {
            TokenRequests++;
            return inner.GetChangeToken();
        }
    }
}
