using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;
using PV.GoogleConsent2Module.Models;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PV.GoogleConsent2Module.Services;

public interface IConsentService
{
    /// <summary>Nastavení modulu; v rámci jednoho požadavku se načte jen jednou.</summary>
    Task<ConsentSettings> GetConsentSettingsAsync();

    /// <summary>Platný souhlas z cookie, nebo výchozí stav (vše volitelné zamítnuto).</summary>
    Task<ConsentState> GetCurrentConsentStateAsync();

    /// <summary>
    /// Ověří volbu návštěvníka, zaznamená ji jako doklad o souhlasu (databáze a log)
    /// a vrátí stav k uložení do cookie, nebo null, pokud se cookie nastavovat nemá
    /// (odvolání souhlasu nebo volba ke starší verzi zásad).
    /// </summary>
    /// <param name="consentState">Volba odeslaná z consent-manager.js.</param>
    /// <returns>Normalizovaný stav s časem serveru, nebo null.</returns>
    Task<ConsentState?> UpdateConsentStateAsync(ConsentState consentState);

    /// <summary>Okamžik, kdy volba přestane platit: souhlas po ConsentValidityMonths, odmítnutí po RejectionValidityMonths.</summary>
    /// <param name="state">Uložená volba.</param>
    /// <param name="settings">Nastavení modulu.</param>
    /// <returns>Konec platnosti (UTC).</returns>
    DateTimeOffset GetExpiry(ConsentState state, ConsentSettings settings);

    /// <summary>Inline blok do &lt;head&gt;: gtag(), výchozí stav Consent Mode a window.ConsentConfig.</summary>
    Task<string> GenerateConsentScriptAsync();

    /// <summary>
    /// ID tagu z nastavení modulu, jinak ContainerID z OrchardCore.Google (Tag Manager),
    /// jinak TrackingID z OrchardCore.Google (Analytics).
    /// </summary>
    Task<string> GetEffectiveGoogleTagIdAsync();

    /// <summary>true, pokud je v OrchardCore.Google nastavený Tag Manager (ContainerID).</summary>
    Task<bool> IsGoogleTagManagerEnabledAsync();

    /// <summary>
    /// Služby, kterým návštěvník souhlasem zpřístupní data (Google, Meta Pixel, služby třetích stran),
    /// jako dvojice (kategorie, název). Zobrazují se v nastavení cookies.
    /// </summary>
    Task<IReadOnlyList<(string Category, string Name)>> GetServicesAsync();

    /// <summary>
    /// Verze zásad z nastavení doplněná o otisk seznamu služeb. Po přidání nebo odebrání služby
    /// se tak dřívější souhlasy přestanou uplatňovat a návštěvník se rozhoduje znovu.
    /// </summary>
    Task<string> GetEffectiveConsentRevisionAsync();

    /// <summary>Inertní bloky &lt;template&gt; se skripty služeb třetích stran (aktivuje je consent-manager.js).</summary>
    Task<string> GenerateThirdPartyTemplatesAsync();
}

/// <inheritdoc cref="IConsentService"/>
public class ConsentService : IConsentService
{
    /// <summary>Název cookie se souhlasem.</summary>
    public const string ConsentCookieName = "user_consent";

    private readonly ISiteService _siteService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConsentRecordStore _recordStore;
    private readonly ILogger<ConsentService> _logger;

    // Cookie zapisuje JS v camelCase, starší cookie ze serveru jsou v PascalCase.
    private static readonly JsonSerializerOptions CookieJsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions CamelCaseJsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private const string MetaPixelFeatureId = "OrchardCore.Facebook.Pixel";

    private readonly IShellFeaturesManager _shellFeaturesManager;

    // Služba je scoped, nastavení se tak během jednoho požadavku deserializuje jen jednou.
    private ConsentSettings? _settings;
    private IReadOnlyList<(string Category, string Name)>? _services;
    private string? _effectiveRevision;

    /// <summary>Vytvoří službu.</summary>
    public ConsentService(
        ISiteService siteService,
        IHttpContextAccessor httpContextAccessor,
        IShellFeaturesManager shellFeaturesManager,
        IConsentRecordStore recordStore,
        ILogger<ConsentService> logger)
    {
        _siteService = siteService;
        _httpContextAccessor = httpContextAccessor;
        _shellFeaturesManager = shellFeaturesManager;
        _recordStore = recordStore;
        _logger = logger;
    }

    /// <inheritdoc/>
    public DateTimeOffset GetExpiry(ConsentState state, ConsentSettings settings)
        => state.Timestamp.AddMonths(state.HasAnyOptionalConsent() ? ConsentMonths(settings) : RejectionMonths(settings));

    private static int ConsentMonths(ConsentSettings settings)
        => Math.Clamp(settings.ConsentValidityMonths, 1, ConsentSettings.MaxConsentValidityMonths);

    private static int RejectionMonths(ConsentSettings settings)
        => Math.Clamp(settings.RejectionValidityMonths, ConsentSettings.MinRejectionValidityMonths, ConsentSettings.MaxRejectionValidityMonths);

    private static IEnumerable<ThirdPartyService> EnabledThirdPartyServices(ConsentSettings settings)
        => (settings.ThirdPartyServices ?? []).Where(s => s.Enabled && !string.IsNullOrWhiteSpace(s.Name));

    public async Task<IReadOnlyList<(string Category, string Name)>> GetServicesAsync()
    {
        if (_services != null)
        {
            return _services;
        }

        var settings = await GetConsentSettingsAsync();
        var services = new List<(string Category, string Name)>();

        var tagId = await GetEffectiveGoogleTagIdAsync();
        if (!string.IsNullOrEmpty(tagId))
        {
            var googleName = tagId.StartsWith("GTM-", StringComparison.OrdinalIgnoreCase)
                ? "Google Tag Manager"
                : "Google Analytics / Google Ads";
            services.Add((ThirdPartyService.CategoryAnalytics, googleName));
            services.Add((ThirdPartyService.CategoryAdvertising, googleName));
        }

        if (settings.ProvideTrackingConsent)
        {
            var features = await _shellFeaturesManager.GetEnabledFeaturesAsync();
            if (features.Any(f => f.Id == MetaPixelFeatureId))
            {
                services.Add((ThirdPartyService.CategoryAdvertising, "Meta Pixel"));
            }
        }

        services.AddRange(EnabledThirdPartyServices(settings).Select(s => (s.Category, s.Name.Trim())));

        return _services = services.Distinct().ToList();
    }

    public async Task<string> GetEffectiveConsentRevisionAsync()
    {
        if (_effectiveRevision != null)
        {
            return _effectiveRevision;
        }

        var settings = await GetConsentSettingsAsync();
        var services = await GetServicesAsync();
        var revision = GetConsentRevision(settings);

        if (services.Count > 0)
        {
            var fingerprint = string.Join("\n", services.Select(s => $"{s.Category}:{s.Name}").OrderBy(s => s, StringComparer.Ordinal));
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fingerprint));
            revision = $"{revision}-{Convert.ToHexString(hash, 0, 4).ToLowerInvariant()}";
        }

        return _effectiveRevision = revision;
    }

    public async Task<string> GenerateThirdPartyTemplatesAsync()
    {
        var settings = await GetConsentSettingsAsync();
        return ThirdPartyScriptBuilder.BuildTemplates(EnabledThirdPartyServices(settings));
    }

    public async Task<ConsentSettings> GetConsentSettingsAsync()
    {
        if (_settings != null)
        {
            return _settings;
        }

        var site = await _siteService.GetSiteSettingsAsync();
        if (site.Properties.TryGetPropertyValue(nameof(ConsentSettings), out var settingsJson) && settingsJson != null)
        {
            try
            {
                _settings = settingsJson.Deserialize<ConsentSettings>();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Nepodařilo se deserializovat ConsentSettings ze site properties");
            }
        }

        return _settings ??= new ConsentSettings();
    }

    public async Task<string> GetEffectiveGoogleTagIdAsync()
    {
        var settings = await GetConsentSettingsAsync();

        // 1. Priorita: nastavení tohoto modulu
        if (!string.IsNullOrEmpty(settings.GoogleTagId))
        {
            return settings.GoogleTagId;
        }

        // 2. Fallback: ContainerID z OrchardCore.Google.TagManager
        var containerId = await GetTagManagerContainerIdAsync();
        if (!string.IsNullOrEmpty(containerId))
        {
            return containerId;
        }

        // 3. Fallback: TrackingID z OrchardCore.Google.Analytics. Jeho vlastní vkládání GoogleTagGuardFilter
        //    při zapnutém Consent Mode potlačí, tag proto načte tento modul až po souhlasu.
        return await GetGoogleSettingAsync("GoogleAnalyticsSettings", "TrackingID", "TrackingId");
    }

    public async Task<bool> IsGoogleTagManagerEnabledAsync()
        => !string.IsNullOrWhiteSpace(await GetTagManagerContainerIdAsync());

    private Task<string> GetTagManagerContainerIdAsync()
        => GetGoogleSettingAsync("GoogleTagManagerSettings", "ContainerID", "ContainerId");

    /// <summary>
    /// Čte nastavení OrchardCore.Google přímo z JSON vlastností webu (bez závislosti na jeho assembly).
    /// </summary>
    /// <param name="settingsName">Název sekce v nastavení webu.</param>
    /// <param name="propertyNames">Možné názvy vlastnosti (první neprázdná vyhrává).</param>
    /// <returns>Hodnota, nebo prázdný řetězec.</returns>
    private async Task<string> GetGoogleSettingAsync(string settingsName, params string[] propertyNames)
    {
        try
        {
            var site = await _siteService.GetSiteSettingsAsync();
            if (site.Properties.TryGetPropertyValue(settingsName, out var node) && node is JsonObject json)
            {
                foreach (var propertyName in propertyNames)
                {
                    var value = json[propertyName]?.ToString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value.Trim();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nepodařilo se vyčíst {Settings} z nastavení OrchardCore.Google.", settingsName);
        }

        return string.Empty;
    }

    private static string GetConsentRevision(ConsentSettings settings)
        => string.IsNullOrWhiteSpace(settings.ConsentRevision) ? ConsentSettings.DefaultConsentRevision : settings.ConsentRevision.Trim();

    public async Task<ConsentState> GetCurrentConsentStateAsync()
    {
        var settings = await GetConsentSettingsAsync();
        var context = _httpContextAccessor.HttpContext;
        if (context?.Request.Cookies.TryGetValue(ConsentCookieName, out var consentCookie) == true)
        {
            try
            {
                var storedState = JsonSerializer.Deserialize<ConsentState>(consentCookie, CookieJsonOptions);

                // Souhlas udělený ke starší verzi zásad nebo jinému seznamu služeb neplatí, návštěvník se musí rozhodnout znovu.
                // Stejně tak po uplynutí platnosti (souhlas 12 měsíců, odmítnutí 6 měsíců), i kdyby cookie ještě existovala.
                if (storedState != null
                    && storedState.ConsentVersion == await GetEffectiveConsentRevisionAsync()
                    && GetExpiry(storedState, settings) > DateTimeOffset.UtcNow)
                {
                    return storedState;
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Nepodařilo se deserializovat consent cookie");
            }
        }

        // Analytický a reklamní souhlas lze udělit pouze explicitní volbou návštěvníka.
        return new ConsentState
        {
            AnalyticsStorage = false,
            AdStorage = false,
            AdUserData = false,
            AdPersonalization = false,
            PersonalizationStorage = false,
            FunctionalityStorage = settings.FunctionalityStorageDefault,
            SecurityStorage = settings.SecurityStorageDefault,
            Timestamp = DateTimeOffset.UtcNow,
            ConsentVersion = await GetEffectiveConsentRevisionAsync()
        };
    }

    /// <summary>
    /// Zaznamená volbu návštěvníka jako doklad o souhlasu (čl. 7 odst. 1 GDPR): kdy, k jaké verzi zásad,
    /// ke kterým kategoriím a službám. Cookie zapisuje i JS (consent-manager.js), takže uložení volby
    /// nezávisí na úspěchu požadavku; server ji navíc nastaví hlavičkou Set-Cookie, protože Safari (ITP)
    /// zkracuje platnost cookies zapsaných skriptem na 7 dní a lišta by se jinak zobrazovala znovu.
    /// Záznam neobsahuje IP adresu ani jiné osobní údaje, návštěvníka identifikuje jen náhodné ConsentId.
    /// </summary>
    public async Task<ConsentState?> UpdateConsentStateAsync(ConsentState consentState)
    {
        var settings = await GetConsentSettingsAsync();
        var revision = await GetEffectiveConsentRevisionAsync();
        var now = DateTimeOffset.UtcNow;

        var state = new ConsentState
        {
            AnalyticsStorage = consentState.AnalyticsStorage,
            AdStorage = consentState.AdStorage,
            AdUserData = consentState.AdUserData,
            AdPersonalization = consentState.AdPersonalization,
            PersonalizationStorage = consentState.PersonalizationStorage,
            FunctionalityStorage = true,
            SecurityStorage = true,
            Timestamp = now,
            ConsentId = Guid.TryParse(consentState.ConsentId, out var id) ? id.ToString() : Guid.NewGuid().ToString(),
            ConsentVersion = consentState.ConsentVersion is { Length: > 0 and <= 64 } v ? v : "(neplatná)",
            Action = ConsentState.Actions.Contains(consentState.Action) ? consentState.Action : ConsentState.ActionCustom,
        };

        var isWithdrawal = state.Action == ConsentState.ActionWithdraw;
        if (isWithdrawal)
        {
            // Odvolání = žádný volitelný souhlas, bez ohledu na odeslané hodnoty.
            state.AnalyticsStorage = state.AdStorage = state.AdUserData = state.AdPersonalization = state.PersonalizationStorage = false;
        }

        var expires = GetExpiry(state, settings);

        _logger.LogInformation(
            "Consent: Id={ConsentId}, Action={Action}, Version={ConsentVersion}, Analytics={AnalyticsStorage}, AdStorage={AdStorage}, " +
            "AdUserData={AdUserData}, AdPersonalization={AdPersonalization}, Personalization={PersonalizationStorage}, Time={Timestamp:O}, Expires={Expires:O}",
            state.ConsentId, state.Action, state.ConsentVersion,
            state.AnalyticsStorage, state.AdStorage, state.AdUserData,
            state.AdPersonalization, state.PersonalizationStorage, now, expires);

        if (settings.RecordConsents)
        {
            var services = await GetServicesAsync();
            await _recordStore.AddAsync(new ConsentRecord
            {
                ConsentId = state.ConsentId,
                CreatedUtc = now.UtcDateTime,
                ExpiresUtc = isWithdrawal ? now.UtcDateTime : expires.UtcDateTime,
                Action = state.Action!,
                ConsentVersion = state.ConsentVersion,
                AnalyticsStorage = state.AnalyticsStorage,
                AdStorage = state.AdStorage,
                AdUserData = state.AdUserData,
                AdPersonalization = state.AdPersonalization,
                PersonalizationStorage = state.PersonalizationStorage,
                Services = services.Select(s => $"{s.Category}: {s.Name}").ToList(),
            });
        }

        // Volba ke starší verzi zásad (stránka otevřená před změnou nastavení) by v cookie stejně neplatila.
        return isWithdrawal || state.ConsentVersion != revision ? null : state;
    }

    /// <summary>
    /// Inline část musí běžet před jakýmkoli Google tagem: definuje gtag(), nastaví výchozí
    /// stav Consent Mode (vše volitelné zamítnuto) a předá konfiguraci pro consent-manager.js.
    /// Všechny hodnoty jdou přes JsonSerializer (escapuje i &lt; a &gt;), takže nemohou ukončit &lt;script&gt;.
    /// </summary>
    public async Task<string> GenerateConsentScriptAsync()
    {
        var settings = await GetConsentSettingsAsync();
        var currentConsent = await GetCurrentConsentStateAsync();
        var effectiveTagId = await GetEffectiveGoogleTagIdAsync();

        // Respektuje prefix tenantu i virtuální adresář.
        var pathBase = _httpContextAccessor.HttpContext?.Request.PathBase.Value ?? string.Empty;

        var config = new
        {
            currentConsent,
            consentRevision = await GetEffectiveConsentRevisionAsync(),

            // Cookies služeb třetích stran, které se po odvolání souhlasu smažou (smí končit „*“).
            serviceCookies = EnabledThirdPartyServices(settings)
                .SelectMany(s => ThirdPartyScriptBuilder.ParseCookies(s.Cookies))
                .Distinct()
                .ToArray(),
            googleTagId = effectiveTagId,
            endpoint = pathBase + "/api/consent/update",
            cookieName = ConsentCookieName,
            cookiePath = string.IsNullOrEmpty(pathBase) ? "/" : pathBase,

            // Platnost v měsících: udělený souhlas (aspoň jedna volitelná kategorie) a odmítnutí.
            consentValidityMonths = ConsentMonths(settings),
            rejectionValidityMonths = RejectionMonths(settings),

            // Sledovací funkce OrchardCore (Meta Pixel) se vkládají na serveru podle reklamního souhlasu,
            // po jeho udělení je proto potřeba stránku znovu načíst.
            serverTracking = settings.ProvideTrackingConsent,
        };

        var defaultConsent = new Dictionary<string, object>
        {
            ["analytics_storage"] = "denied",
            ["ad_storage"] = "denied",
            ["ad_user_data"] = "denied",
            ["ad_personalization"] = "denied",
            ["personalization_storage"] = "denied",
            ["functionality_storage"] = settings.FunctionalityStorageDefault ? "granted" : "denied",
            ["security_storage"] = settings.SecurityStorageDefault ? "granted" : "denied",
            ["wait_for_update"] = settings.WaitForUpdateTimeout,
        };

        return $"""
            <script>
            window.dataLayer = window.dataLayer || [];
            function gtag(){"{"}window.dataLayer.push(arguments);{"}"}
            gtag('consent', 'default', {JsonSerializer.Serialize(defaultConsent)});
            window.ConsentConfig = {JsonSerializer.Serialize(config, CamelCaseJsonOptions)};
            </script>
            """;
    }
}
