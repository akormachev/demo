namespace HackerNewsBestStories.Application;

public interface IHackerNewsGateway
{
    Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken);
    Task<Story?> GetItemAsync(int id, CancellationToken cancellationToken);
}
