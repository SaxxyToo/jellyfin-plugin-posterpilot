using System;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Net;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.PosterPilot;

/// <summary>
/// Where images live. Jellyfin uses one address both to show an image in the browser and to
/// save it, but often only Jellyfin can reach PosterPilot. So images get an address on
/// Jellyfin itself: browsers load it through <see cref="ImageController"/>, and Jellyfin's own
/// request for it is sent straight to PosterPilot by <see cref="ImageRedirector"/>.
/// </summary>
public static partial class PosterPilotServer
{
    public const string ClientName = "PosterPilot";

    private const string RemotePath = "/api/hooks/picker-image/";

    /// <summary>The configured address without a trailing slash, or null when unusable.</summary>
    public static string? PickerAddress =>
        Uri.TryCreate(Plugin.Instance?.Configuration.Address?.Trim(), UriKind.Absolute, out var address)
        && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)
            ? address.GetLeftPart(UriPartial.Path).TrimEnd('/')
            : null;

    /// <summary>The address on Jellyfin, as the browser asking for it sees Jellyfin.</summary>
    public static string PublicImageUrl(string remotePath, HttpRequest? request)
    {
        var image = remotePath.StartsWith(RemotePath, StringComparison.Ordinal)
            ? remotePath[RemotePath.Length..]
            : throw new FormatException("Unexpected image path from PosterPilot");

        // Jellyfin ignores this header from proxies it was not told about. It is safe here:
        // the result only goes back to whoever sent the request.
        var forwarded = request?.Headers["X-Forwarded-Proto"].ToString().Split(',')[0].Trim();
        var scheme = forwarded is "http" or "https" ? forwarded : request?.Scheme ?? "http";
        var host = request?.Host.Value;
        return $"{scheme}://{(string.IsNullOrEmpty(host) ? "localhost" : host)}{request?.PathBase}/PosterPilot/Image/{image}";
    }

    /// <summary>PosterPilot's address for one of our image paths, or null for anything else.</summary>
    public static Uri? RemoteImageUrl(string path)
    {
        var match = ImagePath().Match(path);
        return match.Success && PickerAddress is { } address
            ? new Uri(new Uri(address), $"{RemotePath}{match.Groups[1].Value}/{match.Groups[2].Value}")
            : null;
    }

    [GeneratedRegex("/PosterPilot/Image/([0-9]{1,15})/([A-Za-z0-9_-]{43})$", RegexOptions.CultureInvariant)]
    private static partial Regex ImagePath();
}

/// <summary>Sends Jellyfin's own request for a picked image straight to PosterPilot.</summary>
public class ImageRedirector : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method == HttpMethod.Get
            && request.RequestUri is { IsAbsoluteUri: true } uri
            && PosterPilotServer.RemoteImageUrl(uri.AbsolutePath) is { } remote)
        {
            request.RequestUri = remote;
        }

        return base.SendAsync(request, cancellationToken);
    }
}

public class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddTransient<ImageRedirector>();
        serviceCollection.AddHttpClient(NamedClient.Default).AddHttpMessageHandler<ImageRedirector>();
        // Without Jellyfin's own name, so PosterPilot answers with previews.
        serviceCollection.AddHttpClient(PosterPilotServer.ClientName);
    }
}
