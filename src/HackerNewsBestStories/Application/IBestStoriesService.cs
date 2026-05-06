namespace HackerNewsBestStories.Application;

public interface IBestStoriesService
{
    Task<IReadOnlyList<Story>> GetBestStoriesAsync(int count, CancellationToken cancellationToken);
}
