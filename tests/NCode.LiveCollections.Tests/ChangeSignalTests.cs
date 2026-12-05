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
    #region Token Property Tests

    [Fact]
    public void Token_BeforeFirstUse_IsNull()
    {
        var signal = new ChangeSignal();

        Assert.Null(signal.Token);
    }

    #endregion

    #region GetOrCreate Tests

    [Fact]
    public void GetOrCreate_CalledTwice_ReturnsTheSameToken()
    {
        var signal = new ChangeSignal();

        var first = signal.GetOrCreate();
        var second = signal.GetOrCreate();

        Assert.Same(first, second);
        Assert.Same(first, signal.Token);
    }

    #endregion

    #region Swap Tests

    [Fact]
    public void Swap_WhenNoConsumerHoldsAToken_ReturnsNullAndCreatesNoToken()
    {
        var signal = new ChangeSignal();

        var oldTokenSource = signal.Swap();

        Assert.Null(oldTokenSource);
        Assert.Null(signal.Token);
    }

    [Fact]
    public void Swap_WhenAConsumerHoldsAToken_ReturnsItsSourceUncancelledAndCreatesANewToken()
    {
        var signal = new ChangeSignal();
        var oldToken = signal.GetOrCreate();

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
    public void Close_WhenAConsumerHoldsAToken_ReturnsItsSourceAndClearsTheToken()
    {
        var signal = new ChangeSignal();
        signal.GetOrCreate();

        var tokenSource = signal.Close();

        Assert.NotNull(tokenSource);
        Assert.Null(signal.Token);
        Assert.Null(signal.Swap());
        tokenSource.Dispose();
    }

    [Fact]
    public void Close_WhenNoTokenWasCreated_ReturnsNull()
    {
        var signal = new ChangeSignal();

        Assert.Null(signal.Close());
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
        var signal = new ChangeSignal();
        var oldToken = signal.GetOrCreate();
        var changed = 0;
        using var registration = oldToken.RegisterChangeCallback(_ => changed++, null);

        ChangeSignal.CancelAndDispose(signal.Swap());

        Assert.True(oldToken.HasChanged);
        Assert.Equal(1, changed);
        Assert.False(signal.Token?.HasChanged);
    }

    [Fact]
    public void CancelAndDispose_WhenAConsumerCallbackThrows_DropsTheExceptionAndStillNotifiesTheOthers()
    {
        var signal = new ChangeSignal();
        var token = signal.GetOrCreate();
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
        var signal = new ChangeSignal();
        signal.GetOrCreate();
        var tokenSource = signal.Swap();
        Assert.NotNull(tokenSource);

        ChangeSignal.CancelAndDispose(tokenSource);

        Assert.Throws<ObjectDisposedException>(() => tokenSource.Token.WaitHandle);
    }

    #endregion
}
