using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.Middleware;

/// <summary>
/// Pokud je zapnuté ConsentSettings.ProvideTrackingConsent, nastaví pro požadavek ITrackingConsentFeature
/// podle reklamního souhlasu návštěvníka. Feature poskytnutou jinou komponentou (např. UseCookiePolicy)
/// nepřepisuje.
/// </summary>
public sealed class TrackingConsentMiddleware
{
    private readonly RequestDelegate _next;

    public TrackingConsentMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IConsentService consentService)
    {
        if (context.Features.Get<ITrackingConsentFeature>() == null)
        {
            var settings = await consentService.GetConsentSettingsAsync();
            if (settings.EnableConsentMode && settings.ProvideTrackingConsent)
            {
                var consent = await consentService.GetCurrentConsentStateAsync();
                context.Features.Set<ITrackingConsentFeature>(new TrackingConsentFeature(consent.AdStorage));
            }
        }

        await _next(context);
    }
}
