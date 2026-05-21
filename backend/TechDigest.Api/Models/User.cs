using System.ComponentModel.DataAnnotations;

namespace TechDigest.Api.Models;

/// <summary>
/// A registered account. Each user has independent destinations, topics,
/// custom feeds, schedule, and ranking history.
/// </summary>
public class User
{
    public int Id { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    // Delivery
    public string DestinationEmailsJson { get; set; } = "[]";
    public bool DailyDigestEnabled { get; set; } = true;

    // Verification & password reset
    public bool EmailVerified { get; set; }
    public string? EmailVerificationCode { get; set; }
    public DateTime? EmailVerificationCodeExpiry { get; set; }
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetTokenExpiry { get; set; }

    // Content preferences
    public string TopicsJson { get; set; } = "[\"dotnet\",\"ai\",\"cloud\",\"devtools\",\"startups\",\"general\"]";
    public string CustomFeedsJson { get; set; } = "[]";
    public string Frequency { get; set; } = "Daily";
    public int MaxItemsPerDigest { get; set; } = 5;

    // Behaviour
    public DateTime? SnoozeUntil { get; set; }
    public bool OnboardingComplete { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
