using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public interface IRssFeedService
{
    Task<IReadOnlyList<BlogPost>> FetchLatestAsync(int maxItems, CancellationToken ct = default);
    Task<IReadOnlyList<BlogPost>> FetchLatestForUserAsync(
        IEnumerable<string> topicIds,
        IEnumerable<string> customFeedUrls,
        int maxItems,
        CancellationToken ct = default);
}

public class RssFeedService : IRssFeedService
{
    private readonly HttpClient _http;
    private readonly ILogger<RssFeedService> _logger;
    private readonly IReadOnlyList<string> _defaultFeedUrls;

    public RssFeedService(HttpClient http, IConfiguration config, ILogger<RssFeedService> logger)
    {
        _http = http;
        _logger = logger;
        _defaultFeedUrls = config.GetSection("RssFeeds").Get<string[]>()
            ?? new[] { "https://devblogs.microsoft.com/dotnet/feed/" };

        // Some feeds (e.g. Reddit, certain cloud providers) reject requests without a UA.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("TechDigest/1.0 (personal RSS reader)");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/rss+xml, application/xml, text/xml, */*");
        _http.Timeout = TimeSpan.FromSeconds(20);
    }

    public Task<IReadOnlyList<BlogPost>> FetchLatestAsync(int maxItems, CancellationToken ct = default)
        => FetchFromTuplesAsync(_defaultFeedUrls.Select(u => ((string?)null, u)), maxItems, ct);

    public Task<IReadOnlyList<BlogPost>> FetchLatestForUserAsync(
        IEnumerable<string> topicIds,
        IEnumerable<string> customFeedUrls,
        int maxItems,
        CancellationToken ct = default)
    {
        var tuples = TopicCatalog.ResolveFeedTuples(topicIds)
            .Select(t => ((string?)t.TopicId, t.Url))
            .Concat(customFeedUrls
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => ((string?)"custom", u)))
            .ToList();

        if (tuples.Count == 0)
            tuples.AddRange(_defaultFeedUrls.Select(u => ((string?)null, u)));

        return FetchFromTuplesAsync(tuples, maxItems, ct);
    }

    private async Task<IReadOnlyList<BlogPost>> FetchFromTuplesAsync(
        IEnumerable<(string? TopicId, string Url)> tuples, int maxItems, CancellationToken ct)
    {
        var all = new List<BlogPost>();
        foreach (var (topicId, url) in tuples)
        {
            try
            {
                await using var stream = await _http.GetStreamAsync(url, ct);
                using var reader = XmlReader.Create(stream);
                var feed = SyndicationFeed.Load(reader);
                var sourceName = feed.Title?.Text ?? new Uri(url).Host;

                foreach (var item in feed.Items)
                {
                    var summaryHtml = item.Summary?.Text ?? "";
                    var summary = StripHtml(summaryHtml);
                    var wordCount = summary.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    var readingTime = Math.Max(1, wordCount / 200);
                    var thumbnail = ExtractThumbnail(item, summaryHtml);

                    all.Add(new BlogPost(
                        Title: item.Title?.Text ?? "(untitled)",
                        Link: item.Links.FirstOrDefault()?.Uri.ToString() ?? "",
                        Summary: summary,
                        Author: item.Authors.FirstOrDefault()?.Name ?? sourceName,
                        Published: item.PublishDate,
                        Thumbnail: thumbnail,
                        SourceName: sourceName,
                        ReadingTimeMinutes: readingTime,
                        TopicId: topicId
                    ));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch feed {Url}", url);
            }
        }

        var ordered = all.OrderByDescending(p => p.Published).ToList();
        return Deduplicate(ordered).Take(maxItems).ToList();
    }

    // Story dedup: normalise titles, group by 80% similarity, keep newest per cluster.
    private static IEnumerable<BlogPost> Deduplicate(IReadOnlyList<BlogPost> posts)
    {
        var kept = new List<(string Norm, BlogPost Post)>();
        foreach (var p in posts)
        {
            var norm = Normalize(p.Title);
            var match = kept.FirstOrDefault(k => Similar(k.Norm, norm) >= 0.8);
            if (match.Post is null)
            {
                kept.Add((norm, p));
            }
            // else duplicate — drop quietly (the newest by published-date wins because we iterate ordered desc)
        }
        return kept.Select(k => k.Post);
    }

    private static string Normalize(string s) =>
        Regex.Replace(s.ToLowerInvariant(), @"[^\p{L}\p{Nd}\s]+", " ").Trim();

    // Jaccard similarity over token sets — cheap and works well for short titles.
    private static double Similar(string a, string b)
    {
        var aTok = a.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var bTok = b.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (aTok.Count == 0 || bTok.Count == 0) return 0;
        var inter = aTok.Intersect(bTok).Count();
        var union = aTok.Union(bTok).Count();
        return (double)inter / union;
    }

    private static string? ExtractThumbnail(SyndicationItem item, string summaryHtml)
    {
        foreach (var ext in item.ElementExtensions)
        {
            try
            {
                var xml = ext.GetReader().ReadOuterXml();
                var m = Regex.Match(xml, @"url=[""']([^""']+\.(?:jpg|jpeg|png|gif|webp))[""']", RegexOptions.IgnoreCase);
                if (m.Success) return m.Groups[1].Value;
            }
            catch { }
        }
        var enc = item.Links.FirstOrDefault(l => l.RelationshipType == "enclosure");
        if (enc?.Uri != null) return enc.Uri.ToString();

        var match = Regex.Match(summaryHtml, @"<img[^>]+src=[""']([^""']+)[""']", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string StripHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";
        var text = Regex.Replace(html, "<.*?>", string.Empty);
        text = System.Net.WebUtility.HtmlDecode(text).Trim();
        return text.Length > 600 ? text[..600] + "…" : text;
    }
}
