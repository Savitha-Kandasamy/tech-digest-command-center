using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public interface ISummarizerService
{
    Task<IReadOnlyList<BlogPost>> AddSummariesAsync(IReadOnlyList<BlogPost> posts, CancellationToken ct = default);
}

public class GeminiSummarizerService : ISummarizerService
{
    private const string Endpoint =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";

    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<GeminiSummarizerService> _logger;

    public GeminiSummarizerService(HttpClient http, IConfiguration config, ILogger<GeminiSummarizerService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async Task<IReadOnlyList<BlogPost>> AddSummariesAsync(IReadOnlyList<BlogPost> posts, CancellationToken ct = default)
    {
        var apiKey = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) || posts.Count == 0)
            return SortByImportance(posts.Select(p => p with { Importance = ClassifyByKeywords(p) }).ToList());

        var enriched = new List<BlogPost>(posts.Count);
        foreach (var p in posts)
        {
            try
            {
                var (summary, importance) = await SummarizeAsync(apiKey, p, ct);
                enriched.Add(p with
                {
                    AiSummary = summary,
                    Importance = importance ?? ClassifyByKeywords(p)
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini failed for {Title}", p.Title);
                enriched.Add(p with { Importance = ClassifyByKeywords(p) });
            }
        }
        return SortByImportance(enriched);
    }

    private static List<BlogPost> SortByImportance(List<BlogPost> posts)
    {
        int Rank(string i) => i switch { "urgent" => 0, "important" => 1, _ => 2 };
        return posts
            .OrderBy(p => Rank(p.Importance))
            .ThenByDescending(p => p.Published)
            .ToList();
    }

    private static string ClassifyByKeywords(BlogPost p)
    {
        var text = ($"{p.Title} {p.Summary}").ToLowerInvariant();
        string[] urgent = { "zero-day", "zero day", "breach", "data leak", "exploit", "cve-", "outage", "down for", "actively exploited", "ransomware", "critical vulnerability" };
        string[] important = { "release", "launches", "announces", "acquires", "acquisition", "general availability", "ga release", "deprecat", "end of life", "lays off", "layoffs", "ipo" };
        if (urgent.Any(k => text.Contains(k))) return "urgent";
        if (important.Any(k => text.Contains(k))) return "important";
        return "normal";
    }

    private async Task<(string? summary, string? importance)> SummarizeAsync(string apiKey, BlogPost post, CancellationToken ct)
    {
        var prompt =
            "Analyze this tech article and return ONLY a JSON object (no markdown, no backticks) with two fields:\n" +
            "  - \"summary\": EXACTLY 2 short sentences, information-dense, no fluff\n" +
            "  - \"importance\": one of \"urgent\" (security breach, outage, zero-day, layoffs, critical CVE), " +
            "\"important\" (major release, acquisition, GA launch, deprecation), or \"normal\" (everything else)\n\n" +
            $"Title: {post.Title}\nSource: {post.SourceName}\n\nContent:\n{post.Summary}";

        var url = $"{Endpoint}?key={apiKey}";
        using var res = await _http.PostAsJsonAsync(url, new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { maxOutputTokens = 300, temperature = 0.3 }
        }, ct);

        if (!res.IsSuccessStatusCode)
        {
            var err = await res.Content.ReadAsStringAsync(ct);
            _logger.LogWarning("Gemini {Status}: {Body}", res.StatusCode, err);
            return (null, null);
        }

        var body = await res.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        var text = doc.RootElement.GetProperty("candidates")[0]
            .GetProperty("content").GetProperty("parts")[0]
            .GetProperty("text").GetString()?.Trim();

        if (string.IsNullOrWhiteSpace(text)) return (null, null);

        var json = Regex.Match(text, @"\{[\s\S]*\}").Value;
        if (string.IsNullOrWhiteSpace(json)) return (text, null);

        try
        {
            using var parsed = JsonDocument.Parse(json);
            var summary = parsed.RootElement.TryGetProperty("summary", out var s) ? s.GetString() : null;
            var importance = parsed.RootElement.TryGetProperty("importance", out var i) ? i.GetString()?.ToLowerInvariant() : null;
            if (importance is not ("urgent" or "important" or "normal")) importance = "normal";
            return (summary, importance);
        }
        catch
        {
            return (text, null);
        }
    }
}
