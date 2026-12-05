// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using NCode.LiveCollections.PeriodicPolling;

namespace NCode.LiveCollections.Tests.PeriodicPolling;

public class RefreshCollectionResultsTests
{
    #region ChangedIfDifferent Tests

    [Fact]
    public void ChangedIfDifferent_WhenTheItemsAreEqual_ReturnsUnchanged()
    {
        int[] current = [1, 2, 3];
        int[] next = [1, 2, 3];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsUnchanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenBothAreEmpty_ReturnsUnchanged()
    {
        int[] current = [];
        int[] next = [];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsUnchanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenAnItemDiffers_ReturnsChangedWithTheNextCollection()
    {
        int[] current = [1, 2, 3];
        int[] next = [1, 2, 4];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsChanged);
        Assert.Same(next, result.NewCollection);
    }

    [Fact]
    public void ChangedIfDifferent_WhenTheOrderDiffers_ReturnsChanged()
    {
        int[] current = [1, 2];
        int[] next = [2, 1];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsChanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenNextHasMoreItems_ReturnsChanged()
    {
        int[] current = [1, 2];
        int[] next = [1, 2, 3];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsChanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenTheComparerFindsTheItemsEqual_ReturnsUnchanged()
    {
        string[] current = ["A"];
        string[] next = ["a"];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next, StringComparer.OrdinalIgnoreCase);

        Assert.True(result.IsUnchanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenTheDefaultComparerFindsTheItemsDifferent_ReturnsChanged()
    {
        string[] current = ["A"];
        string[] next = ["a"];

        var result = RefreshCollectionResults.ChangedIfDifferent(current, next);

        Assert.True(result.IsChanged);
    }

    [Fact]
    public void ChangedIfDifferent_WhenCurrentIsNull_ThrowsArgumentNullException()
    {
        int[] next = [1];

        var exception = Assert.Throws<ArgumentNullException>(
            () => RefreshCollectionResults.ChangedIfDifferent(null!, next));

        Assert.Equal("current", exception.ParamName);
    }

    [Fact]
    public void ChangedIfDifferent_WhenNextIsNull_ThrowsArgumentNullException()
    {
        int[] current = [1];

        var exception = Assert.Throws<ArgumentNullException>(
            () => RefreshCollectionResults.ChangedIfDifferent(current, null!));

        Assert.Equal("next", exception.ParamName);
    }

    [Fact]
    public void ChangedIfDifferent_WithAComparerWhenCurrentIsNull_ThrowsArgumentNullException()
    {
        int[] next = [1];

        var exception = Assert.Throws<ArgumentNullException>(
            () => RefreshCollectionResults.ChangedIfDifferent(null!, next, EqualityComparer<int>.Default));

        Assert.Equal("current", exception.ParamName);
    }

    [Fact]
    public void ChangedIfDifferent_WithAComparerWhenNextIsNull_ThrowsArgumentNullException()
    {
        int[] current = [1];

        var exception = Assert.Throws<ArgumentNullException>(
            () => RefreshCollectionResults.ChangedIfDifferent(current, null!, EqualityComparer<int>.Default));

        Assert.Equal("next", exception.ParamName);
    }

    [Fact]
    public void ChangedIfDifferent_WhenComparerIsNull_ThrowsArgumentNullException()
    {
        int[] current = [1];
        int[] next = [1];

        var exception = Assert.Throws<ArgumentNullException>(
            () => RefreshCollectionResults.ChangedIfDifferent(current, next, null!));

        Assert.Equal("comparer", exception.ParamName);
    }

    #endregion
}
