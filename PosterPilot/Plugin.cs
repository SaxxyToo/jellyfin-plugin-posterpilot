using System;
using System.Collections.Generic;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.PosterPilot;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>The picker address from PosterPilot, including its secret part.</summary>
    public string Address { get; set; } = string.Empty;
}

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths paths, IXmlSerializer serializer)
        : base(paths, serializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "PosterPilot";

    public override string Description => "MediUX and ThePosterDB artwork in Jellyfin's image search.";

    public override Guid Id => Guid.Parse("6f3c1b52-0c3e-4a57-9d0b-2f1a7be0c9d4");

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = $"{GetType().Namespace}.configPage.html"
        };
    }
}
