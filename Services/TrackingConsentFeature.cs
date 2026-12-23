using Microsoft.AspNetCore.Http.Features;

namespace PV.GoogleConsent2Module.Services;

/// <summary>
/// ITrackingConsentFeature odvozený ze souhlasu v cookie user_consent.
/// CanTrack = návštěvník udělil reklamní souhlas (ad_storage) k aktuální verzi zásad.
/// Respektuje ho např. FacebookPixelFilter z OrchardCore.Facebook (pixel vloží jen při CanTrack).
/// Souhlas spravuje consent-manager.js, proto GrantConsent/WithdrawConsent nic nedělají.
/// </summary>
public sealed class TrackingConsentFeature : ITrackingConsentFeature
{
    private readonly bool _canTrack;

    public TrackingConsentFeature(bool canTrack)
    {
        _canTrack = canTrack;
    }

    public bool IsConsentNeeded => true;

    public bool HasConsent => _canTrack;

    public bool CanTrack => _canTrack;

    public void GrantConsent()
    {
    }

    public void WithdrawConsent()
    {
    }

    public string CreateConsentCookie() => string.Empty;
}
