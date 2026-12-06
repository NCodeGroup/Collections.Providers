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

namespace NCode.LiveCollections.Tests;

public class ChangeSignalTests
{
    #region Test Helpers

    private static ChangeSignal CreateSignal() => new(new object());

    #endregion

    #region Token Property Tests

    [Fact]
    public void Token_BeforeFirstUse_IsNull()
    {
        var signal = CreateSignal();

        Assert.Null(signal.Token);
    }

    #endregion

    #region GetOrCreate Tests

    [Fact]
    public void GetOrCreate_CalledTwice_ReturnsTheSameToken()
    {
        var signal = CreateSignal();
        var syncObj = new Lock();

        var first = signal.GetOrCreate(syncObj);
        var second = signal.GetOrCreate(syncObj);

        Assert.Same(first, second);
        Assert.Same(first, signal.Token);
    }

    [Fact]
    public void GetOrCreate_AfterClose_ThrowsObjectDisposedExceptionNamingTheOwner()
    {
        var owner = new List<int>();
        var signal = new ChangeSignal(owner);
        var syncObj = new Lock();
        signal.Close();

        var exception = Assert.Throws<ObjectDisposedException>(() => signal.GetOrCreate(syncObj));

        Assert.Equal(typeof(List<int>).FullName, exception.ObjectName);
    }

    #endregion

    #region Swap Tests

    [Fact]
    public void Swap_WhenNoConsumerHoldsAToken_ReturnsNullAndCreatesNoToken()
    {
        var signal = CreateSignal();

        var oldTokenSource = signal.Swap();

        Assert.Null(oldTokenSource);
        Assert.Null(signal.Token);
    }

    [Fact]
    public void Swap_WhenAConsumerHoldsAToken_ReturnsItsSourceUncancelledAndCreatesANewToken()
    {
        var signal = CreateSignal();
        var oldToken = signal.GetOrCreate(new Lock());

        var oldTokenSource = signal.Swap();

        Assert.NotNull(oldTokenSource);
        Assert.False(oldToken.HasChanged);
        Assert.NotNull(signal.Token);
        Assert.NotSame(oldToken, signal.Token);
        Assert.False(signal.Token.HasChanged);
        oldTokenSource.Dispose();
    }

    #endregion

    #region Close Tests

    [Fact]
    public void Close_WhenAConsumerHoldsAToken_ClearsTheToken()
    {
        var signal = CreateSignal();
        signal.GetOrCreate(new Lock());

        var closed = signal.Close();
        var swapped = signal.Swap();

        Assert.NotNull(closed);
        Assert.Null(signal.Token);
        Assert.Null(swapped);
        closed.Dispose();
    }

    [Fact]
    public void Close_WhenNoTokenWasCreated_ReturnsNull()
    {
        var signal = CreateSignal();

        var closed = signal.Close();

        Assert.Null(closed);
    }

    [Fact]
    public void Close_WhenAConsumerHoldsAToken_DoesNotSignalBeforeTheResultIsDisposed()
    {
        var signal = CreateSignal();
        var token = signal.GetOrCreate(new Lock());

        var closed = signal.Close();

        Assert.False(token.HasChanged);
        closed?.Dispose();
    }

    [Fact]
    public void Close_WhenTheResultIsDisposed_SignalsTheConsumersTokenOnce()
    {
        var signal = CreateSignal();
        var token = signal.GetOrCreate(new Lock());
        var signals = 0;
        using var registration = token.RegisterChangeCallback(_ => signals++, null);
        var closed = signal.Close();
        Assert.NotNull(closed);

        closed.Dispose();

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Close_WhenTheResultIsDisposedTwice_SignalsTheTokenOnce()
    {
        var signal = CreateSignal();
        var token = signal.GetOrCreate(new Lock());
        var signals = 0;
        using var registration = token.RegisterChangeCallback(_ => signals++, null);
        var closed = signal.Close();
        Assert.NotNull(closed);

        closed.Dispose();
        closed.Dispose();

        Assert.Equal(1, signals);
    }

    [Fact]
    public void Close_WhenAConsumerCallbackThrows_DisposingTheResultDropsTheExceptionAndSignalsTheOthers()
    {
        var signal = CreateSignal();
        var token = signal.GetOrCreate(new Lock());
        var notified = 0;
        using var throwing = token.RegisterChangeCallback(_ => throw new InvalidOperationException("consumer"), null);
        using var counting = token.RegisterChangeCallback(_ => notified++, null);
        var closed = signal.Close();
        Assert.NotNull(closed);

        var exception = Record.Exception(closed.Dispose);

        Assert.Null(exception);
        Assert.Equal(1, notified);
    }

    #endregion

    #region CancelAndDispose Tests

    [Fact]
    public void CancelAndDispose_WithNull_DoesNothing()
    {
        var exception = Record.Exception(() => ChangeSignal.CancelAndDispose(null));

        Assert.Null(exception);
    }

    [Fact]
    public void CancelAndDispose_SignalsTheOldTokenOnly()
    {
        var signal = CreateSignal();
        var oldToken = signal.GetOrCreate(new Lock());
        var changed = 0;
        using var registration = oldToken.RegisterChangeCallback(_ => changed++, null);
        var oldTokenSource = signal.Swap();

        ChangeSignal.CancelAndDispose(oldTokenSource);

        Assert.True(oldToken.HasChanged);
        Assert.Equal(1, changed);
        Assert.NotNull(signal.Token);
        Assert.False(signal.Token.HasChanged);
    }

    [Fact]
    public void CancelAndDispose_WhenAConsumerCallbackThrows_DropsTheExceptionAndStillNotifiesTheOthers()
    {
        var signal = CreateSignal();
        var token = signal.GetOrCreate(new Lock());
        var notified = 0;
        using var throwing = token.RegisterChangeCallback(_ => throw new InvalidOperationException("consumer"), null);
        using var counting = token.RegisterChangeCallback(_ => notified++, null);
        var tokenSource = signal.Swap();

        var exception = Record.Exception(() => ChangeSignal.CancelAndDispose(tokenSource));

        Assert.Null(exception);
        Assert.Equal(1, notified);
    }

    [Fact]
    public void CancelAndDispose_DisposesTheTokenSource()
    {
        var signal = CreateSignal();
        signal.GetOrCreate(new Lock());
        var tokenSource = signal.Swap();
        Assert.NotNull(tokenSource);

        ChangeSignal.CancelAndDispose(tokenSource);

        Assert.Throws<ObjectDisposedException>(() => tokenSource.Token.WaitHandle);
    }

    #endregion
}
