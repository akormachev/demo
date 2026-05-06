using System.Net;
using System.Text;
using HackerNewsBestStories.Infrastructure.HackerNews;
using Microsoft.Extensions.Logging.Abstractions;

namespace HackerNewsBestStories.Tests;

public sealed class HackerNewsClientTests
{
    private static readonly Uri BaseAddress = new("https://hacker-news.firebaseio.com/v0/");

    private static HackerNewsClient CreateSut(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler) { BaseAddress = BaseAddress };
        return new HackerNewsClient(http, NullLogger<HackerNewsClient>.Instance);
    }

    [Fact]
    public async Task GetBestStoryIdsAsync_DeserializesIdArray()
    {
        var handler = new StubHttpMessageHandler((req, _) =>
        {
            Assert.Equal(new Uri(BaseAddress, "beststories.json"), req.RequestUri);
            return Json("[101, 202, 303]");
        });
        var sut = CreateSut(handler);

        var ids = await sut.GetBestStoryIdsAsync(CancellationToken.None);

        Assert.Equal(new[] { 101, 202, 303 }, ids);
    }

    [Fact]
    public async Task GetItemAsync_MapsHackerNewsFieldRenamesOntoDomainStory()
    {
        var handler = new StubHttpMessageHandler((req, _) =>
        {
            Assert.Equal(new Uri(BaseAddress, "item/42.json"), req.RequestUri);
            return Json("""
                {
                  "id": 42,
                  "type": "story",
                  "by": "alice",
                  "title": "Hello, World",
                  "url": "https://example.com/article",
                  "time": 1704166245,
                  "score": 1729,
                  "descendants": 7
                }
                """);
        });
        var sut = CreateSut(handler);

        var story = await sut.GetItemAsync(42, CancellationToken.None);

        Assert.NotNull(story);
        Assert.Equal(42, story!.Id);
        Assert.Equal("Hello, World", story.Title);
        Assert.Equal("https://example.com/article", story.Url);
        Assert.Equal("alice", story.PostedBy);
        Assert.Equal(1729, story.Score);
        Assert.Equal(7, story.CommentCount);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1704166245), story.Time);
    }

    [Fact]
    public async Task GetItemAsync_DefaultsCommentCountToZero_WhenDescendantsMissing()
    {
        var handler = new StubHttpMessageHandler(_ => Json("""
            {
              "id": 1,
              "type": "story",
              "by": "bob",
              "title": "No comments yet",
              "time": 1704166245,
              "score": 3
            }
            """));
        var sut = CreateSut(handler);

        var story = await sut.GetItemAsync(1, CancellationToken.None);

        Assert.NotNull(story);
        Assert.Equal(0, story!.CommentCount);
    }

    [Fact]
    public async Task GetItemAsync_ReturnsNullForNonStoryType()
    {
        var handler = new StubHttpMessageHandler(_ => Json("""
            {
              "id": 1,
              "type": "comment",
              "by": "bob",
              "time": 1704166245,
              "score": 0
            }
            """));
        var sut = CreateSut(handler);

        var story = await sut.GetItemAsync(1, CancellationToken.None);

        Assert.Null(story);
    }

    [Fact]
    public async Task GetItemAsync_ReturnsNullWhenHackerNewsReturnsNullPayload()
    {
        var handler = new StubHttpMessageHandler(_ => Json("null"));
        var sut = CreateSut(handler);

        var story = await sut.GetItemAsync(1, CancellationToken.None);

        Assert.Null(story);
    }

    [Fact]
    public async Task GetItemAsync_ReturnsNullWhenTitleMissing()
    {
        var handler = new StubHttpMessageHandler(_ => Json("""
            {
              "id": 1,
              "type": "story",
              "by": "bob",
              "time": 1704166245,
              "score": 0
            }
            """));
        var sut = CreateSut(handler);

        var story = await sut.GetItemAsync(1, CancellationToken.None);

        Assert.Null(story);
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            : this((req, _) => responder(req))
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_responder(request, cancellationToken));
        }
    }
}
