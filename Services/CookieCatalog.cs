using System.Globalization;
using Microsoft.Extensions.Localization;
using OrchardCore.Environment.Shell;
using PV.GoogleConsent2Module.Models;

namespace PV.GoogleConsent2Module.Services;

/// <summary>
/// Navrhuje seznam cookies podle služeb zapnutých v modulu (Google tag, Meta Pixel, Clarity, Sklik,
/// vlastní služby) a nezbytných cookies webu. Návrh se v administraci přidá do seznamu cookies,
/// administrátor ho musí zkontrolovat: údaje poskytovatelů se mění a u některých cookies
/// (Sklik, vlastní služby) dobu expirace ani účel modul nezná.
/// </summary>
public interface ICookieCatalog
{
    /// <summary>Navržené položky seznamu cookies pro aktuální nastavení modulu.</summary>
    /// <returns>Položky seřazené podle kategorie, bez duplicitních názvů.</returns>
    Task<IReadOnlyList<CookieDeclaration>> GetSuggestionsAsync();

    /// <summary>Navržené položky s texty v zadaném jazyce (pro rozpoznání a překlad nezměněných textů návrhu).</summary>
    /// <param name="culture">Jazyk textů návrhu.</param>
    /// <returns>Položky seřazené podle kategorie, bez duplicitních názvů.</returns>
    Task<IReadOnlyList<CookieDeclaration>> GetSuggestionsAsync(CultureInfo culture);

    /// <summary>
    /// Názvy navržených cookies, které v uloženém seznamu chybí (pro upozornění v administraci).
    /// </summary>
    Task<IReadOnlyList<string>> GetMissingAsync();
}

/// <inheritdoc cref="ICookieCatalog"/>
public class CookieCatalog : ICookieCatalog
{
    private const string MetaPixelFeatureId = "OrchardCore.Facebook.Pixel";

    private readonly IConsentService _consentService;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IStringLocalizer S;

    /// <summary>Vytvoří katalog.</summary>
    public CookieCatalog(
        IConsentService consentService,
        IShellFeaturesManager shellFeaturesManager,
        IStringLocalizer<CookieCatalog> localizer)
    {
        _consentService = consentService;
        _shellFeaturesManager = shellFeaturesManager;
        S = localizer;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<CookieDeclaration>> GetSuggestionsAsync()
    {
        var settings = await _consentService.GetConsentSettingsAsync();
        var operatorName = S["Website operator"].Value;
        var google = "Google Ireland Limited";
        var list = new List<CookieDeclaration>
        {
            Item(ConsentService.ConsentCookieName, operatorName, CookieDeclaration.CategoryEssential,
                S["Stores your cookie choice, its date and the consent ID so that we do not ask again and can prove the consent."],
                S["{0} months, after rejection {1} months", settings.ConsentValidityMonths, settings.RejectionValidityMonths]),
            Item("orchantiforgery_*", operatorName, CookieDeclaration.CategoryEssential,
                S["Protects forms on the website against forged requests (CSRF)."], S["Session"]),
            Item("orchauth_*", operatorName, CookieDeclaration.CategoryEssential,
                S["Keeps a logged-in user signed in (only after logging in)."], S["Session"]),
        };

        var tagId = await _consentService.GetEffectiveGoogleTagIdAsync();
        var isGtm = tagId.StartsWith("GTM-", StringComparison.OrdinalIgnoreCase);
        if (tagId.StartsWith("G-", StringComparison.OrdinalIgnoreCase) || isGtm)
        {
            list.Add(Item("_ga", google, ThirdPartyService.CategoryAnalytics,
                S["Distinguishes visitors for Google Analytics traffic statistics."], S["2 years"]));
            list.Add(Item("_ga_*", google, ThirdPartyService.CategoryAnalytics,
                S["Keeps the session state for Google Analytics."], S["2 years"]));
        }

        if (tagId.StartsWith("AW-", StringComparison.OrdinalIgnoreCase) || isGtm)
        {
            list.Add(Item("_gcl_*", google, ThirdPartyService.CategoryAdvertising,
                S["Stores information about an ad click for Google Ads conversion measurement."], S["90 days"]));
        }

        if (settings.ProvideTrackingConsent)
        {
            var features = await _shellFeaturesManager.GetEnabledFeaturesAsync();
            if (features.Any(f => f.Id == MetaPixelFeatureId))
            {
                const string meta = "Meta Platforms Ireland Limited";
                list.Add(Item("_fbp", meta, ThirdPartyService.CategoryAdvertising,
                    S["Identifies the browser for ad delivery and conversion measurement on Facebook and Instagram."], S["90 days"]));
                list.Add(Item("_fbc", meta, ThirdPartyService.CategoryAdvertising,
                    S["Stores the last click on a Facebook or Instagram ad."], S["90 days"]));
            }
        }

        foreach (var service in (settings.ThirdPartyServices ?? []).Where(s => s.Enabled))
        {
            switch (service.Type)
            {
                case ThirdPartyService.TypeClarity:
                    list.Add(Item("_clck", "Microsoft Corporation", ThirdPartyService.CategoryAnalytics,
                        S["Stores the Microsoft Clarity user ID and preferences."], S["1 year"]));
                    list.Add(Item("_clsk", "Microsoft Corporation", ThirdPartyService.CategoryAnalytics,
                        S["Connects page views into one Microsoft Clarity session recording."], S["1 day"]));
                    break;

                case ThirdPartyService.TypeSklik:
                    // Dobu expirace Seznam.cz v nápovědě Skliku neuvádí, administrátor ji doplní podle skutečnosti.
                    list.Add(Item("sid", "Seznam.cz, a.s.", ThirdPartyService.CategoryAdvertising,
                        S["Identifies the visit for Sklik ad conversion measurement."], string.Empty));
                    list.Add(Item("udid", "Seznam.cz, a.s.", ThirdPartyService.CategoryAdvertising,
                        S["Identifies the browser for Sklik ad conversion measurement."], string.Empty));
                    break;

                default:
                    foreach (var cookie in ThirdPartyScriptBuilder.ParseCookies(service.Cookies))
                    {
                        list.Add(Item(cookie, service.Name, service.Category, string.Empty, string.Empty));
                    }
                    break;
            }
        }

        return list
            .DistinctBy(c => c.Name, StringComparer.Ordinal)
            .OrderBy(c => Array.IndexOf(CookieDeclaration.Categories, c.Category))
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<CookieDeclaration>> GetSuggestionsAsync(CultureInfo culture)
    {
        // Lokalizér čte CurrentUICulture při každém dotazu; změna platí jen uvnitř této metody.
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = culture;
        try
        {
            return await GetSuggestionsAsync();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> GetMissingAsync()
    {
        var settings = await _consentService.GetConsentSettingsAsync();
        var declared = (settings.CookieDeclarations ?? []).Select(c => c.Name).ToHashSet(StringComparer.Ordinal);
        return (await GetSuggestionsAsync()).Select(c => c.Name).Where(n => !declared.Contains(n)).ToList();
    }

    private static CookieDeclaration Item(string name, string provider, string category, string purpose, string expiry)
        => new() { Name = name, Provider = provider, Category = category, Purpose = purpose, Expiry = expiry };
}
