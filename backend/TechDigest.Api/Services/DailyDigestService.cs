namespace TechDigest.Api.Services;

public sealed class DailyDigestService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<DailyDigestService> _logger;

    public DailyDigestService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<DailyDigestService> logger)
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
            _logger.LogInformation("Next daily digest scheduled in {Hours:F1} hours", delay.TotalHours);
            await Task.Delay(delay, stoppingToken);

            if (!stoppingToken.IsCancellationRequested)
                await SendDailyDigestAsync(stoppingToken);
        }
    }

    private TimeSpan TimeUntilNextSend()
    {
        // Default 04:00 UTC = 9:30 AM IST
        var sendTimeStr = _config["DailyDigest:SendTimeUtc"] ?? "04:00";
        var sendTime = TimeOnly.Parse(sendTimeStr);
        var now = DateTime.UtcNow;
        var nextSend = DateTime.SpecifyKind(
            DateOnly.FromDateTime(now).ToDateTime(sendTime),
            DateTimeKind.Utc);

        if (nextSend <= now)
            nextSend = nextSend.AddDays(1);

        return nextSend - now;
    }

    private async Task SendDailyDigestAsync(CancellationToken ct)
    {
        var recipientEmail = _config["DailyDigest:RecipientEmail"];
        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            _logger.LogWarning("DailyDigest:RecipientEmail not configured — skipping");
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var rss = scope.ServiceProvider.GetRequiredService<IRssFeedService>();
            var mailer = scope.ServiceProvider.GetRequiredService<ICourierService>();

            var posts = await rss.FetchLatestAsync(5, ct);
            if (posts.Count == 0)
            {
                _logger.LogWarning("No posts fetched — skipping daily digest");
                return;
            }

            var messageId = await mailer.SendDigestAsync(posts, recipientEmail, null, ct);
            _logger.LogInformation("Daily digest sent — {MessageId}", messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Daily digest failed");
        }
    }
}
