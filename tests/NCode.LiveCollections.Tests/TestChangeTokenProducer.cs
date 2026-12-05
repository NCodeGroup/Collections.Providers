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

namespace NCode.LiveCollections.Tests;

/// <summary>
/// A change token producer that signals when a test calls <see cref="TriggerChange"/>, for tests of the code that
/// subscribes to extra change token producers.
/// </summary>
internal sealed class TestChangeTokenProducer : ISupportChangeToken, IDisposable
{
    private CancellationTokenSource? _cancellationTokenSource;

    public IChangeToken GetChangeToken()
    {
        _cancellationTokenSource = new CancellationTokenSource();
        return new CancellationChangeToken(_cancellationTokenSource.Token);
    }

    public void TriggerChange()
    {
        _cancellationTokenSource?.Cancel();
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Dispose();
    }
}
