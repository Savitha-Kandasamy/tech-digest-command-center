using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Net;
using System.Text;
using TechDigest.Api.Models;

namespace TechDigest.Api.Services;

public interface IEmailService
{
    Task<string> SendDigestAsync(IReadOnlyList<BlogPost> posts, string email, CancellationToken ct = default);
    Task<string> SendVerificationCodeAsync(string email, string code, CancellationToken ct = default);
    Task<string> SendPasswordResetAsync(string email, string resetUrl, CancellationToken ct = default);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task<string> SendDigestAsync(IReadOnlyList<BlogPost> posts, string email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email address required.", nameof(email));

        var subject = $"🚀 Tech Digest — {posts.Count} update{(posts.Count == 1 ? "" : "s")}";
        return SendMailAsync(email, subject, BuildHtml(posts), BuildPlainText(posts), ct);
    }

    public Task<string> SendVerificationCodeAsync(string email, string code, CancellationToken ct = default) =>
        SendMailAsync(email, "Your Tech Digest verification code", VerificationHtml(code), $"Your verification code: {code}", ct);

    public Task<string> SendPasswordResetAsync(string email, string resetUrl, CancellationToken ct = default) =>
        SendMailAsync(email, "Reset your Tech Digest password", ResetPasswordHtml(resetUrl), $"Reset your password: {resetUrl}", ct);

    // ---- SMTP transport ----

    private async Task<string> SendMailAsync(string to, string subject, string html, string text, CancellationToken ct)
    {
        var host = _config["Smtp:Host"] ?? "smtp.gmail.com";
        var port = int.Parse(_config["Smtp:Port"] ?? "587");
        var user = _config["Smtp:User"] ?? throw new InvalidOperationException("Smtp:User missing");
        var password = _config["Smtp:Password"]
            ?? throw new InvalidOperationException("Smtp:Password missing — set via `dotnet user-secrets set Smtp:Password ...`");
        var fromName = _config["Smtp:FromName"] ?? "Tech Digest";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, user));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = html, TextBody = text }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(user, password, ct);
        var response = await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);

        _logger.LogInformation("Email sent to {Email}: {Subject}", to, subject);
        return response;
    }

    // ---- HTML / plain-text builders ----

    private static string BuildPlainText(IReadOnlyList<BlogPost> posts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Today's tech digest:").AppendLine();
        foreach (var p in posts)
        {
            var marker = p.Importance switch { "urgent" => "🚨 ", "important" => "⭐ ", _ => "• " };
            sb.AppendLine($"{marker}{p.Title}");
            if (!string.IsNullOrWhiteSpace(p.AiSummary)) sb.AppendLine($"  {p.AiSummary}");
            sb.AppendLine($"  {p.SourceName} · {p.ReadingTimeMinutes} min read · {p.Published:yyyy-MM-dd}");
            sb.AppendLine($"  {p.Link}").AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildHtml(IReadOnlyList<BlogPost> posts)
    {
        var sb = new StringBuilder();
        sb.Append("<div style='font-family:Segoe UI,Arial,sans-serif;max-width:680px;margin:0 auto;background:#0f172a;color:#e2e8f0;padding:32px;border-radius:12px;'>");
        sb.Append("<h2 style='margin:0 0 8px;color:#38bdf8;font-size:24px;'>🚀 Your Tech Digest</h2>");
        sb.Append($"<p style='margin:0 0 24px;color:#94a3b8;font-size:13px;'>{posts.Count} curated updates · {DateTime.UtcNow:MMM d, yyyy}</p>");

        foreach (var p in posts) AppendPostCard(sb, p);

        sb.Append("<div style='border-top:1px solid #1e293b;padding-top:16px;margin-top:8px;color:#475569;font-size:11px;text-align:center;'>");
        sb.Append("Tech Digest · Daily updates from the world of tech");
        sb.Append("</div></div>");
        return sb.ToString();
    }

    private static void AppendPostCard(StringBuilder sb, BlogPost p)
    {
        sb.Append("<div style='border-top:1px solid #1e293b;padding:20px 0;'>");

        if (p.Importance == "urgent")
            sb.Append("<div style='display:inline-block;background:#7f1d1d;color:#fecaca;font-size:10px;font-weight:700;letter-spacing:1px;text-transform:uppercase;padding:3px 10px;border-radius:4px;margin-bottom:10px;'>🚨 Urgent</div>");
        else if (p.Importance == "important")
            sb.Append("<div style='display:inline-block;background:#78350f;color:#fde68a;font-size:10px;font-weight:700;letter-spacing:1px;text-transform:uppercase;padding:3px 10px;border-radius:4px;margin-bottom:10px;'>⭐ Important</div>");

        if (!string.IsNullOrWhiteSpace(p.Thumbnail))
            sb.Append($"<img src='{p.Thumbnail}' alt='' style='width:100%;max-height:180px;object-fit:cover;border-radius:8px;margin-bottom:12px;' />");

        sb.Append($"<a href='{p.Link}' style='color:#38bdf8;font-size:18px;font-weight:600;text-decoration:none;display:block;margin-bottom:6px;'>{WebUtility.HtmlEncode(p.Title)}</a>");
        sb.Append("<div style='color:#64748b;font-size:12px;margin-bottom:10px;'>");
        sb.Append($"<span style='background:#1e293b;padding:2px 8px;border-radius:4px;color:#94a3b8;'>{WebUtility.HtmlEncode(p.SourceName ?? "")}</span>");
        sb.Append($" · {p.ReadingTimeMinutes} min read · {p.Published:MMM d, yyyy}");
        sb.Append("</div>");

        if (!string.IsNullOrWhiteSpace(p.AiSummary))
        {
            sb.Append("<div style='background:#1e293b;border-left:3px solid #38bdf8;padding:12px 14px;border-radius:6px;margin:8px 0;color:#cbd5e1;font-size:14px;line-height:1.6;'>");
            sb.Append("<div style='color:#38bdf8;font-size:10px;font-weight:600;text-transform:uppercase;letter-spacing:1px;margin-bottom:4px;'>TL;DR</div>");
            sb.Append(WebUtility.HtmlEncode(p.AiSummary));
            sb.Append("</div>");
        }
        else
        {
            sb.Append($"<div style='color:#cbd5e1;font-size:14px;line-height:1.6;'>{WebUtility.HtmlEncode(p.Summary)}</div>");
        }

        sb.Append("</div>");
    }

    private static string VerificationHtml(string code) => $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:0 auto;padding:32px;background:#0f172a;color:#e2e8f0;border-radius:12px;'>
  <h2 style='color:#38bdf8;margin:0 0 16px;'>Verify your email</h2>
  <p style='color:#cbd5e1;margin:0 0 24px;'>Use this code to verify your Tech Digest account. It expires in 15 minutes.</p>
  <div style='font-size:32px;font-weight:700;letter-spacing:8px;background:#1e293b;padding:20px;text-align:center;border-radius:8px;color:#38bdf8;'>{code}</div>
  <p style='color:#64748b;font-size:12px;margin-top:24px;'>If you didn't sign up, ignore this email.</p>
</div>";

    private static string ResetPasswordHtml(string resetUrl) => $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:0 auto;padding:32px;background:#0f172a;color:#e2e8f0;border-radius:12px;'>
  <h2 style='color:#38bdf8;margin:0 0 16px;'>Reset your password</h2>
  <p style='color:#cbd5e1;margin:0 0 24px;'>Click the button below to choose a new password. This link expires in 1 hour.</p>
  <a href='{resetUrl}' style='display:inline-block;background:#38bdf8;color:#0f172a;padding:12px 24px;border-radius:8px;text-decoration:none;font-weight:600;'>Reset password</a>
  <p style='color:#64748b;font-size:12px;margin-top:24px;'>If you didn't request this, ignore this email.</p>
</div>";
}
