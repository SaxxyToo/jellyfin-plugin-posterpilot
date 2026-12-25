using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.PosterPilot;

/// <summary>
/// Shows previews in Jellyfin's image picker. Anonymous because the browser loads images
/// without a login; each address carries a signature that PosterPilot checks.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("PosterPilot/Image")]
public class ImageController(IHttpClientFactory httpClientFactory) : ControllerBase
{
    [HttpGet("{id}/{signature}")]
    public async Task<IActionResult> GetImage(string id, string signature, CancellationToken cancellationToken)
    {
        if (PosterPilotServer.RemoteImageUrl($"/PosterPilot/Image/{id}/{signature}") is not { } remote)
        {
            return NotFound();
        }

        try
        {
            using var response = await httpClientFactory.CreateClient(PosterPilotServer.ClientName)
                .GetAsync(remote, cancellationToken).ConfigureAwait(false);
            var type = response.Content.Headers.ContentType?.MediaType;
            if (!response.IsSuccessStatusCode || type?.StartsWith("image/", System.StringComparison.Ordinal) != true)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = "private, max-age=86400";
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            return File(await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false), type);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502);
        }
    }
}
