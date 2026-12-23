namespace PV.GoogleConsent2Module.Models;

/// <summary>
/// Texty lišty a nastavení cookies pro jeden další jazyk webu (jiný než výchozí). Hlavní texty v
/// <see cref="ConsentSettings"/> platí pro výchozí jazyk webu. Na stránce v tomto jazyce se použijí texty odsud;
/// prázdný text lišty nebo tlačítka = lokalizovaný výchozí text modulu (ne text výchozího jazyka), prázdný odkaz
/// na zásady, správce a údaje cookies = hodnota z hlavního nastavení.
/// </summary>
public class ConsentTextTranslation
{
    /// <summary>Kultura, např. „en-US“.</summary>
    public string Culture { get; set; } = string.Empty;

    /// <summary>Text lišty (HTML), prázdný = lokalizovaný výchozí.</summary>
    public string BannerText { get; set; } = string.Empty;

    /// <summary>Text tlačítka „Přijmout vše“, prázdný = lokalizovaný výchozí.</summary>
    public string AcceptButtonText { get; set; } = string.Empty;

    /// <summary>Text tlačítka „Odmítnout vše“, prázdný = lokalizovaný výchozí.</summary>
    public string RejectButtonText { get; set; } = string.Empty;

    /// <summary>Text tlačítka „Nastavení“, prázdný = lokalizovaný výchozí.</summary>
    public string SettingsButtonText { get; set; } = string.Empty;

    /// <summary>Odkaz na zásady v tomto jazyce (http(s) nebo cesta „/…“), prázdný = odkaz z hlavního nastavení.</summary>
    public string PrivacyPolicyUrl { get; set; } = string.Empty;

    /// <summary>Identifikace správce v tomto jazyce, prázdná = z hlavního nastavení.</summary>
    public string ControllerInfo { get; set; } = string.Empty;

    /// <summary>Překlady údajů cookies podle názvu (kategorie a název se nepřekládají).</summary>
    public List<CookieTextTranslation> Cookies { get; set; } = [];
}

/// <summary>Překlad údajů jedné cookie ze seznamu <see cref="ConsentSettings.CookieDeclarations"/>.</summary>
public class CookieTextTranslation
{
    /// <summary>Název cookie – shoduje se s <see cref="CookieDeclaration.Name"/>.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kdo cookie nastavuje, prázdné = z hlavního seznamu.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Účel, prázdný = z hlavního seznamu.</summary>
    public string Purpose { get; set; } = string.Empty;

    /// <summary>Expirace, prázdná = z hlavního seznamu.</summary>
    public string Expiry { get; set; } = string.Empty;
}
