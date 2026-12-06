// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using Microsoft.Extensions.Primitives;
using NCode.Disposables;

namespace NCode.LiveCollections.DataSources;

/// <summary>
/// Provides a data source whose collection is derived from the collection of another data source by a function.
/// </summary>
/// <typeparam name="TSource">The type of items in the source data source.</typeparam>
/// <typeparam name="TResult">The type of items in the derived collection.</typeparam>
/// <remarks>
/// <para>
/// The first read of <see cref="Collection"/> builds the collection. Each signal of the source rebuilds it once, under
/// the lock of this data source and on the thread that signalled, and then the change token signals.
/// </para>
/// <para>
/// The function's result is enumerated once, into an immutable snapshot that is safe to read from any thread and never
/// changes after it is returned, so a deferred query is fine: it never runs again when a reader enumerates the
/// collection.
/// </para>
/// <para>
/// A function that throws on the first read throws to the reader and caches nothing. A function that throws on a
/// rebuild keeps the last snapshot and the last change token, and the exception is dropped.
/// </para>
/// <para>
/// When <see cref="Owns"/> is <c>true</c>, this data source disposes its source when it is disposed. Disposal signals
/// the change token once, last, after the subscription has ended and the source is disposed, so a consumer waiting on
/// the token learns that this data source is gone; reads that follow throw <see cref="ObjectDisposedException"/>, in a
/// callback that runs on that signal too, where the exception is dropped.
/// </para>
/// </remarks>
// ADR-1030, ADR-1021
internal class TransformCollectionDataSource<TSource, TResult> : IDisposableCollectionDataSource<TResult>
{
    /// <summary>
    /// Gets the data source whose collection the function derives from.
    /// </summary>
    private ICollectionDataSource<TSource> Source { get; }

    /// <summary>
    /// Gets the function that derives the collection from the source's collection. It runs on each build, under the
    /// lock of the cache.
    /// </summary>
    private Func<IEnumerable<TSource>, IEnumerable<TResult>> TransformFunc { get; }

    /// <summary>
    /// Gets a value indicating whether this data source disposes its source when it is disposed.
    /// </summary>
    private bool Owns { get; }

    /// <summary>
    /// Gets the cache that holds the derived snapshot and its change token, and rebuilds the snapshot under its lock
    /// when the source signals.
    /// </summary>
    private ChangeSignalingCache<IEnumerable<TResult>> Cache { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TransformCollectionDataSource{TSource,TResult}"/> class.
    /// </summary>
    /// <param name="source">The data source whose collection the function derives from.</param>
    /// <param name="transform">The function that derives the collection from the source's collection.</param>
    /// <param name="owns">
    /// <c>true</c> to dispose <paramref name="source"/> when this data source is disposed; otherwise, <c>false</c>.
    /// </param>
    public TransformCollectionDataSource(
        ICollectionDataSource<TSource> source,
        Func<IEnumerable<TSource>, IEnumerable<TResult>> transform,
        bool owns
    )
    {
        Source = source;
        TransformFunc = transform;
        Owns = owns;
        Cache = new ChangeSignalingCache<IEnumerable<TResult>>(this, [source], () => Build());
    }

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">Thrown if this data source has been disposed.</exception>
    public IEnumerable<TResult> Collection
    {
        get => Cache.Value;
    }

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">Thrown if this data source has been disposed.</exception>
    public IChangeToken GetChangeToken() => Cache.GetChangeToken();

    /// <inheritdoc />
    /// <remarks>
    /// Disposes the source through <see cref="IDisposable"/> when this data source owns it. A source that implements
    /// only <see cref="IAsyncDisposable"/> is not disposed: this method throws an
    /// <see cref="InvalidOperationException"/> for it. Use <see cref="DisposeAsync"/> for such a source.
    /// </remarks>
    public void Dispose()
    {
        var disposables = Cache.Close(Owns ? [Source] : []);
        disposables?.DisposeAll();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        var disposables = Cache.Close(Owns ? [Source] : []);
        if (disposables is null) return;

        await disposables.DisposeAllAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Derives an immutable snapshot from the source's collection without caching it, so an exception from the
    /// function, or from enumerating its result, leaves the cached collection and change token unchanged.
    /// </summary>
    /// <returns>An immutable snapshot of what the function returned.</returns>
    private ImmutableArray<TResult> Build()
    {
        var items = Source.Collection;
        var result = TransformFunc(items);
        return ImmutableArray.CreateRange(result);
    }
}
