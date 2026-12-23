namespace PV.GoogleConsent2Module.Models;

/// <summary>
/// Služba třetí strany (Microsoft Clarity, Seznam Sklik, vlastní skript), kterou modul načte
/// až po souhlasu s její kategorií. Její název se zobrazí návštěvníkovi v nastavení cookies.
/// </summary>
public class ThirdPartyService
{
    public const string TypeClarity = "clarity";
    public const string TypeSklik = "sklik";
    public const string TypeCustom = "custom";

    public const string CategoryAnalytics = "analytics";
    public const string CategoryAdvertising = "advertising";
    public const string CategoryPersonalization = "personalization";

    public static readonly string[] Types = [TypeClarity, TypeSklik, TypeCustom];
    public static readonly string[] Categories = [CategoryAnalytics, CategoryAdvertising, CategoryPersonalization];

    public bool Enabled { get; set; } = true;

    /// <summary>clarity | sklik | custom</summary>
    public string Type { get; set; } = TypeCustom;

    /// <summary>Název služby zobrazený návštěvníkům.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>analytics | advertising | personalization (u předvoleb je pevně daná).</summary>
    public string Category { get; set; } = CategoryAnalytics;

    /// <summary>Clarity Project ID nebo SEM ID Skliku.</summary>
    public string ProviderId { get; set; } = string.Empty;

    /// <summary>HTML/JS kód vlastní služby (jen u typu custom).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Názvy cookies služby oddělené čárkou, smí končit „*“. Po odvolání souhlasu se smažou.</summary>
    public string Cookies { get; set; } = string.Empty;
}
