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
/// A data source that records how it is disposed, for tests of the code that owns it.
/// </summary>
internal sealed class RecordingDataSource : IDisposableCollectionDataSource<int>
{
    public int DisposeCount { get; private set; }

    public int DisposeAsyncCount { get; private set; }

    public IEnumerable<int> Collection => [1, 2, 3];

    public IChangeToken GetChangeToken() => NullChangeToken.Singleton;

    public void Dispose() => DisposeCount++;

    public ValueTask DisposeAsync()
    {
        DisposeAsyncCount++;
        return ValueTask.CompletedTask;
    }
}
