using System.Collections.Generic;
using Jellyfin.Plugin.Mcp.Configuration;
using Jellyfin.Plugin.Mcp.Mcp.Tools;
using Xunit;

namespace Jellyfin.Plugin.Mcp.Tests;

public class ToolPagingTests
{
    private static PluginConfiguration Config(int defaultSize = 50, int maxSize = 200)
        => new() { DefaultPageSize = defaultSize, MaxPageSize = maxSize };

    [Fact]
    public void Normalize_UsesDefaultWhenLimitMissing()
    {
        var (start, limit) = ToolPaging.Normalize(null, null, Config());
        Assert.Equal(0, start);
        Assert.Equal(50, limit);
    }

    [Fact]
    public void Normalize_ClampsLimitToMax()
    {
        var (_, limit) = ToolPaging.Normalize(0, 5000, Config(maxSize: 200));
        Assert.Equal(200, limit);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(75, 75)]
    public void Normalize_FloorsNegativeOffsetToZero(int requested, int expected)
    {
        var (start, _) = ToolPaging.Normalize(requested, 10, Config());
        Assert.Equal(expected, start);
    }

    [Fact]
    public void Normalize_RaisesZeroOrNegativeLimitToOne()
    {
        var (_, limit) = ToolPaging.Normalize(0, 0, Config());
        Assert.Equal(1, limit);
    }

    [Fact]
    public void From_ComputesHasMore()
    {
        var page = ToolPaging.From(new List<int> { 1, 2, 3 }, startIndex: 0, limit: 3, totalRecordCount: 10);
        Assert.Equal(3, page.Returned);
        Assert.True(page.HasMore);

        var last = ToolPaging.From(new List<int> { 9, 10 }, startIndex: 8, limit: 3, totalRecordCount: 10);
        Assert.False(last.HasMore);
    }

    [Fact]
    public void Slice_PagesInMemoryAndReportsTotal()
    {
        var source = new List<int> { 0, 1, 2, 3, 4, 5 };
        var page = ToolPaging.Slice(source, startIndex: 2, limit: 2, x => x * 10);

        Assert.Equal(new[] { 20, 30 }, page.Items);
        Assert.Equal(6, page.TotalRecordCount);
        Assert.Equal(2, page.StartIndex);
        Assert.True(page.HasMore);
    }

    [Fact]
    public void Slice_PastEndReturnsEmptyNoMore()
    {
        var source = new List<int> { 0, 1, 2 };
        var page = ToolPaging.Slice(source, startIndex: 10, limit: 5, x => x);

        Assert.Empty(page.Items);
        Assert.Equal(3, page.TotalRecordCount);
        Assert.False(page.HasMore);
    }
}
