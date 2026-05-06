using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HackerNewsBestStories.Api;
using HackerNewsBestStories.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace HackerNewsBestStories.Tests;

public sealed class BestStoriesEndpointTests : IClassFixture<BestStoriesEndpointTests.TestApp>
{
    private readonly TestApp _app;

    public BestStoriesEndpointTests(TestApp app)
    {
        _app = app;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(501)]
    public async Task GetBestStories_OutOfRange_Returns400(int n)
    {
        using var client = _app.CreateClient();

        var response = await client.GetAsync($"/best-stories/{n}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetBestStories_OutOfRange_DoesNotInvokeService()
    {
        _app.ServiceMock.Invocations.Clear();
        using var client = _app.CreateClient();

        await client.GetAsync("/best-stories/0");

        _app.ServiceMock.Verify(
            s => s.GetBestStoriesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetBestStories_InRange_Returns200WithStoriesInWireFormat()
    {
        using var client = _app.CreateClient();

        var stories = await client.GetFromJsonAsync<StoryResponse[]>("/best-stories/2");

        Assert.NotNull(stories);
        Assert.Equal(2, stories!.Length);
        Assert.Equal("Story 1", stories[0].Title);
    }

    [Fact]
    public async Task GetBestStories_InRange_ReturnsExactSpecWireFieldNamesAndIso8601Time()
    {
        using var client = _app.CreateClient();

        var json = await client.GetStringAsync("/best-stories/1");

        using var doc = JsonDocument.Parse(json);
        var first = doc.RootElement[0];
        Assert.Equal("Story 1", first.GetProperty("title").GetString());
        Assert.Equal("https://example.com/1", first.GetProperty("uri").GetString());
        Assert.Equal("tester", first.GetProperty("postedBy").GetString());
        Assert.Equal(9, first.GetProperty("score").GetInt32());
        Assert.Equal(1, first.GetProperty("commentCount").GetInt32());
        
        var time = first.GetProperty("time").GetString();
        Assert.NotNull(time);
        var parsed = DateTimeOffset.ParseExact(
            time!,
            "yyyy-MM-ddTHH:mm:sszzz",
            System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1704166245), parsed);
    }
    
    public sealed class TestApp : WebApplicationFactory<Program>
    {
        public Mock<IBestStoriesService> ServiceMock { get; } = new();

        public TestApp()
        {
            ServiceMock
                .Setup(s => s.GetBestStoriesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new Story(
                        Id: 1,
                        Title: "Story 1",
                        Url: "https://example.com/1",
                        PostedBy: "tester",
                        Time: DateTimeOffset.FromUnixTimeSeconds(1704166245),
                        Score: 9,
                        CommentCount: 1),
                    new Story(
                        Id: 2,
                        Title: "Story 2",
                        Url: "https://example.com/2",
                        PostedBy: "tester",
                        Time: DateTimeOffset.FromUnixTimeSeconds(1704166245),
                        Score: 8,
                        CommentCount: 2),
                });
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");

            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(ServiceMock.Object);
            });
        }
    }
}
