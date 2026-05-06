using System.Globalization;
using HackerNewsBestStories.Application;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HackerNewsBestStories.Api;

internal static class BestStoriesEndpoints
{
    /// <summary>Lower bound for <c>n</c>.</summary>
    internal const int MinCount = 1;

    /// <summary>Upper bound for <c>n</c>.</summary>
    internal const int MaxCount = 500;
    
    private const string TimeFormat = "yyyy-MM-ddTHH:mm:sszzz";
    
    public static IEndpointRouteBuilder MapBestStoriesEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/best-stories/{n:int}", GetBestStoriesAsync)
            .WithName("GetBestStories")
            .WithTags("BestStories")
            .WithSummary("Returns the top n Hacker News best stories sorted by score descending.")
            .WithDescription(
                $"Fetches up to {MaxCount} of the current Hacker News best stories and returns " +
                "them sorted by score descending. Backed by an in-memory cache so inbound load " +
                "is decoupled from outbound calls to Hacker News.")
            .Produces<IReadOnlyList<StoryResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .WithOpenApi(operation =>
            {
                var nParam = operation.Parameters[0];
                nParam.Description = $"Number of stories to return. Must be between {MinCount} and {MaxCount} inclusive.";
                nParam.Example = new Microsoft.OpenApi.Any.OpenApiInteger(10);
                return operation;
            });

        return routes;
    }

    private static async Task<Results<Ok<IReadOnlyList<StoryResponse>>, ValidationProblem>> GetBestStoriesAsync(
        int n,
        IBestStoriesService service,
        CancellationToken cancellationToken)
    {
        if (n < MinCount || n > MaxCount)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["n"] = new[] { $"Value must be between {MinCount} and {MaxCount} inclusive." },
            });
        }

        var stories = await service.GetBestStoriesAsync(n, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<StoryResponse> response = stories.Select(ToResponse).ToArray();
        return TypedResults.Ok(response);
    }

    private static StoryResponse ToResponse(Story story) =>
        new(
            Title: story.Title,
            Uri: story.Url,
            PostedBy: story.PostedBy,
            Time: story.Time.ToString(TimeFormat, CultureInfo.InvariantCulture),
            Score: story.Score,
            CommentCount: story.CommentCount);
}
