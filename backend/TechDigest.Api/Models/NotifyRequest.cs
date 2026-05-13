using System.ComponentModel.DataAnnotations;

namespace TechDigest.Api.Models;

public class NotifyRequest
{
    [EmailAddress]
    public string? Email { get; set; }

    public string? WhatsAppNumber { get; set; }

    public int MaxItems { get; set; } = 5;
}

public class NotifyResponse
{
    public required string MessageId { get; set; }
    public required BlogPost LatestPost { get; set; }
    public int ItemCount { get; set; }
}
