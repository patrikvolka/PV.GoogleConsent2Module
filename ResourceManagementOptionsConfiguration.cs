using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace PV.GoogleConsent2Module;

/// <summary>
/// Statické soubory banneru. ConsentBannerInjectionFilter je registruje na každé front-end stránce.
/// </summary>
public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    public const string ScriptName = "PV-ConsentManager";
    public const string StyleName = "PV-ConsentBanner";

    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest.DefineScript(ScriptName)
            .SetUrl("~/PV.GoogleConsent2Module/js/consent-manager.js")
            .SetVersion("3.0.1");

        _manifest.DefineStyle(StyleName)
            .SetUrl("~/PV.GoogleConsent2Module/css/consent-banner.css")
            .SetVersion("3.0.1");
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
