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

using FsCheck;
using FsCheck.Xunit;
using NCode.LiveCollections.DataSources;

namespace NCode.LiveCollections.Tests.DataSources;

public class CompositeCollectionDataSourcePropertyTests
{
    #region Collection Property Tests

    [Property(Replay = "1234567,7654321")]
    public async Task<bool> Collection_WhenSourcesAreCombinedByDefault_ConcatenatesInSourceOrder(int[][] sources)
    {
        var dataSources = sources.Select(items => new StaticCollectionDataSource<int>(items));
        await using var composite = new CompositeCollectionDataSource<int>(dataSources);

        var expected = sources.SelectMany(items => items);

        return composite.Collection.SequenceEqual(expected);
    }

    [Property(Replay = "2345678,8765433")]
    public async Task<bool> Collection_WhenCombineFuncDeduplicates_ContainsEachSourceValueOnce(int[][] sources)
    {
        var dataSources = sources.Select(items => new StaticCollectionDataSource<int>(items));
        await using var composite = new CompositeCollectionDataSource<int>(dataSources)
        {
            CombineFunc = collections => collections.SelectMany(items => items).Distinct(),
        };

        var result = composite.Collection.ToList();
        var sourceValues = sources.SelectMany(items => items).ToHashSet();

        return result.Count == result.Distinct().Count() && sourceValues.SetEquals(result);
    }

    #endregion
}
