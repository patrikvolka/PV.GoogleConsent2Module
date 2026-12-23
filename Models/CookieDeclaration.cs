namespace PV.GoogleConsent2Module.Models;

/// <summary>
/// Jedna cookie (nebo skupina se společným vzorem názvu) v seznamu, který se návštěvníkovi zobrazí
/// v nastavení cookies: název, správce/třetí strana, účel, doba expirace a kategorie souhlasu.
/// Plní se v administraci, výchozí návrh nabízí <see cref="Services.CookieCatalog"/>.
/// </summary>
public class CookieDeclaration
{
    /// <summary>Kategorie nezbytných cookies (bez souhlasu).</summary>
    public const string CategoryEssential = "essential";

    /// <summary>Povolené kategorie: nezbytné a kategorie souhlasu z <see cref="ThirdPartyService.Categories"/>.</summary>
    public static readonly string[] Categories =
        [CategoryEssential, ThirdPartyService.CategoryAnalytics, ThirdPartyService.CategoryAdvertising, ThirdPartyService.CategoryPersonalization];

    /// <summary>Název cookie, smí obsahovat „*“ pro skupinu (např. <c>_ga_*</c>).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kdo cookie nastavuje a data zpracovává: provozovatel webu nebo třetí strana (např. Google Ireland Limited).</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>essential | analytics | advertising | personalization.</summary>
    public string Category { get; set; } = CategoryEssential;

    /// <summary>Účel cookie srozumitelně pro návštěvníka.</summary>
    public string Purpose { get; set; } = string.Empty;

    /// <summary>Doba expirace jako text (např. „2 roky“, „relace“).</summary>
    public string Expiry { get; set; } = string.Empty;
}
