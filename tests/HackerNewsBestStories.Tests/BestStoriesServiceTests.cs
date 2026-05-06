using HackerNewsBestStories.Application;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace HackerNewsBestStories.Tests;

public sealed class BestStoriesServiceTests
{
    private static BestStoriesService CreateSut(
        IHackerNewsGateway gateway,
        IMemoryCache? cache = null) =>
        new(gateway, cache ?? new MemoryCache(new MemoryCacheOptions()));

    private static Story MakeStory(int id, int score, string? title = null) =>
        new(
            Id: id,
            Title: title ?? $"Story {id}",
            Url: $"https://example.com/{id}",
            PostedBy: $"author{id}",
            Time: DateTimeOffset.FromUnixTimeSeconds(1_700_000_000),
            Score: score,
            CommentCount: 0);

    [Fact]
    public async Task GetBestStoriesAsync_OrdersResultsByScoreDescending()
    {
        var gateway = new Mock<IHackerNewsGateway>(MockBehavior.Strict);
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { 1, 2, 3 });
        gateway.Setup(g => g.GetItemAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeStory(1, score: 50));
        gateway.Setup(g => g.GetItemAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(MakeStory(2, score: 200));
        gateway.Setup(g => g.GetItemAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(MakeStory(3, score: 100));

        var sut = CreateSut(gateway.Object);

        var stories = await sut.GetBestStoriesAsync(3, CancellationToken.None);

        Assert.Equal(new[] { 200, 100, 50 }, stories.Select(s => s.Score).ToArray());
    }

    [Fact]
    public async Task GetBestStoriesAsync_FiltersOutNullItems()
    {
        var gateway = new Mock<IHackerNewsGateway>(MockBehavior.Strict);
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { 1, 2, 3, 4 });
        gateway.Setup(g => g.GetItemAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(MakeStory(1, score: 10));
        gateway.Setup(g => g.GetItemAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((Story?)null);
        gateway.Setup(g => g.GetItemAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((Story?)null);
        gateway.Setup(g => g.GetItemAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(MakeStory(4, score: 5));

        var sut = CreateSut(gateway.Object);

        var stories = await sut.GetBestStoriesAsync(4, CancellationToken.None);

        Assert.Equal(new[] { "Story 1", "Story 4" }, stories.Select(s => s.Title).ToArray());
    }

    [Fact]
    public async Task GetBestStoriesAsync_NonPositiveCount_ReturnsEmptyAndDoesNotCallGateway()
    {
        // Defensive guard — the endpoint validates first, but the service must not
        // hammer HN if a future caller passes 0/-1.
        var gateway = new Mock<IHackerNewsGateway>(MockBehavior.Strict);
        var sut = CreateSut(gateway.Object);

        var zero = await sut.GetBestStoriesAsync(0, CancellationToken.None);
        var negative = await sut.GetBestStoriesAsync(-5, CancellationToken.None);

        Assert.Empty(zero);
        Assert.Empty(negative);
        gateway.Verify(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()), Times.Never);
        gateway.Verify(g => g.GetItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetBestStoriesAsync_OnlyFetchesUpToCountItems()
    {
        var gateway = new Mock<IHackerNewsGateway>(MockBehavior.Strict);
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(1, 100).ToArray());
        gateway.Setup(g => g.GetItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => MakeStory(id, score: 1000 - id));

        var sut = CreateSut(gateway.Object);

        var stories = await sut.GetBestStoriesAsync(2, CancellationToken.None);

        Assert.Equal(2, stories.Count);
        gateway.Verify(g => g.GetItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetBestStoriesAsync_CachesIdsAndItems_SecondCallMakesNoExtraGatewayCalls()
    {
        var gateway = new Mock<IHackerNewsGateway>(MockBehavior.Strict);
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { 1, 2, 3 });
        gateway.Setup(g => g.GetItemAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => MakeStory(id, score: id * 10));

        var sut = CreateSut(gateway.Object);

        await sut.GetBestStoriesAsync(3, CancellationToken.None);
        await sut.GetBestStoriesAsync(3, CancellationToken.None);

        gateway.Verify(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetItemAsync(1, It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetItemAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetItemAsync(3, It.IsAny<CancellationToken>()), Times.Once);
    }
}
