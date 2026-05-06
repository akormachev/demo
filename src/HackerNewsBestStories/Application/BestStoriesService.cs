using Microsoft.Extensions.Caching.Memory;

namespace HackerNewsBestStories.Application;

internal sealed class BestStoriesService : IBestStoriesService
{
    private const string IdsCacheKey = "beststories:ids";
    private const string ItemCacheKeyPrefix = "item:";

    /// <summary>The best-story ID list reorders frequently, so prefer freshness over hit-rate.</summary>
    private static readonly TimeSpan IdsCacheTtl = TimeSpan.FromSeconds(60);

    /// <summary>Individual item scores/comment counts drift slowly; longer TTL for higher hit-rate.</summary>
    private static readonly TimeSpan ItemCacheTtl = TimeSpan.FromMinutes(5);

    private readonly IHackerNewsGateway _gateway;
    private readonly IMemoryCache _cache;

    public BestStoriesService(IHackerNewsGateway gateway, IMemoryCache cache)
    {
        _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<IReadOnlyList<Story>> GetBestStoriesAsync(int count, CancellationToken cancellationToken)
    {
        if (count <= 0)
        {
            return Array.Empty<Story>();
        }

        var ids = await _cache.GetOrCreateAsync(IdsCacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = IdsCacheTtl;
            return _gateway.GetBestStoryIdsAsync(cancellationToken);
        }).ConfigureAwait(false) ?? Array.Empty<int>();

        var take = Math.Min(count, ids.Count);
        if (take == 0)
        {
            return Array.Empty<Story>();
        }

        var fetches = new Task<Story?>[take];
        for (var i = 0; i < take; i++)
        {
            fetches[i] = GetStoryAsync(ids[i], cancellationToken);
        }

        var stories = await Task.WhenAll(fetches).ConfigureAwait(false);

        return stories
            .Where(static s => s is not null)
            .OrderByDescending(static s => s!.Score)
            .Cast<Story>()
            .ToArray();
    }
    
    private Task<Story?> GetStoryAsync(int id, CancellationToken cancellationToken) =>
        _cache.GetOrCreateAsync(ItemCacheKeyPrefix + id, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ItemCacheTtl;
            return _gateway.GetItemAsync(id, cancellationToken);
        });
}
