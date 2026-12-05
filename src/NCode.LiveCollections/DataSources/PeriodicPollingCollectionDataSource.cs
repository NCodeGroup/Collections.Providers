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

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using JetBrains.Annotations;
using Microsoft.Extensions.Primitives;
using NCode.LiveCollections.PeriodicPolling;
using NCode.Disposables;

#if NET10_0_OR_GREATER
using LockAlias = System.Threading.Lock;
#else
using LockAlias = object;
#endif

namespace NCode.LiveCollections.DataSources;

/// <summary>
/// Provides an implementation of <see cref="ICollectionDataSource{T}"/> that periodically polls
/// for changes from a remote or external data source.
/// </summary>
/// <typeparam name="TItem">The type of items in the collection.</typeparam>
/// <typeparam name="TState">
/// The type of the state parameter passed to the refresh delegate. This can be used to provide
/// context such as API clients, database connections, or configuration.
/// </typeparam>
/// <remarks>
/// <para>
/// This data source uses a <see cref="PeriodicTimer"/>, created on the constructor's <see cref="TimeProvider"/>,
/// to periodically invoke a refresh delegate that fetches updated data from an external source. If the
/// refresh indicates changes occurred, the collection is updated and the change token is signaled.
/// </para>
/// <para>
/// The timer ticks on a fixed period, and refreshes run one after another and never overlap.
/// A refresh that takes longer than the interval is followed at once by the next one.
/// </para>
/// <para>
/// This is ideal for scenarios where data must be fetched from sources that don't provide
/// push notifications, such as REST APIs, databases, or file systems.
/// </para>
/// <para>
/// Exception handling is customizable via the <see cref="HandleExceptionCallback"/>. By default,
/// exceptions are re-thrown, so the first refresh failure stops the polling. A handler that
/// throws also stops the polling. Provide a handler that returns to log errors and continue polling.
/// </para>
/// <para>
/// The handler receives only what the refresh throws. An exception thrown by a consumer's change callback,
/// which runs when the change token signals, is dropped and never reaches the handler or ends polling;
/// a consumer that wants to observe its own failures catches them in its callback.
/// </para>
/// </remarks>
/// <seealso cref="ICollectionDataSource{T}"/>
/// <seealso cref="RefreshCollectionCallback{TItem,TState}"/>
/// <seealso cref="HandleExceptionCallback"/>
/// <seealso cref="ICollectionDataSourceFactory.CreatePeriodicPolling{TItem,TState}"/>
[PublicAPI]
public sealed class PeriodicPollingCollectionDataSource<TItem, TState>
    : IAsyncDisposableCollectionDataSource<TItem>
{
    private LockAlias SyncObj { get; } = new();
    private bool IsDisposed { get; set; }
    private CancellationTokenSource? ChangeTokenSource { get; set; }
    private CancellationChangeToken? ConsumerChangeToken { get; set; }

    private TState State { get; }
    private IReadOnlyCollection<TItem> CurrentCollection { get; set; }
    private RefreshCollectionCallback<TItem, TState> RefreshCollectionAsync { get; }
    private HandleExceptionCallback HandleExceptionAsync { get; }

    private CancellationTokenSource PeriodicCancellationSource { get; } = new();
    private PeriodicTimer PeriodicTimer { get; }
    private Task PeriodicTimerTask { get; }

    /// <summary>
    /// Gets the polling loop, which completes once polling ends. It exists for tests, which await it to prove
    /// that polling ended; nothing in the library reads it.
    /// </summary>
    internal Task PollingTask => PeriodicTimerTask;

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// Returns the current cached collection. This collection is updated asynchronously by the
    /// periodic polling mechanism whenever the refresh delegate indicates changes have occurred.
    /// </para>
    /// <para>
    /// The collection is available immediately upon construction using the initial collection
    /// provided to the constructor.
    /// </para>
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown if the data source has been disposed.</exception>
    public IEnumerable<TItem> Collection
    {
        get
        {
            ThrowIfDisposed();
            return CurrentCollection;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PeriodicPollingCollectionDataSource{TItem,TState}"/> class
    /// and immediately starts the periodic polling timer.
    /// </summary>
    /// <param name="state">
    /// The state instance passed to the <paramref name="refreshCollectionAsync"/> delegate on each
    /// polling interval. This enables stateful refresh operations without closures.
    /// </param>
    /// <param name="initialCollection">
    /// The initial collection of items to use before the first refresh completes. This allows
    /// the data source to provide data immediately upon construction.
    /// </param>
    /// <param name="refreshInterval">
    /// The fixed period of the timer. A refresh that takes longer than the period is followed
    /// at once by the next one; the period is not measured from the end of each refresh.
    /// </param>
    /// <param name="refreshCollectionAsync">
    /// The delegate invoked periodically to fetch updated data from the external source.
    /// The delegate receives the current collection and state, and returns a result indicating
    /// whether the data has changed.
    /// </param>
    /// <param name="handleExceptionAsync">
    /// An optional delegate invoked when <paramref name="refreshCollectionAsync"/> throws an exception.
    /// If not provided (or set to <c>null</c>), the default behavior is to re-throw the exception,
    /// which stops the periodic polling. A handler that throws also stops it. Provide a handler
    /// that returns to log errors and continue polling.
    /// </param>
    /// <param name="timeProvider">
    /// The clock the polling timer ticks on. If not provided (or set to <c>null</c>),
    /// <see cref="TimeProvider.System"/> is used. Pass a fake clock, such as <c>FakeTimeProvider</c>,
    /// to fire ticks from a test.
    /// </param>
    /// <remarks>
    /// <para>
    /// The polling timer starts immediately upon construction. The first refresh occurs after
    /// the initial <paramref name="refreshInterval"/> elapses.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="initialCollection"/> or <paramref name="refreshCollectionAsync"/> is <c>null</c>.
    /// </exception>
    public PeriodicPollingCollectionDataSource(
        TState state,
        IReadOnlyCollection<TItem> initialCollection,
        TimeSpan refreshInterval,
        RefreshCollectionCallback<TItem, TState> refreshCollectionAsync,
        HandleExceptionCallback? handleExceptionAsync = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentNullException.ThrowIfNull(initialCollection);
        ArgumentNullException.ThrowIfNull(refreshCollectionAsync);

        State = state;
        CurrentCollection = initialCollection;
        RefreshCollectionAsync = refreshCollectionAsync;
        HandleExceptionAsync = handleExceptionAsync ?? DefaultHandleExceptionAsync;

        PeriodicTimer = new PeriodicTimer(refreshInterval, timeProvider ?? TimeProvider.System);
        PeriodicTimerTask = Task.Run(async () => await PeriodicTimerAsync());
    }

    private static ValueTask DefaultHandleExceptionAsync(
        ExceptionDispatchInfo exception,
        CancellationToken cancellationToken
    )
    {
        exception.Throw();
        return ValueTask.CompletedTask;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (IsDisposed) return;

        List<IDisposable?>? disposables;

        lock (SyncObj)
        {
            if (IsDisposed) return;
            IsDisposed = true;

            disposables =
            [
                PeriodicTimer,
                PeriodicTimerTask,
                PeriodicCancellationSource,
                ChangeTokenSource
            ];

            CurrentCollection = [];

            ChangeTokenSource = null;
            ConsumerChangeToken = null;
        }

        await PeriodicCancellationSource.CancelAsync();
        await PeriodicTimerTask;

        disposables.DisposeAll();
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// The change token is lazily initialized on first access. The returned token signals when
    /// the periodic refresh detects changes and updates the collection.
    /// </para>
    /// <para>
    /// Consumers should call this method again after receiving a change notification to
    /// obtain a new token for subsequent changes.
    /// </para>
    /// </remarks>
    /// <exception cref="ObjectDisposedException">Thrown if the data source has been disposed.</exception>
    public IChangeToken GetChangeToken()
    {
        EnsureChangeTokenInitialized();
        return ConsumerChangeToken;
    }

    [MemberNotNull(nameof(ConsumerChangeToken))]
    private void EnsureChangeTokenInitialized()
    {
        if (ConsumerChangeToken is not null) return;
        lock (SyncObj)
        {
            if (ConsumerChangeToken is not null) return;

            ThrowIfDisposed();
            RefreshChangeToken();
        }
    }

    [MemberNotNull(nameof(ConsumerChangeToken))]
    private void RefreshChangeToken()
    {
        ChangeTokenSource = new CancellationTokenSource();
        ConsumerChangeToken = new CancellationChangeToken(ChangeTokenSource.Token);
    }

    private async ValueTask PeriodicTimerAsync()
    {
        var cancellationToken = PeriodicCancellationSource.Token;
        try
        {
            while (await PeriodicTimer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    await InvokeRefreshCollectionAsync(cancellationToken);
                }
                catch (OperationCanceledException exception)
                    when (exception.CancellationToken == cancellationToken)
                {
                    return;
                }
                catch (Exception exception)
                {
                    await HandleExceptionAsync(
                        ExceptionDispatchInfo.Capture(exception),
                        cancellationToken
                    );
                }
            }
        }
        catch
        {
            // ignore
        }
    }

    private async ValueTask InvokeRefreshCollectionAsync(CancellationToken cancellationToken)
    {
        var result = await RefreshCollectionAsync(State, CurrentCollection, cancellationToken);
        if (result.IsChanged)
        {
            await NotifyChangeAsync(result.NewCollection);
        }
    }

    private async ValueTask NotifyChangeAsync(IReadOnlyCollection<TItem> newCollection)
    {
        if (IsDisposed) return;

        CancellationTokenSource? oldTokenSource = null;
        try
        {
            lock (SyncObj)
            {
                if (IsDisposed) return;

                oldTokenSource = ChangeTokenSource;

                ChangeTokenSource = null;
                ConsumerChangeToken = null;

                RefreshChangeToken();

                CurrentCollection = newCollection;
            }

            if (oldTokenSource is not null)
            {
                try
                {
                    await oldTokenSource.CancelAsync();
                }
                catch (AggregateException)
                {
                    // a consumer's callback threw; the exception is the consumer's to handle, so it is
                    // dropped rather than passed to the exception handler (ADR-1016)
                }
            }
        }
        finally
        {
            oldTokenSource?.Dispose();
        }
    }
}
