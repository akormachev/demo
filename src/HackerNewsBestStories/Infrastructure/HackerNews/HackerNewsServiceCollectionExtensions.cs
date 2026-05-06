using HackerNewsBestStories.Application;

namespace HackerNewsBestStories.Infrastructure.HackerNews;

internal static class HackerNewsServiceCollectionExtensions
{
    private static readonly Uri HackerNewsBaseAddress = new("https://hacker-news.firebaseio.com/v0/");
    
    public static IServiceCollection AddHackerNewsClient(this IServiceCollection services)
    {
        services
            .AddHttpClient<IHackerNewsGateway, HackerNewsClient>(client =>
            {
                client.BaseAddress = HackerNewsBaseAddress;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("HackerNewsBestStories/1.0");
            })
            .AddStandardResilienceHandler();

        return services;
    }
}
