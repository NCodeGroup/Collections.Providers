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
using NCode.Disposables;

namespace NCode.LiveCollections;

/// <summary>
/// Owns the token source behind the change token that a source or provider hands to its consumers.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Swap"/> and <see cref="Close"/> do no locking: the owner calls them while it holds its lock, and then,
/// after it has released the lock, passes what <see cref="Swap"/> returns to <see cref="CancelAndDispose"/> or
/// disposes what <see cref="Close"/> returns, so that consumers' callbacks run outside it.
/// <see cref="Token"/> may be read without the lock.
/// </para>
/// </remarks>
/// <param name="owner">The object that exposes the token, named by the <see cref="ObjectDisposedException"/> thrown after <see cref="Close"/>.</param>
// the lock-then-swap-then-cancel order is ADR-1011's pattern
internal class ChangeSignal(object owner)
{
    /// <summary>
    /// Gets the object that exposes the token.
    /// </summary>
    private object Owner { get; } = owner;

    /// <summary>
    /// Gets or sets the source behind <see cref="Token"/>. Callers hold the owner's lock to change it.
    /// </summary>
    private CancellationTokenSource? TokenSource { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Close"/> has run, after which no token is created.
    /// </summary>
    private bool IsClosed { get; set; }

    /// <summary>
    /// Gets the token that consumers hold, or <c>null</c> until it is first created and after <see cref="Close"/>.
    /// </summary>
    public IChangeToken? Token { get; private set; }

    /// <summary>
    /// Returns the current token, creating it on first use.
    /// </summary>
    /// <param name="syncObj">The owner's lock, which this method takes.</param>
    /// <exception cref="ObjectDisposedException">The signal has been closed.</exception>
    public IChangeToken GetOrCreate(Lock syncObj)
    {
        lock (syncObj)
        {
            var token = Token;
            if (token is not null) return token;

            ObjectDisposedException.ThrowIf(IsClosed, Owner);
            return Create();
        }
    }

    /// <summary>
    /// Replaces the current token with a new one, but only when a consumer has asked for the current one.
    /// </summary>
    /// <returns>
    /// The token source to pass to <see cref="CancelAndDispose"/> once the lock is released,
    /// or <c>null</c> when no consumer holds a token.
    /// </returns>
    public CancellationTokenSource? Swap()
    {
        var oldTokenSource = TokenSource;

        TokenSource = null;
        Token = null;

        if (oldTokenSource is not null)
        {
            Create();
        }

        return oldTokenSource;
    }

    /// <summary>
    /// Closes the signal for good, so that no token is created afterwards.
    /// </summary>
    /// <returns>
    /// An object whose first disposal signals the current token once, which runs every consumer's change callback,
    /// and releases its source; the owner disposes it after it has released its lock and everything else it disposes.
    /// <c>null</c> when no consumer asked for a token.
    /// </returns>
    public IDisposable? Close()
    {
        var tokenSource = TokenSource;

        IsClosed = true;
        TokenSource = null;
        Token = null;

        if (tokenSource is null) return null;

        void SignalConsumers() => CancelAndDispose(tokenSource);

        return Disposable.Create(SignalConsumers);
    }

    /// <summary>
    /// Cancels a token source, which runs every consumer's change callback, drops the
    /// <see cref="AggregateException"/> that holds whatever those callbacks threw, and disposes the source.
    /// </summary>
    /// <param name="tokenSource">
    /// The token source that <see cref="Swap"/> returned or that <see cref="Close"/> closed, or <c>null</c> to do
    /// nothing.
    /// </param>
    public static void CancelAndDispose(CancellationTokenSource? tokenSource)
    {
        if (tokenSource is null) return;

        try
        {
            tokenSource.Cancel();
        }
        catch (AggregateException)
        {
            // a consumer's callback threw; the exception is the consumer's to handle, so it is dropped rather
            // than thrown into the code that signalled the change (ADR-1019, ADR-1016)
        }
        finally
        {
            tokenSource.Dispose();
        }
    }

    /// <summary>
    /// Creates a source and the token that consumers hold. Callers hold the owner's lock.
    /// </summary>
    private CancellationChangeToken Create()
    {
        var tokenSource = new CancellationTokenSource();
        var token = new CancellationChangeToken(tokenSource.Token);

        TokenSource = tokenSource;
        Token = token;

        return token;
    }
}
