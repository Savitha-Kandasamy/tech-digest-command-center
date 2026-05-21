namespace TechDigest.Api.Models;

/// <summary>One row per sent digest — for the History tab and audit.</summary>
public class DigestHistory
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public string Subject { get; set; } = "";
    public string PostsJson { get; set; } = "[]";
    public int PostCount { get; set; }
    public string DeliveryChannels { get; set; } = "email";
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
