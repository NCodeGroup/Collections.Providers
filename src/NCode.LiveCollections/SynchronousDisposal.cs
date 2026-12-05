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

namespace NCode.LiveCollections;

/// <summary>
/// Adapts a source's synchronous disposal to its <see cref="IAsyncDisposable.DisposeAsync"/>.
/// </summary>
internal static class SynchronousDisposal
{
    /// <summary>
    /// Runs <paramref name="dispose"/> and returns a completed task, or a faulted one when it throws, so that
    /// <see cref="IAsyncDisposable.DisposeAsync"/> never throws synchronously.
    /// </summary>
    /// <param name="dispose">The source's synchronous disposal.</param>
    public static ValueTask Run(Action dispose)
    {
        try
        {
            dispose();
            return ValueTask.CompletedTask;
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }
    }
}
