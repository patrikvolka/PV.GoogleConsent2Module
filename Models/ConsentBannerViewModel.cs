namespace PV.GoogleConsent2Module.Models;

/// <summary>
/// Data pro vykreslení banneru a modálního okna. Texty jsou už vyřešené:
/// vlastní text z nastavení, jinak lokalizovaný výchozí.
/// </summary>
public class ConsentBannerViewModel
{
    public required ConsentSettings Settings { get; init; }

    public required string BannerText { get; init; }
    public required string AcceptButtonText { get; init; }
    public required string RejectButtonText { get; init; }
    public required string SettingsButtonText { get; init; }

    public required string ModalTitle { get; init; }
    public required string EssentialCookiesTitle { get; init; }
    public required string EssentialCookiesDescription { get; init; }
    public required string FunctionalityLabel { get; init; }
    public required string SecurityLabel { get; init; }
    public required string AnalyticsCookiesTitle { get; init; }
    public required string AnalyticsCookiesDescription { get; init; }
    public required string AnalyticsLabel { get; init; }
    public required string AdvertisingCookiesTitle { get; init; }
    public required string AdvertisingCookiesDescription { get; init; }
    public required string AdStorageLabel { get; init; }
    public required string AdUserDataLabel { get; init; }
    public required string AdPersonalizationLabel { get; init; }
    public required string PersonalizationCookiesTitle { get; init; }
    public required string PersonalizationCookiesDescription { get; init; }
    public required string PersonalizationLabel { get; init; }
    public required string SaveSettingsButtonText { get; init; }
    public required string CancelButtonText { get; init; }

    /// <summary>Výsledná URL zásad (s PathBase tenantu), prázdná = odkaz se nezobrazí.</summary>
    public required string PrivacyPolicyUrl { get; init; }
    public required string PrivacyPolicyLinkText { get; init; }

    /// <summary>Služby podle kategorie (analytics, advertising, personalization) pro informování návštěvníka.</summary>
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> ServicesByCategory { get; init; }
    public required string ServicesLabel { get; init; }

    public IReadOnlyList<string> ServicesFor(string category)
        => ServicesByCategory.TryGetValue(category, out var services) ? services : [];

    /// <summary>Identifikace správce (provozovatele webu), prázdná = nezobrazí se.</summary>
    public required string ControllerInfo { get; init; }

    /// <summary>Seznam cookies podle kategorie (essential, analytics, advertising, personalization).</summary>
    public required IReadOnlyDictionary<string, IReadOnlyList<CookieDeclaration>> CookiesByCategory { get; init; }

    /// <summary>Cookies dané kategorie.</summary>
    /// <param name="category">Kategorie z <see cref="CookieDeclaration.Categories"/>.</param>
    /// <returns>Seznam cookies, případně prázdný.</returns>
    public IReadOnlyList<CookieDeclaration> CookiesFor(string category)
        => CookiesByCategory.TryGetValue(category, out var cookies) ? cookies : [];

    /// <summary>Lokalizované texty nastavení cookies (popisky tabulky, správce, stav souhlasu), klíč = anglický text.</summary>
    public required Func<string, string> Text { get; init; }
}
