namespace TechDigest.Api.Models;

public record BlogPost(
    string Title,
    string Link,
    string Summary,
    string Author,
    DateTimeOffset Published,
    string? Thumbnail = null,
    string? SourceName = null,
    int ReadingTimeMinutes = 1,
    string? AiSummary = null,
    string Importance = "normal",
    string? TopicId = null
);
