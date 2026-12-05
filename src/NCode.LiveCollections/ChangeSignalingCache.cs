#region Copyright Preamble

//
//    Copyright @ 2026 NCode Group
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

#if NET10_0_OR_GREATER
using LockAlias = System.Threading.Lock;
#else
using LockAlias = object;
#endif

namespace NCode.LiveCollections;

/// <summary>
/// Caches a value that is rebuilt whenever one of its change token producers signals, and hands consumers a change
/// token that signals after each rebuild. This is ADR-1011's pattern, shared by providers and composite data sources.
/// </summary>
/// <typeparam name="TValue">The type of the cached value, which may be a value type.</typeparam>
/// <remarks>
/// <para>
/// Reads take no lock. The first read of the value or the token takes the lock, subscribes to the producers and builds
/// the value. A rebuild runs under the lock on the signalling thread, and the old token is cancelled after the lock
/// is released.
/// </para>
/// </remarks>
/// <param name="owner">The object that exposes the value, named by the <see cref="ObjectDisposedException"/> thrown after disposal.</param>
/// <param name="producers">The change token producers whose signals rebuild the value.</param>
/// <param name="build">Builds the value. It runs under the lock, and an exception it throws leaves the cache as it was.</param>
internal sealed class ChangeSignalingCache<TValue>(
    object owner,
    IReadOnlyCollection<ISupportChangeToken> producers,
    Func<TValue> build
)
{
    private object Owner { get; } = owner;
    private IReadOnlyCollection<ISupportChangeToken> Producers { get; } = producers;
    private Func<TValue> Build { get; } = build;

    private LockAlias SyncObj { get; } = new();
    private ChangeSignal Signal { get; } = new();
    private List<IDisposable>? Registrations { get; set; }

    /// <summary>
    /// Holds the built value by reference, so that "built" is distinguishable from
    /// <c>default(TValue)</c> when <typeparamref name="TValue"/> is a value type.
    /// </summary>
    private sealed class Snapshot(TValue value)
    {
        public TValue Value { get; } = value;
    }

    private Snapshot? Current { get; set; }

    /// <summary>
    /// Gets a value indicating whether <see cref="Close"/> has run.
    /// </summary>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Gets the cached value, building it and subscribing to the producers on the first read.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The cache has been closed.</exception>
    public TValue Value => (Current ?? Initialize()).Value;

    /// <summary>
    /// Gets the token that signals after the next rebuild, subscribing to the producers on the first call.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The cache has been closed.</exception>
    public IChangeToken GetChangeToken() => Signal.Token ?? InitializeChangeToken();

    /// <summary>
    /// Marks the cache disposed and drops what it caches.
    /// </summary>
    /// <param name="owned">What the owner disposes together with the cache, which come first in the result.</param>
    /// <returns>
    /// Everything for the caller to dispose after this call, outside the lock, or <c>null</c>
    /// when an earlier call has closed the cache already.
    /// </returns>
    public List<object>? Close(IEnumerable<object> owned)
    {
        if (IsDisposed) return null;

        lock (SyncObj)
        {
            if (IsDisposed) return null;
            IsDisposed = true;

            List<object> disposables = [..owned];

            if (Registrations is { Count: > 0 })
            {
                disposables.AddRange(Registrations);
            }

            if (Signal.Close() is { } tokenSource)
            {
                disposables.Add(tokenSource);
            }

            Current = null;
            Registrations = null;

            return disposables;
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, Owner);

    private Snapshot Initialize()
    {
        lock (SyncObj)
        {
            var snapshot = Current;
            if (snapshot is not null) return snapshot;

            ThrowIfDisposed();
            InitializeChangeToken();
            return Refresh();
        }
    }

    private IChangeToken InitializeChangeToken()
    {
        lock (SyncObj)
        {
            var token = Signal.Token;
            if (token is not null) return token;

            ThrowIfDisposed();
            Registrations =
            [
                ..Producers.Select(producer => ChangeToken.OnChange(producer.GetChangeToken, HandleChange)),
            ];
            return Signal.GetOrCreate();
        }
    }

    private void HandleChange()
    {
        if (IsDisposed) return;

        CancellationTokenSource? oldTokenSource;

        lock (SyncObj)
        {
            if (IsDisposed) return;

            // rebuild first, so a failure leaves the cached value and the change token as they were
            var snapshot = Current is not null ? Create() : null;

            // the build may have disposed the owner, which must not cache a value or a token afterwards
            if (IsDisposed) return;

            oldTokenSource = Signal.Swap();

            if (snapshot is not null)
            {
                Current = snapshot;
            }
        }

        // this triggers the consumers' token, and most importantly after the value has been rebuilt
        ChangeSignal.CancelAndDispose(oldTokenSource);
    }

    // callers hold the lock
    private Snapshot Refresh()
    {
        var snapshot = Create();
        ThrowIfDisposed();
        Current = snapshot;
        return snapshot;
    }

    // callers hold the lock
    private Snapshot Create() => new(Build());
}
