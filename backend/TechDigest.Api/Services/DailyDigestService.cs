using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TechDigest.Api.Data;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public sealed class DailyDigestService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<DailyDigestService> _logger;

    public DailyDigestService(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<DailyDigestService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeUntilNextSend();
            _logger.LogInformation("Next digest check in {Hours:F1} hours", delay.TotalHours);
            await Task.Delay(delay, stoppingToken);
            if (!stoppingToken.IsCancellationRequested)
                await SendDailyDigestAsync(stoppingToken);
        }
    }

    private TimeSpan TimeUntilNextSend()
    {
        var sendTimeStr = _config["DailyDigest:SendTimeUtc"] ?? "04:00";
        var sendTime = TimeOnly.Parse(sendTimeStr);
        var now = DateTime.UtcNow;
        var next = DateTime.SpecifyKind(DateOnly.FromDateTime(now).ToDateTime(sendTime), DateTimeKind.Utc);
        if (next <= now) next = next.AddDays(1);
        return next - now;
    }

    private async Task SendDailyDigestAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var rss = scope.ServiceProvider.GetRequiredService<IRssFeedService>();
            var summarizer = scope.ServiceProvider.GetRequiredService<ISummarizerService>();
            var mailer = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var today = DateTime.UtcNow.DayOfWeek;
            var now = DateTime.UtcNow;

            var subscribers = await db.Users
                .Where(u => u.DailyDigestEnabled && u.EmailVerified)
                .Where(u => u.SnoozeUntil == null || u.SnoozeUntil < now)
                .ToListAsync(ct);

            subscribers = subscribers.Where(u => ShouldSendToday(u.Frequency, today)).ToList();

            if (subscribers.Count == 0)
            {
                _logger.LogInformation("No eligible subscribers today");
                return;
            }

            foreach (var user in subscribers)
            {
                var emails = SafeArray(user.DestinationEmailsJson);
                if (emails.Length == 0) emails = new[] { user.Email };
                var topics = SafeArray(user.TopicsJson);
                var custom = SafeArray(user.CustomFeedsJson);

                try
                {
                    var posts = await rss.FetchLatestForUserAsync(topics, custom, user.MaxItemsPerDigest, ct);
                    if (posts.Count == 0) continue;
                    var enriched = await summarizer.AddSummariesAsync(posts, ct);

                    var history = new DigestHistory
                    {
                        UserId = user.Id,
                        Subject = $"🚀 Tech Digest — {enriched.Count} update(s)",
                        PostsJson = JsonSerializer.Serialize(enriched),
                        PostCount = enriched.Count,
                        DeliveryChannels = "email"
                    };

                    foreach (var email in emails)
                        await mailer.SendDigestAsync(enriched, email, ct);
                    history.Success = true;
                    db.DigestHistories.Add(history);
                    await db.SaveChangesAsync(ct);
                    _logger.LogInformation("Daily digest sent to {Email}", string.Join(", ", emails));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Daily digest failed for user {UserId}", user.Id);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Daily digest batch failed");
        }
    }

    private static bool ShouldSendToday(string frequency, DayOfWeek today) => frequency switch
    {
        "Daily" => true,
        "Weekdays" => today >= DayOfWeek.Monday && today <= DayOfWeek.Friday,
        "Weekly" => today == DayOfWeek.Monday,
        "OnDemand" => false,
        _ => true
    };

    private static string[] SafeArray(string json)
    {
        try { return JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>(); }
        catch { return Array.Empty<string>(); }
    }
}
