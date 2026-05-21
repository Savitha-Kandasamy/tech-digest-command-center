namespace TechDigest.Api.Services;

public record TopicDefinition(string Id, string Name, string[] FeedUrls);

public static class TopicCatalog
{
    public static readonly TopicDefinition[] All =
    {
        new("dotnet", ".NET", new[] {
            "https://devblogs.microsoft.com/dotnet/feed/",
            "https://devblogs.microsoft.com/aspnet/feed/",
            "https://devblogs.microsoft.com/visualstudio/feed/"
        }),
        new("ai", "AI / ML", new[] {
            "https://openai.com/blog/rss.xml"
        }),
        new("cloud", "Cloud", new[] {
            "https://aws.amazon.com/blogs/aws/feed/",
            "https://cloudblog.withgoogle.com/rss/"
        }),
        new("devtools", "Dev Tools", new[] {
            "https://github.blog/feed/",
            "https://stackoverflow.blog/feed/"
        }),
        new("startups", "Startups & Tech News", new[] {
            "https://techcrunch.com/feed/",
            "https://hnrss.org/frontpage"
        }),
        new("general", "General Tech", new[] {
            "https://www.theverge.com/rss/index.xml",
            "https://feeds.arstechnica.com/arstechnica/index",
            "https://www.wired.com/feed/rss"
        })
    };

    public static IEnumerable<(string TopicId, string Url)> ResolveFeedTuples(IEnumerable<string> topicIds)
    {
        var ids = topicIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return All
            .Where(t => ids.Contains(t.Id))
            .SelectMany(t => t.FeedUrls.Select(u => (t.Id, u)))
            .Distinct();
    }

    public static IEnumerable<string> ResolveFeedUrls(IEnumerable<string> topicIds) =>
        ResolveFeedTuples(topicIds).Select(t => t.Url);
}
