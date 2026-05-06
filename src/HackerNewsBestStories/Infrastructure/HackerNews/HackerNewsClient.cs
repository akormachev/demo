using HackerNewsBestStories.Application;

namespace HackerNewsBestStories.Infrastructure.HackerNews;

internal sealed class HackerNewsClient : IHackerNewsGateway
{
    private const string BestStoriesPath = "beststories.json";
    private const string ItemPathFormat = "item/{0}.json";
    private const string StoryType = "story";

    private readonly HttpClient _httpClient;
    private readonly ILogger<HackerNewsClient> _logger;

    public HackerNewsClient(HttpClient httpClient, ILogger<HackerNewsClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Fetching best-story IDs from Hacker News");

        var ids = await _httpClient
            .GetFromJsonAsync<int[]>(BestStoriesPath, cancellationToken)
            .ConfigureAwait(false);

        return ids ?? Array.Empty<int>();
    }

    public async Task<Story?> GetItemAsync(int id, CancellationToken cancellationToken)
    {
        var path = string.Format(System.Globalization.CultureInfo.InvariantCulture, ItemPathFormat, id);
        _logger.LogDebug("Fetching Hacker News item {ItemId}", id);

        var item = await _httpClient
            .GetFromJsonAsync<HackerNewsItem>(path, cancellationToken)
            .ConfigureAwait(false);

        return MapToStory(item);
    }
    
    private static Story? MapToStory(HackerNewsItem? item) =>
        item is { Type: StoryType, Title: not null }
            ? new Story(
                Id: item.Id,
                Title: item.Title,
                Url: item.Url,
                PostedBy: item.By ?? string.Empty,
                Time: DateTimeOffset.FromUnixTimeSeconds(item.Time),
                Score: item.Score,
                CommentCount: item.Descendants ?? 0)
            : null;
}
