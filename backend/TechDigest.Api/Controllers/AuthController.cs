using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using TechDigest.Api.Data;
using TechDigest.Api.Models;
using TechDigest.Api.Services;

namespace TechDigest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IJwtService _jwt;
    private readonly IEmailService _mailer;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AppDbContext db, IJwtService jwt, IEmailService mailer, IConfiguration config, ILogger<AuthController> logger)
    {
        _db = db;
        _jwt = jwt;
        _mailer = mailer;
        _config = config;
        _logger = logger;
    }

    [HttpGet("topics")]
    public ActionResult<IEnumerable<object>> ListTopics() =>
        Ok(TopicCatalog.All.Select(t => new { id = t.Id, name = t.Name }));

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        var emailNorm = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == emailNorm, ct))
            return Conflict(new { error = "Email already registered" });

        var code = VerificationService.GenerateSixDigitCode();
        var user = new User
        {
            Email = emailNorm,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            DestinationEmailsJson = JsonSerializer.Serialize(new[] { emailNorm }),
            EmailVerificationCode = code,
            EmailVerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        try { await _mailer.SendVerificationCodeAsync(emailNorm, code, ct); }
        catch (Exception ex) { _logger.LogWarning(ex, "Verification email failed"); }

        return Ok(BuildResponse(user));
    }

    [HttpPost("verify-email")]
    public async Task<ActionResult<AuthResponse>> VerifyEmail([FromBody] VerifyEmailRequest req, CancellationToken ct)
    {
        var emailNorm = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == emailNorm, ct);
        if (user is null) return NotFound(new { error = "User not found" });
        if (user.EmailVerified) return Ok(BuildResponse(user));

        if (user.EmailVerificationCode != req.Code
            || user.EmailVerificationCodeExpiry is null
            || user.EmailVerificationCodeExpiry < DateTime.UtcNow)
            return BadRequest(new { error = "Invalid or expired code" });

        user.EmailVerified = true;
        user.EmailVerificationCode = null;
        user.EmailVerificationCodeExpiry = null;
        await _db.SaveChangesAsync(ct);
        return Ok(BuildResponse(user));
    }

    [HttpPost("resend-code")]
    public async Task<ActionResult> ResendCode([FromBody] ForgotPasswordRequest req, CancellationToken ct)
    {
        var emailNorm = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == emailNorm, ct);
        if (user is null || user.EmailVerified) return Ok();

        user.EmailVerificationCode = VerificationService.GenerateSixDigitCode();
        user.EmailVerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15);
        await _db.SaveChangesAsync(ct);
        try { await _mailer.SendVerificationCodeAsync(emailNorm, user.EmailVerificationCode!, ct); } catch { }
        return Ok();
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var emailNorm = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == emailNorm, ct);
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { error = "Invalid credentials" });
        return Ok(BuildResponse(user));
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req, CancellationToken ct)
    {
        var emailNorm = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == emailNorm, ct);
        if (user is null) return Ok(); // don't leak

        user.PasswordResetToken = VerificationService.GenerateResetToken();
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
        await _db.SaveChangesAsync(ct);

        var baseUrl = _config["AppBaseUrl"] ?? "http://localhost:5173";
        var resetUrl = $"{baseUrl.TrimEnd('/')}/reset-password?token={user.PasswordResetToken}";
        try { await _mailer.SendPasswordResetAsync(emailNorm, resetUrl, ct); } catch { }
        return Ok();
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult<AuthResponse>> ResetPassword([FromBody] ResetPasswordRequest req, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.PasswordResetToken == req.Token
            && u.PasswordResetTokenExpiry != null
            && u.PasswordResetTokenExpiry > DateTime.UtcNow, ct);
        if (user is null) return BadRequest(new { error = "Invalid or expired token" });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        await _db.SaveChangesAsync(ct);
        return Ok(BuildResponse(user));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> Me(CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        return user is null ? Unauthorized() : Ok(BuildResponse(user));
    }

    [HttpPut("settings")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> UpdateSettings([FromBody] UpdateSettingsRequest req, CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();

        if (req.DestinationEmails is not null)
        {
            var clean = req.DestinationEmails
                .Select(e => e?.Trim().ToLowerInvariant() ?? "")
                .Where(e => e.Contains('@'))
                .Distinct()
                .ToArray();
            user.DestinationEmailsJson = JsonSerializer.Serialize(clean.Length > 0 ? clean : new[] { user.Email });
        }
        user.DailyDigestEnabled = req.DailyDigestEnabled;
        if (req.Topics is not null) user.TopicsJson = JsonSerializer.Serialize(req.Topics);
        if (req.CustomFeeds is not null)
            user.CustomFeedsJson = JsonSerializer.Serialize(req.CustomFeeds.Where(u => !string.IsNullOrWhiteSpace(u)).ToArray());
        if (!string.IsNullOrWhiteSpace(req.Frequency)) user.Frequency = req.Frequency;
        if (req.MaxItemsPerDigest is int n && n is >= 1 and <= 25) user.MaxItemsPerDigest = n;

        await _db.SaveChangesAsync(ct);
        return Ok(BuildResponse(user));
    }

    [HttpPost("snooze")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> Snooze([FromBody] SnoozeRequest req, CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();
        user.SnoozeUntil = req.Days <= 0 ? null : DateTime.UtcNow.AddDays(req.Days);
        await _db.SaveChangesAsync(ct);
        return Ok(BuildResponse(user));
    }

    [HttpPost("complete-onboarding")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> CompleteOnboarding(CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();
        user.OnboardingComplete = true;
        await _db.SaveChangesAsync(ct);
        return Ok(BuildResponse(user));
    }

    [HttpPost("test-email")]
    [Authorize]
    public async Task<ActionResult> TestEmail(CancellationToken ct)
    {
        var user = await GetCurrentUser(ct);
        if (user is null) return Unauthorized();

        var to = SafeArray(user.DestinationEmailsJson).FirstOrDefault() ?? user.Email;
        try
        {
            await _mailer.SendVerificationCodeAsync(to, "TEST", ct); // reuse verification template — quick & obvious
            return Ok(new { sentTo = to });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private AuthResponse BuildResponse(User u) => new()
    {
        Token = _jwt.CreateToken(u),
        Email = u.Email,
        DestinationEmails = SafeArray(u.DestinationEmailsJson),
        DailyDigestEnabled = u.DailyDigestEnabled,
        EmailVerified = u.EmailVerified,
        Topics = SafeArray(u.TopicsJson),
        CustomFeeds = SafeArray(u.CustomFeedsJson),
        Frequency = u.Frequency,
        MaxItemsPerDigest = u.MaxItemsPerDigest,
        SnoozeUntil = u.SnoozeUntil,
        OnboardingComplete = u.OnboardingComplete
    };

    private static string[] SafeArray(string json)
    {
        try { return JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>(); }
        catch { return Array.Empty<string>(); }
    }

    private async Task<User?> GetCurrentUser(CancellationToken ct)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(idClaim, out var id)) return null;
        return await _db.Users.FindAsync(new object[] { id }, ct);
    }
}
