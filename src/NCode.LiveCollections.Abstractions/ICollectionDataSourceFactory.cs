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

using System.Collections.ObjectModel;
using JetBrains.Annotations;
using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections;

/// <summary>
/// Provides the ability to create instances of <see cref="ICollectionDataSource{T}"/>.
/// </summary>
/// <remarks>
/// <para>
/// This factory provides methods to create various types of data sources for different
/// scenarios, including static collections, observable collections, composite aggregations,
/// and periodic polling from remote sources.
/// </para>
/// <para>
/// The factory should be registered as a singleton in dependency injection and used
/// to create data sources on-demand based on application requirements.
/// </para>
/// </remarks>
/// <seealso cref="ICollectionDataSource{T}"/>
/// <seealso cref="ICollectionProviderFactory"/>
[PublicAPI]
public interface ICollectionDataSourceFactory
{
    /// <summary>
    /// Creates a single data source instance that combines multiple data sources into one, which owns them.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="dataSources">
    /// The collection of data source instances to combine. Items from all data sources
    /// are aggregated into a single collection in enumeration order.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{T}"/> that aggregates items
    /// from all provided data sources and consolidates their change notifications. Disposing it disposes each of the
    /// data sources.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The composite data source subscribes to change tokens from all underlying data sources
    /// and signals its own change token when any source changes. This is useful for combining
    /// multiple independent data sources into a single unified source.
    /// </para>
    /// <para>
    /// On each change, the composite copies the combined items into an immutable snapshot, which is what its
    /// collection returns, so readers on any thread enumerate items that never change under them.
    /// </para>
    /// <para>
    /// <c>CreateComposite</c> has three overloads, none with an optional parameter: this one, one that also takes
    /// <c>owns</c>, and one that also takes a <see cref="CompositeCollectionDataSourceOptions{T}"/>, which holds the
    /// composite's optional settings.
    /// </para>
    /// </remarks>
    IDisposableCollectionDataSource<T> CreateComposite<T>(
        IEnumerable<ICollectionDataSource<T>> dataSources
    );

    /// <summary>
    /// Creates a single data source instance that combines multiple data sources into one.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="dataSources">
    /// The collection of data source instances to combine. Items from all data sources
    /// are aggregated into a single collection in enumeration order.
    /// </param>
    /// <param name="owns">
    /// When <c>true</c>, the created data source disposes each data source it is given when it is disposed. When
    /// <c>false</c>, the caller keeps owning them, as for data sources the dependency injection container or the
    /// caller still uses. The overload without this parameter passes <c>true</c>, as every factory method does.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{T}"/> that aggregates items
    /// from all provided data sources and consolidates their change notifications.
    /// </returns>
    IDisposableCollectionDataSource<T> CreateComposite<T>(
        IEnumerable<ICollectionDataSource<T>> dataSources,
        bool owns
    );

    /// <summary>
    /// Creates a single data source instance that combines multiple data sources into one, with the composite's
    /// optional settings.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="dataSources">
    /// The collection of data source instances to combine.
    /// </param>
    /// <param name="owns">
    /// When <c>true</c>, the created data source disposes each data source it is given when it is disposed. When
    /// <c>false</c>, the caller keeps owning them, as for data sources the dependency injection container or the
    /// caller still uses. The overload without this parameter passes <c>true</c>, as every factory method does.
    /// </param>
    /// <param name="options">
    /// The composite's optional settings: how it combines its sources' items, which is concatenation in source order
    /// unless <see cref="CompositeCollectionDataSourceOptions{T}.CombineFunc"/> is set, and extra change token
    /// producers that make it rebuild.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{T}"/> that combines the items
    /// of all provided data sources and consolidates their change notifications.
    /// </returns>
    IDisposableCollectionDataSource<T> CreateComposite<T>(
        IEnumerable<ICollectionDataSource<T>> dataSources,
        bool owns,
        CompositeCollectionDataSourceOptions<T> options
    );

    /// <summary>
    /// Creates a data source instance that wraps a static collection without change notifications.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="collection">
    /// The collection of items to wrap. This collection should not be modified after
    /// being passed to this method.
    /// </param>
    /// <param name="disposeItems">
    /// When <c>true</c>, disposing the created data source disposes each item that implements
    /// <see cref="IDisposable"/> at run time, whatever <typeparamref name="T"/> is declared as; the collection itself
    /// is never disposed. When <c>false</c>, the default, the caller keeps owning the items.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{T}"/> that exposes the provided collection.
    /// The returned data source's change token will never signal changes. Dispose it: disposing it disposes the items
    /// only when <paramref name="disposeItems"/> is <c>true</c>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Use this method for collections that are known at startup and will not change
    /// during the application lifetime. The returned data source provides a change token
    /// that never signals.
    /// </para>
    /// </remarks>
    IDisposableCollectionDataSource<T> CreateStatic<T>(
        IEnumerable<T> collection,
        bool disposeItems = false
    );

    /// <summary>
    /// Creates a data source instance that wraps an observable collection with automatic change notifications.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="observableCollection">
    /// The observable collection to wrap. The data source will subscribe to
    /// <see cref="ObservableCollection{T}.CollectionChanged"/> events to detect changes.
    /// </param>
    /// <param name="disposeItems">
    /// When <c>true</c>, disposing the created data source disposes each item of the observable collection that
    /// implements <see cref="IDisposable"/> at run time, whatever <typeparamref name="T"/> is declared as; the
    /// collection itself is never disposed. When <c>false</c>, the default, the caller, which may still hold the
    /// observable collection, keeps owning the items.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{T}"/> whose collection is an immutable copy of the observable
    /// collection's items, taken on each change, and that signals changes when the collection is modified.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This is ideal for scenarios where the collection is modified through the
    /// <see cref="ObservableCollection{T}"/> API (Add, Remove, Clear, etc.) and consumers
    /// need to be notified of those changes automatically.
    /// </para>
    /// <para>
    /// The data source never hands out the <see cref="ObservableCollection{T}"/> itself: readers on any thread get a
    /// snapshot that an edit doesn't change. Keep your reference to the observable collection to edit it, or to read
    /// it live.
    /// </para>
    /// </remarks>
    IDisposableCollectionDataSource<T> CreateObservable<T>(
        ObservableCollection<T> observableCollection,
        bool disposeItems = false
    );

    /// <summary>
    /// Creates a data source instance that periodically polls for updates from a remote source.
    /// </summary>
    /// <typeparam name="TItem">The type of items in the collection.</typeparam>
    /// <typeparam name="TState">
    /// The type of the state parameter passed to the refresh delegate. This can be used
    /// to provide context such as API clients, connection strings, or configuration.
    /// </typeparam>
    /// <param name="state">
    /// The state instance passed to the <paramref name="refreshCollectionAsync"/> delegate
    /// on each polling interval. This enables stateful refresh operations without closures.
    /// </param>
    /// <param name="initialCollection">
    /// The initial collection of items to use before the first refresh completes.
    /// This allows the data source to provide data immediately upon creation. The data source hands it out as it is
    /// and never modifies it, so don't modify it after passing it here.
    /// </param>
    /// <param name="refreshInterval">
    /// The fixed period of the timer. A refresh that takes longer than the period is followed
    /// at once by the next one; the period is not measured from the end of each refresh.
    /// </param>
    /// <param name="refreshCollectionAsync">
    /// The delegate invoked periodically to fetch updated data from the remote source.
    /// The delegate receives the current collection and state, and returns the new collection
    /// or indicates no changes occurred. The data source hands out a new collection as it is, so the delegate
    /// returns one that it doesn't modify afterwards.
    /// </param>
    /// <param name="handleExceptionAsync">
    /// An optional delegate invoked when <paramref name="refreshCollectionAsync"/> throws
    /// an exception. If not provided, the exception is re-thrown and the first
    /// refresh failure ends polling. A handler that throws also ends polling. Use a handler that
    /// returns to implement logging, alerting, or retry logic.
    /// </param>
    /// <returns>
    /// A new <see cref="IDisposableCollectionDataSource{TItem}"/> that periodically
    /// refreshes its collection and signals changes when updates are detected. Disposing it synchronously
    /// cancels the polling loop without waiting for it; disposing it asynchronously waits for the loop to end.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This data source is ideal for scenarios where data is fetched from external sources
    /// such as databases, APIs, or configuration services that don't provide push notifications.
    /// </para>
    /// <para>
    /// The polling mechanism uses a timer that ticks on a fixed period. Refreshes never overlap,
    /// and a refresh that takes longer than the period is followed at once by the next one.
    /// </para>
    /// </remarks>
    /// <seealso cref="RefreshCollectionCallback{TItem,TState}"/>
    /// <seealso cref="HandleExceptionCallback"/>
    /// <seealso cref="RefreshCollectionResult{TItem}"/>
    IDisposableCollectionDataSource<TItem> CreatePeriodicPolling<TItem, TState>(
        TState state,
        IReadOnlyCollection<TItem> initialCollection,
        TimeSpan refreshInterval,
        RefreshCollectionCallback<TItem, TState> refreshCollectionAsync,
        HandleExceptionCallback? handleExceptionAsync = default
    );
}
