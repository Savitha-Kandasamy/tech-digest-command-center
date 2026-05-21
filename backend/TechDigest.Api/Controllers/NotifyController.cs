using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using TechDigest.Api.Data;
using TechDigest.Api.Models;
using TechDigest.Api.Services;

namespace TechDigest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotifyController : ControllerBase
{
    private readonly IRssFeedService _rss;
    private readonly IEmailService _mailer;
    private readonly ISummarizerService _summarizer;
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<NotifyController> _logger;

    public NotifyController(
        IRssFeedService rss,
        IEmailService mailer,
        ISummarizerService summarizer,
        AppDbContext db,
        IConfiguration config,
        ILogger<NotifyController> logger)
    {
        _rss = rss;
        _mailer = mailer;
        _summarizer = summarizer;
        _db = db;
        _config = config;
        _logger = logger;
    }

    [HttpGet("preview")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<BlogPost>>> Preview([FromQuery] int? maxItems, CancellationToken ct = default)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();

        var max = maxItems ?? user.MaxItemsPerDigest;
        var posts = await FetchPostsAsync(user, max, ct);
        return Ok(posts);
    }

    [HttpGet("next-send")]
    [Authorize]
    public async Task<ActionResult<object>> NextSend(CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();

        var enabled = user.DailyDigestEnabled && user.EmailVerified;
        var snoozedUntil = user.SnoozeUntil > DateTime.UtcNow ? user.SnoozeUntil : null;

        var sendTime = TimeOnly.Parse(_config["DailyDigest:SendTimeUtc"] ?? "04:00");
        var now = DateTime.UtcNow;
        var next = DateTime.SpecifyKind(DateOnly.FromDateTime(now).ToDateTime(sendTime), DateTimeKind.Utc);
        if (next <= now) next = next.AddDays(1);
        next = NextEligibleDay(next, user.Frequency);
        if (snoozedUntil is not null && next < snoozedUntil)
            next = NextEligibleDay(snoozedUntil.Value, user.Frequency);

        return Ok(new
        {
            enabled,
            frequency = user.Frequency,
            snoozedUntil,
            nextSendUtc = enabled ? next : (DateTime?)null
        });
    }

    [HttpGet("history")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<object>>> History(CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();

        var cutoff = DateTime.UtcNow.AddDays(-30);
        var rows = await _db.DigestHistories
            .Where(d => d.UserId == user.Id && d.SentAt >= cutoff)
            .OrderByDescending(d => d.SentAt)
            .Take(50)
            .ToListAsync(ct);

        return Ok(rows.Select(r => new
        {
            r.Id, r.SentAt, r.Subject, r.PostCount, r.DeliveryChannels, r.Success,
            Posts = SafeDeserializePosts(r.PostsJson)
        }));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<NotifyResponse>> Blast([FromBody] NotifyRequest? request, CancellationToken ct = default)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();
        if (!user.EmailVerified) return BadRequest(new { error = "Please verify your email first." });

        var emails = SafeArray(user.DestinationEmailsJson);
        if (emails.Length == 0) emails = new[] { user.Email };
        var maxItems = request?.MaxItems ?? user.MaxItemsPerDigest;

        var posts = await FetchPostsAsync(user, maxItems, ct);
        if (posts.Count == 0)
            return StatusCode(503, new { error = "No posts retrieved." });

        var history = new DigestHistory
        {
            UserId = user.Id,
            Subject = $"🚀 Tech Digest — {posts.Count} update(s)",
            PostsJson = JsonSerializer.Serialize(posts),
            PostCount = posts.Count,
            DeliveryChannels = "email"
        };

        try
        {
            string? messageId = null;
            foreach (var email in emails)
                messageId = await _mailer.SendDigestAsync(posts, email, ct);

            history.Success = true;
            _db.DigestHistories.Add(history);
            await _db.SaveChangesAsync(ct);

            return Ok(new NotifyResponse
            {
                MessageId = messageId ?? "",
                LatestPost = posts[0],
                ItemCount = posts.Count
            });
        }
        catch (Exception ex)
        {
            history.Success = false;
            history.ErrorMessage = ex.Message;
            _db.DigestHistories.Add(history);
            await _db.SaveChangesAsync(ct);
            _logger.LogError(ex, "Dispatch failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    // ---- helpers ----

    private async Task<IReadOnlyList<BlogPost>> FetchPostsAsync(User user, int maxItems, CancellationToken ct)
    {
        var topics = SafeArray(user.TopicsJson);
        var custom = SafeArray(user.CustomFeedsJson);
        var posts = await _rss.FetchLatestForUserAsync(topics, custom, maxItems, ct);
        return await _summarizer.AddSummariesAsync(posts, ct);
    }

    private static DateTime NextEligibleDay(DateTime candidate, string frequency)
    {
        for (int i = 0; i < 8; i++)
        {
            var day = candidate.DayOfWeek;
            var ok = frequency switch
            {
                "Daily" => true,
                "Weekdays" => day >= DayOfWeek.Monday && day <= DayOfWeek.Friday,
                "Weekly" => day == DayOfWeek.Monday,
                "OnDemand" => false,
                _ => true
            };
            if (ok) return candidate;
            candidate = candidate.AddDays(1);
        }
        return candidate;
    }

    private async Task<User?> GetCurrentUser(CancellationToken ct)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(idClaim, out var id)) return null;
        return await _db.Users.FindAsync(new object[] { id }, ct);
    }

    private static string[] SafeArray(string json)
    {
        try { return JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>(); }
        catch { return Array.Empty<string>(); }
    }

    private static List<BlogPost> SafeDeserializePosts(string json)
    {
        try { return JsonSerializer.Deserialize<List<BlogPost>>(json) ?? new List<BlogPost>(); }
        catch { return new List<BlogPost>(); }
    }
}
