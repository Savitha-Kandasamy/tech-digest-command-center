using System.ComponentModel.DataAnnotations;

namespace TechDigest.Api.Models;

// ---- Auth request DTOs ----

public class RegisterRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6)] public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class VerifyEmailRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Code { get; set; } = "";
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
}

public class ResetPasswordRequest
{
    [Required] public string Token { get; set; } = "";
    [Required, MinLength(6)] public string NewPassword { get; set; } = "";
}

// ---- Auth response ----

public class AuthResponse
{
    public required string Token { get; set; }
    public required string Email { get; set; }
    public string[] DestinationEmails { get; set; } = Array.Empty<string>();
    public bool DailyDigestEnabled { get; set; }
    public bool EmailVerified { get; set; }
    public string[] Topics { get; set; } = Array.Empty<string>();
    public string[] CustomFeeds { get; set; } = Array.Empty<string>();
    public string Frequency { get; set; } = "Daily";
    public int MaxItemsPerDigest { get; set; } = 5;
    public DateTime? SnoozeUntil { get; set; }
    public bool OnboardingComplete { get; set; }
}
