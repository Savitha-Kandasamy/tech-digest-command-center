using Microsoft.AspNetCore.Mvc;
using TechDigest.Api.Models;
using TechDigest.Api.Services;

namespace TechDigest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotifyController : ControllerBase
{
    private readonly IRssFeedService _rss;
    private readonly ICourierService _courier;
    private readonly ILogger<NotifyController> _logger;

    public NotifyController(IRssFeedService rss, ICourierService courier, ILogger<NotifyController> logger)
    {
        _rss = rss;
        _courier = courier;
        _logger = logger;
    }

    [HttpGet("feed")]
    public async Task<ActionResult<IReadOnlyList<BlogPost>>> Feed(
        [FromQuery] int maxItems = 5,
        CancellationToken ct = default)
    {
        var posts = await _rss.FetchLatestAsync(maxItems, ct);
        return Ok(posts);
    }

    [HttpPost]
    public async Task<ActionResult<NotifyResponse>> Blast(
        [FromBody] NotifyRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.WhatsAppNumber))
            return BadRequest(new { error = "Provide at least one destination: Email or WhatsAppNumber." });

        var posts = await _rss.FetchLatestAsync(request.MaxItems, ct);
        if (posts.Count == 0)
            return StatusCode(503, new { error = "No posts were retrieved from any configured RSS feed." });

        try
        {
            var messageId = await _courier.SendDigestAsync(posts, request.Email, request.WhatsAppNumber, ct);
            _logger.LogInformation("Dispatched digest {MessageId} with {Count} posts", messageId, posts.Count);

            return Ok(new NotifyResponse
            {
                MessageId = messageId,
                LatestPost = posts[0],
                ItemCount = posts.Count
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Courier dispatch failed");
            return StatusCode(502, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected dispatch failure");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
