using System;

namespace PV.GoogleConsent2Module.Models
{
    /// <summary>
    /// Volba návštěvníka uložená v cookie <c>user_consent</c> a zaznamenaná na serveru jako doklad o souhlasu.
    /// </summary>
    public class ConsentState
    {
        /// <summary>Akce, kterou návštěvník volbu provedl (bannerem, v nastavení nebo odvoláním).</summary>
        public const string ActionAcceptAll = "accept-all";

        /// <summary>Odmítnutí všech volitelných kategorií.</summary>
        public const string ActionRejectAll = "reject-all";

        /// <summary>Vlastní výběr kategorií v nastavení cookies.</summary>
        public const string ActionCustom = "custom";

        /// <summary>Odvolání souhlasu přes API <c>ConsentManager.revokeConsent()</c>.</summary>
        public const string ActionWithdraw = "withdraw";

        /// <summary>Povolené hodnoty <see cref="Action"/>.</summary>
        public static readonly string[] Actions = [ActionAcceptAll, ActionRejectAll, ActionCustom, ActionWithdraw];

        /// <summary>Souhlas s analytickými cookies (analytics_storage).</summary>
        public bool AnalyticsStorage { get; set; }

        /// <summary>Souhlas s reklamními cookies (ad_storage).</summary>
        public bool AdStorage { get; set; }

        /// <summary>Souhlas s odesíláním uživatelských dat pro reklamu (ad_user_data).</summary>
        public bool AdUserData { get; set; }

        /// <summary>Souhlas s personalizací reklam (ad_personalization).</summary>
        public bool AdPersonalization { get; set; }

        /// <summary>Souhlas s personalizačními cookies (personalization_storage).</summary>
        public bool PersonalizationStorage { get; set; }

        /// <summary>Nezbytné funkční úložiště.</summary>
        public bool FunctionalityStorage { get; set; } = true;

        /// <summary>Nezbytné bezpečnostní úložiště.</summary>
        public bool SecurityStorage { get; set; } = true;

        /// <summary>Okamžik volby (UTC). Od něj se počítá platnost souhlasu nebo odmítnutí.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Verze zásad, ke které byl souhlas udělen (ConsentSettings.ConsentRevision).</summary>
        public string ConsentVersion { get; set; } = ConsentSettings.DefaultConsentRevision;

        /// <summary>Náhodný identifikátor souhlasu (GUID) pro dohledání záznamu v evidenci souhlasů.</summary>
        public string? ConsentId { get; set; }

        /// <summary>Akce návštěvníka (<see cref="Actions"/>), jen pro záznam souhlasu.</summary>
        public string? Action { get; set; }

        /// <summary>true, pokud je udělen souhlas aspoň s jednou volitelnou kategorií.</summary>
        public bool HasAnyOptionalConsent()
            => AnalyticsStorage || AdStorage || AdUserData || AdPersonalization || PersonalizationStorage;
    }
}
