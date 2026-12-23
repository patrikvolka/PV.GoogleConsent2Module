using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using PV.GoogleConsent2Module.Models;
using System.Reflection;

namespace PV.GoogleConsent2Module.Services
{
    public interface IConsentLocalizationService
    {
        string GetBannerText(ConsentSettings settings);
        string GetAcceptButtonText(ConsentSettings settings);
        string GetRejectButtonText(ConsentSettings settings);
        string GetSettingsButtonText(ConsentSettings settings);
        
        // Modal texts
        string GetModalTitle();
        string GetEssentialCookiesTitle();
        string GetEssentialCookiesDescription();
        string GetFunctionalityLabel();
        string GetSecurityLabel();
        string GetAnalyticsCookiesTitle();
        string GetAnalyticsCookiesDescription();
        string GetAnalyticsLabel();
        string GetAdvertisingCookiesTitle();
        string GetAdvertisingCookiesDescription();
        string GetAdStorageLabel();
        string GetAdUserDataLabel();
        string GetAdPersonalizationLabel();
        string GetPersonalizationCookiesTitle();
        string GetPersonalizationCookiesDescription();
        string GetPersonalizationLabel();
        string GetSaveSettingsButtonText();
        string GetCancelButtonText();
        string GetPrivacyPolicyLinkText();
        string GetServicesLabel();

        /// <summary>
        /// Obecný lokalizovaný text banneru nebo nastavení cookies (kontext této služby v .po souboru).
        /// </summary>
        /// <param name="key">Anglický klíč.</param>
        /// <returns>Přeložený text, nebo klíč, pokud překlad chybí.</returns>
        string GetText(string key);
    }

    public class ConsentLocalizationService : IConsentLocalizationService
    {
        private readonly IStringLocalizer<ConsentLocalizationService> S;
        private readonly ILogger<ConsentLocalizationService> _logger;

        public ConsentLocalizationService(
            IStringLocalizer<ConsentLocalizationService> localizer,
            ILogger<ConsentLocalizationService> logger)
        {
            S = localizer;
            _logger = logger;
        }

        public string GetBannerText(ConsentSettings settings)
        {
            return !string.IsNullOrWhiteSpace(settings.BannerText) 
                ? settings.BannerText 
                : GetLocalizedString("This website uses cookies to improve user experience.");
        }

        public string GetAcceptButtonText(ConsentSettings settings)
        {
            return !string.IsNullOrWhiteSpace(settings.AcceptButtonText) 
                ? settings.AcceptButtonText 
                : GetLocalizedString("Accept all");
        }

        public string GetRejectButtonText(ConsentSettings settings)
        {
            return !string.IsNullOrWhiteSpace(settings.RejectButtonText) 
                ? settings.RejectButtonText 
                : GetLocalizedString("Reject all");
        }

        public string GetSettingsButtonText(ConsentSettings settings)
        {
            return !string.IsNullOrWhiteSpace(settings.SettingsButtonText) 
                ? settings.SettingsButtonText 
                : GetLocalizedString("Settings");
        }

        // Modal texts s diagnostikou
        public string GetModalTitle() => GetLocalizedString("Cookie Settings");
        
        public string GetEssentialCookiesTitle() => GetLocalizedString("Essential Cookies");
        
        public string GetEssentialCookiesDescription() => 
            GetLocalizedString("These cookies are necessary for the basic functionality of the website and cannot be disabled.");
        
        public string GetFunctionalityLabel() => GetLocalizedString("Functionality");
        
        public string GetSecurityLabel() => GetLocalizedString("Security");
        
        public string GetAnalyticsCookiesTitle() => GetLocalizedString("Analytics Cookies");
        
        public string GetAnalyticsCookiesDescription() => 
            GetLocalizedString("Help us understand how visitors use the website.");
        
        public string GetAnalyticsLabel() => GetLocalizedString("Analytics");
        
        public string GetAdvertisingCookiesTitle() => GetLocalizedString("Advertising Cookies");
        
        public string GetAdvertisingCookiesDescription() => 
            GetLocalizedString("Used to display relevant advertisements.");
        
        public string GetAdStorageLabel() => GetLocalizedString("Ad Storage");
        
        public string GetAdUserDataLabel() => GetLocalizedString("Ad User Data");
        
        public string GetAdPersonalizationLabel() => GetLocalizedString("Ad Personalization");
        
        public string GetPersonalizationCookiesTitle() => GetLocalizedString("Personalization Cookies");
        
        public string GetPersonalizationCookiesDescription() => 
            GetLocalizedString("Store preferences for content personalization.");
        
        public string GetPersonalizationLabel() => GetLocalizedString("Personalization");
        
        public string GetSaveSettingsButtonText() => GetLocalizedString("Save Settings");
        
        public string GetCancelButtonText() => GetLocalizedString("Cancel");

        public string GetPrivacyPolicyLinkText() => GetLocalizedString("Privacy policy");

        public string GetServicesLabel() => GetLocalizedString("Services:");

        /// <inheritdoc/>
        public string GetText(string key) => GetLocalizedString(key);

        private string GetLocalizedString(string key)
        {
            var translation = S[key];

            if (translation.ResourceNotFound)
            {
                _logger.LogDebug("Chybí překlad klíče '{Key}' pro kulturu '{Culture}'.",
                    key, System.Globalization.CultureInfo.CurrentUICulture.Name);
            }

            return translation.Value;
        }
    }
}