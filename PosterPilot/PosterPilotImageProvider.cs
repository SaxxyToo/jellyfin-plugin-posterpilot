using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Providers;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.Plugin.PosterPilot;

public class PosterPilotImageProvider(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContext)
    : IRemoteImageProvider, IHasOrder
{
    private sealed record PickerImage(
        string Path, string Type, string Label, string? Language, int? Width, int? Height);

    private sealed record PickerResponse(PickerImage[] Images);

    public string Name => "PosterPilot";

    /// <summary>Lists these images before those of other sources.</summary>
    public int Order => -10;

    public bool Supports(BaseItem item) => item is Movie or Series or Season or Episode;

    public IEnumerable<ImageType> GetSupportedImages(BaseItem item) =>
        item is Movie or Series ? [ImageType.Primary, ImageType.Backdrop] : [ImageType.Primary];

    public async Task<IEnumerable<RemoteImageInfo>> GetImages(BaseItem item, CancellationToken cancellationToken)
    {
        // Only for somebody looking at the image picker. A library scan with this source ticked
        // would otherwise make PosterPilot search every title, for images it then never gets.
        var request = httpContext.HttpContext?.Request;
        if (request?.Path.Value?.EndsWith("/RemoteImages", StringComparison.OrdinalIgnoreCase) != true)
        {
            return [];
        }

        if (PosterPilotServer.PickerAddress is not { } address || RequestPath(item) is not { } path)
        {
            return [];
        }

        var client = httpClientFactory.CreateClient(PosterPilotServer.ClientName);
        var response = await client
            .GetFromJsonAsync<PickerResponse>($"{address}/{path}", cancellationToken)
            .ConfigureAwait(false);
        var images = response?.Images ?? [];
        return images.Select((image, index) => new RemoteImageInfo
        {
            // Shown under the image, so it says who made it. Jellyfin's page treats it as HTML.
            ProviderName = string.Concat(image.Label.Where(character => !"<>&\"'".Contains(character))),
            Url = PosterPilotServer.PublicImageUrl(image.Path, request),
            Type = image.Type == "Backdrop" ? ImageType.Backdrop : ImageType.Primary,
            Language = image.Language,
            Width = image.Width,
            Height = image.Height,
            // Never displayed without a rating; only keeps PosterPilot's order.
            VoteCount = images.Length - index
        }).ToList();
    }

    /// <summary>
    /// Only library scans download through here; an image somebody picks is fetched by its
    /// address. Refusing keeps scans from choosing artwork by themselves.
    /// </summary>
    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

    private static string? RequestPath(BaseItem item)
    {
        static string Id(Guid id) => id.ToString("N", CultureInfo.InvariantCulture);
        return item switch
        {
            Movie or Series => Id(item.Id),
            Season { IndexNumber: { } season } entry => $"{Id(entry.SeriesId)}?season={season}",
            Episode { ParentIndexNumber: { } season, IndexNumber: { } number } entry =>
                $"{Id(entry.SeriesId)}?season={season}&episode={number}",
            _ => null
        };
    }
}
