using System.Text.Json.Serialization;

namespace HackerNewsBestStories.Api;

public sealed record StoryResponse(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("uri")] string? Uri,
    [property: JsonPropertyName("postedBy")] string PostedBy,
    [property: JsonPropertyName("time")] string Time,
    [property: JsonPropertyName("score")] int Score,
    [property: JsonPropertyName("commentCount")] int CommentCount);
