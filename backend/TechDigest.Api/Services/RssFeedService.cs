using System.ServiceModel.Syndication;
using System.Xml;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public interface IRssFeedService
{
    Task<IReadOnlyList<BlogPost>> FetchLatestAsync(int maxItems, CancellationToken ct = default);
}

public class RssFeedService : IRssFeedService
{
    private readonly HttpClient _http;
    private readonly ILogger<RssFeedService> _logger;
    private readonly IReadOnlyList<string> _feedUrls;

    public RssFeedService(HttpClient http, IConfiguration config, ILogger<RssFeedService> logger)
    {
        _http = http;
        _logger = logger;
        _feedUrls = config.GetSection("RssFeeds").Get<string[]>()
            ?? new[] { "https://devblogs.microsoft.com/dotnet/feed/" };
    }

    public async Task<IReadOnlyList<BlogPost>> FetchLatestAsync(int maxItems, CancellationToken ct = default)
    {
        var all = new List<BlogPost>();

        foreach (var url in _feedUrls)
        {
            try
            {
                await using var stream = await _http.GetStreamAsync(url, ct);
                using var reader = XmlReader.Create(stream);
                var feed = SyndicationFeed.Load(reader);

                foreach (var item in feed.Items)
                {
                    all.Add(new BlogPost(
                        Title: item.Title?.Text ?? "(untitled)",
                        Link: item.Links.FirstOrDefault()?.Uri.ToString() ?? "",
                        Summary: StripHtml(item.Summary?.Text ?? ""),
                        Author: item.Authors.FirstOrDefault()?.Name ?? "Microsoft .NET Team",
                        Published: item.PublishDate
                    ));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch feed {Url}", url);
            }
        }

        return all
            .OrderByDescending(p => p.Published)
            .Take(maxItems)
            .ToList();
    }

    private static string StripHtml(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";
        var text = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty);
        text = System.Net.WebUtility.HtmlDecode(text).Trim();
        return text.Length > 400 ? text[..400] + "…" : text;
    }
}
