using System.Globalization;
using System.Text.Json;
using PV.GoogleConsent2Module.Models;

namespace PV.GoogleConsent2Module.Services;

/// <summary>
/// Vybere texty lišty a seznamu cookies pro jazyk stránky (<see cref="ConsentSettings.Translations"/>).
/// Ve výchozím jazyce webu (a na jednojazyčném webu) vrací nastavení beze změny.
/// </summary>
public static class ConsentTextLocalizer
{
    /// <summary>
    /// Nastavení s texty pro danou kulturu. V jiném než výchozím jazyce se texty lišty a tlačítek berou
    /// z překladu, prázdné = lokalizované výchozí texty modulu (text výchozího jazyka se nepoužije). Odkaz na
    /// zásady, správce a údaje cookies se bez překladu převezmou z hlavního nastavení.
    /// </summary>
    /// <param name="settings">Uložené nastavení (nemění se).</param>
    /// <param name="culture">Kultura stránky (CurrentUICulture).</param>
    /// <param name="defaultCulture">Výchozí kultura webu; prázdná = bere se jako shodná s kulturou stránky.</param>
    /// <param name="suggestionsInDefault">
    /// Návrh seznamu cookies (<see cref="ICookieCatalog"/>) v textech výchozího jazyka. Údaj cookie bez překladu,
    /// který se shoduje s návrhem (administrátor ho po „Doplnit navržené cookies“ neměnil), se nahradí stejným
    /// údajem návrhu v jazyce stránky (<paramref name="suggestionsInCulture"/>). Bez návrhů se tento krok vynechá.
    /// </param>
    /// <param name="suggestionsInCulture">Návrh seznamu cookies v jazyce stránky.</param>
    /// <returns>Původní instance, nebo kopie s texty v daném jazyce.</returns>
    public static ConsentSettings Localize(
        ConsentSettings settings,
        string culture,
        string? defaultCulture,
        IEnumerable<CookieDeclaration>? suggestionsInDefault = null,
        IEnumerable<CookieDeclaration>? suggestionsInCulture = null)
    {
        if (string.IsNullOrEmpty(defaultCulture) || string.Equals(culture, defaultCulture, StringComparison.OrdinalIgnoreCase))
        {
            return settings;
        }

        var translation = Find(settings.Translations, culture);
        var result = JsonSerializer.Deserialize<ConsentSettings>(JsonSerializer.SerializeToUtf8Bytes(settings)) ?? new ConsentSettings();

        result.BannerText = translation?.BannerText ?? string.Empty;
        result.AcceptButtonText = translation?.AcceptButtonText ?? string.Empty;
        result.RejectButtonText = translation?.RejectButtonText ?? string.Empty;
        result.SettingsButtonText = translation?.SettingsButtonText ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(translation?.PrivacyPolicyUrl))
        {
            result.PrivacyPolicyUrl = translation.PrivacyPolicyUrl;
        }

        if (!string.IsNullOrWhiteSpace(translation?.ControllerInfo))
        {
            result.ControllerInfo = translation.ControllerInfo;
        }

        var defaultTexts = ByName(suggestionsInDefault);
        var cultureTexts = ByName(suggestionsInCulture);

        foreach (var cookie in result.CookieDeclarations ?? [])
        {
            var text = translation?.Cookies?.FirstOrDefault(c => c.Name == cookie.Name);
            defaultTexts.TryGetValue(cookie.Name, out var suggested);
            cultureTexts.TryGetValue(cookie.Name, out var suggestedInCulture);

            cookie.Provider = Prefer(text?.Provider, FromSuggestion(cookie.Provider, suggested?.Provider, suggestedInCulture?.Provider));
            cookie.Purpose = Prefer(text?.Purpose, FromSuggestion(cookie.Purpose, suggested?.Purpose, suggestedInCulture?.Purpose));
            cookie.Expiry = Prefer(text?.Expiry, FromSuggestion(cookie.Expiry, suggested?.Expiry, suggestedInCulture?.Expiry));
        }

        return result;
    }

    /// <summary>Návrh podle názvu cookie (první výskyt).</summary>
    private static Dictionary<string, CookieDeclaration> ByName(IEnumerable<CookieDeclaration>? suggestions)
        => (suggestions ?? [])
            .Where(c => !string.IsNullOrEmpty(c.Name))
            .DistinctBy(c => c.Name, StringComparer.Ordinal)
            .ToDictionary(c => c.Name, StringComparer.Ordinal);

    /// <summary>
    /// Uložený údaj, který se shoduje s návrhem ve výchozím jazyce, nahradí návrhem v jazyce stránky;
    /// vlastní (změněný) údaj nechá beze změny.
    /// </summary>
    private static string FromSuggestion(string stored, string? suggested, string? suggestedInCulture)
        => !string.IsNullOrWhiteSpace(stored)
            && !string.IsNullOrWhiteSpace(suggestedInCulture)
            && string.Equals(stored.Trim(), suggested?.Trim(), StringComparison.Ordinal)
                ? suggestedInCulture
                : stored;

    /// <summary>Překlad pro kulturu: přesná shoda, jinak stejný jazyk (en-GB → en-US).</summary>
    /// <param name="translations">Uložené překlady.</param>
    /// <param name="culture">Hledaná kultura.</param>
    /// <returns>Překlad, nebo <c>null</c>.</returns>
    public static ConsentTextTranslation? Find(IEnumerable<ConsentTextTranslation>? translations, string culture)
    {
        var list = translations?.ToList() ?? [];
        var exact = list.FirstOrDefault(t => string.Equals(t.Culture, culture, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
        {
            return exact;
        }

        var language = Language(culture);
        return language == null ? null : list.FirstOrDefault(t => Language(t.Culture) == language);
    }

    private static string? Language(string? culture)
    {
        try
        {
            return string.IsNullOrEmpty(culture) ? null : CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static string Prefer(string? translated, string original)
        => string.IsNullOrWhiteSpace(translated) ? original : translated;
}
