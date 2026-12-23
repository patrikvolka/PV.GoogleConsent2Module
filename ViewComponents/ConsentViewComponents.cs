using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrchardCore.Infrastructure.Html;
using PV.GoogleConsent2Module.Models;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.ViewComponents
{
    /// <summary>
    /// Vykresluje banner, modální okno a plovoucí tlačítko.
    /// Volá ho shape PV_GoogleConsent2Module_ConsentBanner, který vkládá ConsentBannerInjectionFilter.
    /// </summary>
    public class ConsentBannerViewComponent : ViewComponent
    {
        private readonly IConsentService _consentService;
        private readonly IConsentLocalizationService _texts;
        private readonly IHtmlSanitizerService _htmlSanitizer;

        private readonly IOptions<RequestLocalizationOptions> _localizationOptions;
        private readonly ICookieCatalog _cookieCatalog;

        /// <summary>Vytvoří view component.</summary>
        public ConsentBannerViewComponent(
            IConsentService consentService,
            IConsentLocalizationService texts,
            IHtmlSanitizerService htmlSanitizer,
            IOptions<RequestLocalizationOptions> localizationOptions,
            ICookieCatalog cookieCatalog)
        {
            _consentService = consentService;
            _texts = texts;
            _htmlSanitizer = htmlSanitizer;
            _localizationOptions = localizationOptions;
            _cookieCatalog = cookieCatalog;
        }

        /// <summary>Sestaví model lišty v jazyce stránky.</summary>
        /// <returns>Výsledek s pohledem Default.</returns>
        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Texty v jazyce stránky: výchozí jazyk webu = hlavní texty, jiný jazyk = překlad (ConsentSettings.Translations).
            // Nepřeložené údaje cookies převzaté beze změny z návrhu modulu se zobrazí v textech návrhu v jazyce stránky.
            var culture = CultureInfo.CurrentUICulture;
            var defaultCulture = _localizationOptions.Value.DefaultRequestCulture?.UICulture;
            IReadOnlyList<CookieDeclaration>? suggestionsInDefault = null;
            IReadOnlyList<CookieDeclaration>? suggestionsInCulture = null;
            if (defaultCulture != null && !string.Equals(culture.Name, defaultCulture.Name, StringComparison.OrdinalIgnoreCase))
            {
                suggestionsInDefault = await _cookieCatalog.GetSuggestionsAsync(defaultCulture);
                suggestionsInCulture = await _cookieCatalog.GetSuggestionsAsync(culture);
            }

            var settings = ConsentTextLocalizer.Localize(
                await _consentService.GetConsentSettingsAsync(),
                culture.Name,
                defaultCulture?.Name,
                suggestionsInDefault,
                suggestionsInCulture);
            var services = await _consentService.GetServicesAsync();

            var model = new ConsentBannerViewModel
            {
                Settings = settings,
                // Text banneru smí obsahovat HTML (např. odkaz na zásady), vykresluje se přes Html.Raw.
                BannerText = _htmlSanitizer.Sanitize(_texts.GetBannerText(settings)),
                AcceptButtonText = _texts.GetAcceptButtonText(settings),
                RejectButtonText = _texts.GetRejectButtonText(settings),
                SettingsButtonText = _texts.GetSettingsButtonText(settings),
                ModalTitle = _texts.GetModalTitle(),
                EssentialCookiesTitle = _texts.GetEssentialCookiesTitle(),
                EssentialCookiesDescription = _texts.GetEssentialCookiesDescription(),
                FunctionalityLabel = _texts.GetFunctionalityLabel(),
                SecurityLabel = _texts.GetSecurityLabel(),
                AnalyticsCookiesTitle = _texts.GetAnalyticsCookiesTitle(),
                AnalyticsCookiesDescription = _texts.GetAnalyticsCookiesDescription(),
                AnalyticsLabel = _texts.GetAnalyticsLabel(),
                AdvertisingCookiesTitle = _texts.GetAdvertisingCookiesTitle(),
                AdvertisingCookiesDescription = _texts.GetAdvertisingCookiesDescription(),
                AdStorageLabel = _texts.GetAdStorageLabel(),
                AdUserDataLabel = _texts.GetAdUserDataLabel(),
                AdPersonalizationLabel = _texts.GetAdPersonalizationLabel(),
                PersonalizationCookiesTitle = _texts.GetPersonalizationCookiesTitle(),
                PersonalizationCookiesDescription = _texts.GetPersonalizationCookiesDescription(),
                PersonalizationLabel = _texts.GetPersonalizationLabel(),
                SaveSettingsButtonText = _texts.GetSaveSettingsButtonText(),
                CancelButtonText = _texts.GetCancelButtonText(),
                PrivacyPolicyUrl = ResolvePrivacyPolicyUrl(settings.PrivacyPolicyUrl),
                PrivacyPolicyLinkText = _texts.GetPrivacyPolicyLinkText(),
                ServicesByCategory = services
                    .GroupBy(s => s.Category)
                    .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(s => s.Name).ToList()),
                ServicesLabel = _texts.GetServicesLabel(),
                ControllerInfo = settings.ControllerInfo ?? string.Empty,
                CookiesByCategory = (settings.CookieDeclarations ?? [])
                    .GroupBy(c => c.Category)
                    .ToDictionary(g => g.Key, g => (IReadOnlyList<CookieDeclaration>)g.ToList()),
                Text = _texts.GetText,
            };

            // Automaticky hledá Views/Shared/Components/ConsentBanner/Default.cshtml
            return View(model);
        }

        // Cesta v rámci webu dostane prefix tenantu, absolutní http(s) URL zůstává. Jiné hodnoty se nezobrazí
        // (AdminController je při uložení odmítá, tohle chrání i dříve uložené hodnoty).
        private string ResolvePrivacyPolicyUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return string.Empty;
            }

            if (url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\"))
            {
                return Url.Content("~" + url);
            }

            return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                ? uri.ToString()
                : string.Empty;
        }
    }
}
