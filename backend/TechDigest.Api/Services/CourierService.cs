using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Text;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public interface ICourierService
{
    Task<string> SendDigestAsync(
        IReadOnlyList<BlogPost> posts,
        string? email,
        string? whatsAppNumber,
        CancellationToken ct = default);
}

public class CourierService : ICourierService
{
    private readonly IConfiguration _config;
    private readonly ILogger<CourierService> _logger;

    public CourierService(IConfiguration config, ILogger<CourierService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<string> SendDigestAsync(
        IReadOnlyList<BlogPost> posts,
        string? email,
        string? whatsAppNumber,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        var host = _config["Smtp:Host"] ?? "smtp.gmail.com";
        var port = int.Parse(_config["Smtp:Port"] ?? "587");
        var user = _config["Smtp:User"]
            ?? throw new InvalidOperationException("Smtp:User is not configured.");
        var password = _config["Smtp:Password"]
            ?? throw new InvalidOperationException("Smtp:Password is not configured.");
        var fromName = _config["Smtp:FromName"] ?? "Tech Digest";

        var subject = $"[.NET Digest] {posts.Count} fresh update{(posts.Count == 1 ? "" : "s")}";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, user));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;
        message.Body = new BodyBuilder
        {
            HtmlBody = BuildHtml(posts),
            TextBody = BuildPlainText(posts)
        }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(user, password, ct);
        var response = await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);

        _logger.LogInformation("Email sent to {Email} — {Subject}", email, subject);
        return response;
    }

    private static string BuildPlainText(IReadOnlyList<BlogPost> posts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Latest from the Microsoft .NET engineering teams:");
        sb.AppendLine();
        foreach (var p in posts)
        {
            sb.AppendLine($"• {p.Title}");
            sb.AppendLine($"  {p.Published:yyyy-MM-dd} — {p.Author}");
            sb.AppendLine($"  {p.Link}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildHtml(IReadOnlyList<BlogPost> posts)
    {
        var sb = new StringBuilder();
        sb.Append("<div style='font-family:Segoe UI,Arial,sans-serif;background:#0f172a;color:#e2e8f0;padding:24px;border-radius:12px;'>");
        sb.Append("<h2 style='margin:0 0 16px;color:#38bdf8;'>.NET Tech Digest</h2>");
        foreach (var p in posts)
        {
            sb.Append("<div style='border-top:1px solid #1e293b;padding:16px 0;'>");
            sb.Append($"<a href='{p.Link}' style='color:#38bdf8;font-size:16px;font-weight:600;text-decoration:none;'>{System.Net.WebUtility.HtmlEncode(p.Title)}</a>");
            sb.Append($"<div style='color:#94a3b8;font-size:12px;margin:4px 0 8px;'>{p.Published:MMM d, yyyy} · {System.Net.WebUtility.HtmlEncode(p.Author)}</div>");
            sb.Append($"<div style='color:#cbd5e1;font-size:14px;line-height:1.5;'>{System.Net.WebUtility.HtmlEncode(p.Summary)}</div>");
            sb.Append("</div>");
        }
        sb.Append("</div>");
        return sb.ToString();
    }
}
