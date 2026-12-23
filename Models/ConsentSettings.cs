namespace PV.GoogleConsent2Module.Models
{
    /// <summary>
    /// Nastavení modulu uložené v site settings pod klíčem "ConsentSettings".
    /// Analytické, reklamní a personalizační úložiště je vždy výchozí "denied" (udělit ho lze jen volbou návštěvníka).
    /// </summary>
    public class ConsentSettings
    {
        public const string DefaultConsentRevision = "1.0";

        /// <summary>Výchozí platnost uděleného souhlasu v měsících (doporučení ÚOOÚ: 12 měsíců).</summary>
        public const int DefaultConsentValidityMonths = 12;

        /// <summary>Nejdelší povolená platnost uděleného souhlasu v měsících.</summary>
        public const int MaxConsentValidityMonths = 12;

        /// <summary>Výchozí doba, po kterou se po odmítnutí lišta znovu nezobrazí (ÚOOÚ: nejméně 6 měsíců).</summary>
        public const int DefaultRejectionValidityMonths = 6;

        /// <summary>Nejkratší povolená platnost odmítnutí v měsících.</summary>
        public const int MinRejectionValidityMonths = 6;

        /// <summary>Nejdelší povolená platnost odmítnutí v měsících.</summary>
        public const int MaxRejectionValidityMonths = 24;

        /// <summary>Výchozí doba uchování záznamů o souhlasu v měsících.</summary>
        public const int DefaultRecordRetentionMonths = 36;

        /// <summary>
        /// Platnost uděleného souhlasu (aspoň jedna volitelná kategorie) v měsících, 1–12.
        /// Po jejím uplynutí se návštěvníkovi znovu zobrazí lišta.
        /// </summary>
        public int ConsentValidityMonths { get; set; } = DefaultConsentValidityMonths;

        /// <summary>
        /// Platnost odmítnutí (všechny volitelné kategorie zamítnuty) v měsících, 6–24.
        /// Do té doby se lišta znovu nezobrazí, pokud se nezmění verze zásad nebo seznam služeb.
        /// </summary>
        public int RejectionValidityMonths { get; set; } = DefaultRejectionValidityMonths;

        /// <summary>Ukládat záznamy o volbách návštěvníků do databáze (doklad o souhlasu).</summary>
        public bool RecordConsents { get; set; } = true;

        /// <summary>Doba uchování záznamů o souhlasu v měsících (12–120), starší záznamy se denně mažou.</summary>
        public int RecordRetentionMonths { get; set; } = DefaultRecordRetentionMonths;

        /// <summary>
        /// Identifikace správce (provozovatele webu) zobrazená v nastavení cookies, např. „Jan Novák, IČO 123, info@example.cz“.
        /// </summary>
        public string ControllerInfo { get; set; } = string.Empty;

        /// <summary>Seznam cookies zobrazený návštěvníkům (název, správce, účel, expirace, kategorie).</summary>
        public List<CookieDeclaration> CookieDeclarations { get; set; } = [];

        /// <summary>Zapne banner a Consent Mode na webu.</summary>
        public bool EnableConsentMode { get; set; } = true;

        /// <summary>ID Google tagu (G-, AW-, GTM-); prázdné = ContainerID z OrchardCore.Google.</summary>
        public string GoogleTagId { get; set; } = string.Empty;

        /// <summary>Hodnota wait_for_update ve výchozím stavu Consent Mode (ms).</summary>
        public int WaitForUpdateTimeout { get; set; } = 500;

        /// <summary>Výchozí stav nezbytného funkčního úložiště.</summary>
        public bool FunctionalityStorageDefault { get; set; } = true;

        /// <summary>Výchozí stav nezbytného bezpečnostního úložiště.</summary>
        public bool SecurityStorageDefault { get; set; } = true;

        /// <summary>Vlastní text banneru (HTML), prázdný = lokalizovaný výchozí.</summary>
        public string BannerText { get; set; } = string.Empty;

        /// <summary>Vlastní text tlačítka „Přijmout vše“.</summary>
        public string AcceptButtonText { get; set; } = string.Empty;

        /// <summary>Vlastní text tlačítka „Odmítnout vše“.</summary>
        public string RejectButtonText { get; set; } = string.Empty;

        /// <summary>Vlastní text tlačítka „Nastavení“.</summary>
        public string SettingsButtonText { get; set; } = string.Empty;

        /// <summary>Umístění banneru: bottom | top.</summary>
        public string BannerPosition { get; set; } = "bottom";

        /// <summary>Zobrazit podrobné nastavení (modální okno s kategoriemi).</summary>
        public bool ShowDetailsModal { get; set; } = true;

        /// <summary>
        /// Zobrazí plovoucí tlačítko v rohu obrazovky pro opětovné otevření nastavení souhlasu.
        /// </summary>
        public bool ShowFloatingButton { get; set; } = true;

        /// <summary>Umístění plovoucího tlačítka: bottom-left | bottom-right.</summary>
        public string FloatingButtonPosition { get; set; } = "bottom-left";

        /// <summary>
        /// Verze zásad cookies. Po její změně se dříve udělené souhlasy přestanou uplatňovat
        /// a návštěvníkům se znovu zobrazí banner.
        /// </summary>
        public string ConsentRevision { get; set; } = DefaultConsentRevision;

        /// <summary>
        /// Odkaz na zásady zpracování osobních údajů / cookies (absolutní http(s) URL nebo cesta začínající "/").
        /// </summary>
        public string PrivacyPolicyUrl { get; set; } = string.Empty;

        /// <summary>
        /// Poskytne ASP.NET Core ITrackingConsentFeature podle reklamního souhlasu (ad_storage).
        /// Funkce OrchardCore, které ho respektují (např. Meta Pixel z OrchardCore.Facebook), se pak
        /// vloží jen s reklamním souhlasem. Ve výchozím stavu vypnuto, protože ovlivňuje i jiné moduly.
        /// </summary>
        public bool ProvideTrackingConsent { get; set; } = false;

        /// <summary>
        /// Služby třetích stran (Clarity, Sklik, vlastní skripty) načítané až po souhlasu s jejich kategorií.
        /// </summary>
        public List<ThirdPartyService> ThirdPartyServices { get; set; } = [];

        /// <summary>
        /// Texty lišty a seznamu cookies pro další jazyky webu. Hlavní texty platí pro výchozí jazyk webu
        /// (výchozí kultura v nastavení lokalizace). Vybírá je <see cref="Services.ConsentTextLocalizer"/>.
        /// </summary>
        public List<ConsentTextTranslation> Translations { get; set; } = [];
    }
}
