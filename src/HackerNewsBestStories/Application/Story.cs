namespace HackerNewsBestStories.Application;

public sealed record Story(
    int Id,
    string Title,
    string? Url,
    string PostedBy,
    DateTimeOffset Time,
    int Score,
    int CommentCount);
