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

using System.Collections.Immutable;
using JetBrains.Annotations;

namespace NCode.LiveCollections;

/// <summary>
/// Holds the optional settings of a collection provider that an <see cref="ICollectionProviderFactory"/> creates.
/// </summary>
/// <remarks>
/// <para>
/// Each setting is optional and has a default, so an instance created with no setting gives the provider the
/// behavior of the factory method that takes no options. A later setting is a new property.
/// </para>
/// </remarks>
/// <seealso cref="ICollectionProviderFactory"/>
[PublicAPI]
public sealed class CollectionProviderOptions
{
    /// <summary>
    /// Gets the change token producers that make the provider rebuild its collection when they signal, besides its
    /// data sources.
    /// </summary>
    /// <value>
    /// The extra producers. Defaults to empty. A default <see cref="ImmutableArray{T}"/> counts as empty.
    /// </value>
    /// <remarks>
    /// <para>
    /// Use an extra producer when the collection depends on something other than the items of its data sources, such
    /// as a setting the collection factory reads, or a configuration reload token.
    /// </para>
    /// <para>
    /// The provider never owns an extra producer: disposing the provider never disposes one, whatever <c>owns</c> says.
    /// </para>
    /// </remarks>
    public ImmutableArray<ISupportChangeToken> AdditionalChangeTokenProducers { get; init; } = [];
}
