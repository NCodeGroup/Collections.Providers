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

namespace NCode.LiveCollections;

/// <summary>
/// Owns the token source behind the change token that a source or provider hands to its consumers.
/// </summary>
/// <remarks>
/// <para>
/// The type does no locking of its own. The owner calls <see cref="GetOrCreate"/>, <see cref="Swap"/> and
/// <see cref="Close"/> while it holds its lock, and then calls <see cref="CancelAndDispose"/> after it has released
/// the lock, so that consumers' callbacks run outside it (ADR-1011). <see cref="Token"/> may be read without the lock.
/// </para>
/// </remarks>
internal sealed class ChangeSignal
{
    private CancellationTokenSource? TokenSource { get; set; }

    /// <summary>
    /// Gets the token that consumers hold, or <c>null</c> until it is first created and after <see cref="Close"/>.
    /// </summary>
    public IChangeToken? Token { get; private set; }

    /// <summary>
    /// Returns the current token, creating it on first use.
    /// </summary>
    public IChangeToken GetOrCreate() => Token ?? Create();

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
    /// Drops the current token for good.
    /// </summary>
    /// <returns>The token source for the caller to dispose, or <c>null</c> when there is none.</returns>
    public CancellationTokenSource? Close()
    {
        var tokenSource = TokenSource;

        TokenSource = null;
        Token = null;

        return tokenSource;
    }

    /// <summary>
    /// Cancels a token source, which runs every consumer's change callback, drops the
    /// <see cref="AggregateException"/> that holds whatever those callbacks threw, and disposes the source.
    /// </summary>
    /// <param name="tokenSource">The token source that <see cref="Swap"/> returned, or <c>null</c> to do nothing.</param>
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

    private CancellationChangeToken Create()
    {
        var tokenSource = new CancellationTokenSource();
        var token = new CancellationChangeToken(tokenSource.Token);

        TokenSource = tokenSource;
        Token = token;

        return token;
    }
}
