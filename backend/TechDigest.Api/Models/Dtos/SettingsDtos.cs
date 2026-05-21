namespace TechDigest.Api.Models;

public class UpdateSettingsRequest
{
    public string[]? DestinationEmails { get; set; }
    public bool DailyDigestEnabled { get; set; } = true;
    public string[]? Topics { get; set; }
    public string[]? CustomFeeds { get; set; }
    public string? Frequency { get; set; }
    public int? MaxItemsPerDigest { get; set; }
}

public class SnoozeRequest
{
    /// <summary>Days to snooze. 0 cancels snooze.</summary>
    public int Days { get; set; }
}
