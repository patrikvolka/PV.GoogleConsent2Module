using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Infrastructure.Html;
using OrchardCore.Settings;
using PV.GoogleConsent2Module.Models;
using PV.GoogleConsent2Module.Services;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace PV.GoogleConsent2Module.Controllers;

/// <summary>
/// Administrace modulu: nastavení souhlasu, seznam cookies a evidence záznamů o souhlasu.
/// </summary>
[Authorize]
public class AdminController : Controller
{
    private readonly ISiteService _siteService;
    private readonly IConsentService _consentService;
    private readonly INotifier _notifier;
    private readonly IHtmlLocalizer H;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHtmlSanitizerService _htmlSanitizer;
    private readonly ILogger<AdminController> _logger;
    private readonly IShellFeaturesManager _shellFeaturesManager;

    private const string MetaPixelFeatureId = "OrchardCore.Facebook.Pixel";
    private static readonly string[] AllowedBannerPositions = ["bottom", "top"];
    private static readonly string[] AllowedFloatingButtonPositions = ["bottom-left", "bottom-right"];
    private const int MinWaitForUpdateTimeout = 100;
    private const int MaxWaitForUpdateTimeout = 2000;
    private const int MinRecordRetentionMonths = 12;
    private const int MaxRecordRetentionMonths = 120;
    private const int RecordsPageSize = 50;

    /// <summary>Nejvyšší počet řádků v exportu CSV.</summary>
    public const int MaxExportRecords = 100_000;

    private readonly IConsentRecordStore _recordStore;
    private readonly ICookieCatalog _cookieCatalog;
    private readonly IOptions<RequestLocalizationOptions> _localizationOptions;

    /// <summary>Vytvoří controller administrace.</summary>
    public AdminController(
        ISiteService siteService,
        IConsentService consentService,
        INotifier notifier,
        IHtmlLocalizer<AdminController> htmlLocalizer,
        IAuthorizationService authorizationService,
        IHtmlSanitizerService htmlSanitizer,
        ILogger<AdminController> logger,
        IShellFeaturesManager shellFeaturesManager,
        IConsentRecordStore recordStore,
        ICookieCatalog cookieCatalog,
        IOptions<RequestLocalizationOptions> localizationOptions)
    {
        _localizationOptions = localizationOptions;
        _recordStore = recordStore;
        _cookieCatalog = cookieCatalog;
        _shellFeaturesManager = shellFeaturesManager;
        _siteService = siteService;
        _consentService = consentService;
        _notifier = notifier;
        H = htmlLocalizer;
        _authorizationService = authorizationService;
        _htmlSanitizer = htmlSanitizer;
        _logger = logger;
    }

    /// <summary>Formulář nastavení modulu.</summary>
    /// <returns>Stránka nastavení.</returns>
    public async Task<IActionResult> Index()
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleConsentSettings))
        {
            return Forbid();
        }

        // Meta Pixel z OrchardCore.Facebook se vkládá na serveru; bez ProvideTrackingConsent by se načetl bez souhlasu.
        var enabledFeatures = await _shellFeaturesManager.GetEnabledFeaturesAsync();
        ViewData["MetaPixelEnabled"] = enabledFeatures.Any(f => f.Id == MetaPixelFeatureId);

        // Návrh seznamu cookies (tlačítko „Doplnit navržené cookies“) a cookies, které v seznamu chybí.
        ViewData["CookieSuggestions"] = await _cookieCatalog.GetSuggestionsAsync();
        ViewData["MissingCookies"] = await _cookieCatalog.GetMissingAsync();

        // Další jazyky webu (bez výchozího) pro záložku Jazyky
        ViewData["TranslationCultures"] = TranslationCultures();

        return View(await _consentService.GetConsentSettingsAsync());
    }

    /// <summary>Ověří a uloží nastavení modulu.</summary>
    /// <param name="input">Hodnoty z formuláře.</param>
    /// <returns>Přesměrování zpět na formulář.</returns>
    [HttpPost, ActionName(nameof(Index))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IndexPost(ConsentSettings input)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleConsentSettings))
        {
            return Forbid();
        }

        // Z formuláře se přebírají jen editovatelná pole, každé se ověří; ostatní zůstávají výchozí.
        var model = new ConsentSettings
        {
            EnableConsentMode = input.EnableConsentMode,
            GoogleTagId = input.GoogleTagId?.Trim() ?? string.Empty,
            WaitForUpdateTimeout = Math.Clamp(input.WaitForUpdateTimeout, MinWaitForUpdateTimeout, MaxWaitForUpdateTimeout),

            // Prázdný text = na webu se použije lokalizovaný výchozí text (IConsentLocalizationService).
            BannerText = _htmlSanitizer.Sanitize(input.BannerText?.Trim() ?? string.Empty),
            AcceptButtonText = input.AcceptButtonText?.Trim() ?? string.Empty,
            RejectButtonText = input.RejectButtonText?.Trim() ?? string.Empty,
            SettingsButtonText = input.SettingsButtonText?.Trim() ?? string.Empty,

            BannerPosition = Allowed(input.BannerPosition, AllowedBannerPositions),
            ShowDetailsModal = input.ShowDetailsModal,
            ShowFloatingButton = input.ShowFloatingButton,
            FloatingButtonPosition = Allowed(input.FloatingButtonPosition, AllowedFloatingButtonPositions),
            ConsentRevision = NormalizeRevision(input.ConsentRevision),
            PrivacyPolicyUrl = NormalizePrivacyPolicyUrl(input.PrivacyPolicyUrl),
            ProvideTrackingConsent = input.ProvideTrackingConsent,
            ThirdPartyServices = NormalizeServices(input.ThirdPartyServices, out var rejectedServices),
            ConsentValidityMonths = Math.Clamp(input.ConsentValidityMonths, 1, ConsentSettings.MaxConsentValidityMonths),
            RejectionValidityMonths = Math.Clamp(input.RejectionValidityMonths, ConsentSettings.MinRejectionValidityMonths, ConsentSettings.MaxRejectionValidityMonths),
            RecordConsents = input.RecordConsents,
            RecordRetentionMonths = Math.Clamp(input.RecordRetentionMonths, MinRecordRetentionMonths, MaxRecordRetentionMonths),
            ControllerInfo = Truncate(input.ControllerInfo, 500),
            CookieDeclarations = NormalizeCookies(input.CookieDeclarations, out var incompleteCookies),
        };

        // Překlady pro další jazyky; překlady jazyků, které formulář neobsahoval (jazyk byl z webu odebrán),
        // zůstanou uložené, aby se po jeho opětovném přidání neztratily
        var existing = await _consentService.GetConsentSettingsAsync();
        model.Translations = NormalizeTranslations(input.Translations, existing.Translations, model.CookieDeclarations, out var invalidTranslationUrls);
        if (invalidTranslationUrls > 0)
        {
            await _notifier.WarningAsync(H["{0} privacy policy link(s) in the language versions were not saved: enter an http(s)://… address or a path starting with \"/\".", invalidTranslationUrls]);
        }

        if (rejectedServices > 0)
        {
            await _notifier.WarningAsync(H["{0} service(s) were not saved because they were incomplete (missing name, ID or code, or invalid category).", rejectedServices]);
        }

        if (incompleteCookies > 0)
        {
            await _notifier.WarningAsync(H["{0} cookie(s) in the list are missing the provider, purpose or expiry. Visitors must receive complete information.", incompleteCookies]);
        }

        if (model.ControllerInfo.Length == 0)
        {
            await _notifier.WarningAsync(H["Fill in the controller identification so that visitors know who processes their data."]);
        }

        if (!string.IsNullOrWhiteSpace(input.PrivacyPolicyUrl) && model.PrivacyPolicyUrl.Length == 0)
        {
            await _notifier.WarningAsync(H["The privacy policy link was not saved: enter an http(s)://… address or a path starting with \"/\"."]);
        }

        try
        {
            var site = await _siteService.LoadSiteSettingsAsync();
            site.Properties[nameof(ConsentSettings)] = JsonSerializer.SerializeToNode(model);
            await _siteService.UpdateSiteSettingsAsync(site);

            await _notifier.SuccessAsync(H["Google Consent Mode settings have been saved."]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nepodařilo se uložit nastavení Google Consent Mode.");
            await _notifier.ErrorAsync(H["The settings could not be saved. See the log for details."]);
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Evidence souhlasů: vyhledání záznamů podle ID souhlasu a období, stránkování.
    /// </summary>
    /// <param name="consentId">ID souhlasu z cookie návštěvníka (zobrazuje se mu v nastavení cookies).</param>
    /// <param name="from">Od data (včetně).</param>
    /// <param name="to">Do data (včetně).</param>
    /// <param name="page">Číslo stránky od 1.</param>
    /// <returns>Seznam záznamů.</returns>
    public async Task<IActionResult> Records(string? consentId, DateTime? from, DateTime? to, int page = 1)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleConsentSettings))
        {
            return Forbid();
        }

        page = Math.Max(1, page);
        var (items, total) = await _recordStore.QueryAsync(consentId, ToUtc(from), ToUtc(to?.AddDays(1)), (page - 1) * RecordsPageSize, RecordsPageSize);

        ViewData["ConsentId"] = consentId;
        ViewData["From"] = from?.ToString("yyyy-MM-dd");
        ViewData["To"] = to?.ToString("yyyy-MM-dd");
        ViewData["Page"] = page;
        ViewData["Total"] = total;
        ViewData["PageSize"] = RecordsPageSize;
        ViewData["RecordConsents"] = (await _consentService.GetConsentSettingsAsync()).RecordConsents;

        return View(items);
    }

    /// <summary>
    /// Export záznamů odpovídajících filtru do CSV (UTF-8 s BOM, oddělovač „;“ pro Excel), nejvýš <see cref="MaxExportRecords"/> řádků.
    /// </summary>
    /// <param name="consentId">ID souhlasu, prázdné = všechny.</param>
    /// <param name="from">Od data (včetně).</param>
    /// <param name="to">Do data (včetně).</param>
    /// <returns>Soubor CSV.</returns>
    public async Task<IActionResult> ExportRecords(string? consentId, DateTime? from, DateTime? to)
    {
        if (!await _authorizationService.AuthorizeAsync(User, Permissions.ManageGoogleConsentSettings))
        {
            return Forbid();
        }

        var (items, _) = await _recordStore.QueryAsync(consentId, ToUtc(from), ToUtc(to?.AddDays(1)), 0, MaxExportRecords);

        var sb = new StringBuilder();
        sb.AppendLine("CreatedUtc;ExpiresUtc;ConsentId;Action;ConsentVersion;Analytics;AdStorage;AdUserData;AdPersonalization;Personalization;Services");
        foreach (var r in items)
        {
            sb.AppendJoin(';',
                r.CreatedUtc.ToString("O", CultureInfo.InvariantCulture),
                r.ExpiresUtc.ToString("O", CultureInfo.InvariantCulture),
                Csv(r.ConsentId), Csv(r.Action), Csv(r.ConsentVersion),
                r.AnalyticsStorage, r.AdStorage, r.AdUserData, r.AdPersonalization, r.PersonalizationStorage,
                Csv(string.Join(" | ", r.Services)));
            sb.AppendLine();
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"souhlasy-cookies-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }

    // Datum z formuláře je v místním čase serveru; záznamy jsou v UTC.
    private static DateTime? ToUtc(DateTime? value)
        => value.HasValue ? DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Local).ToUniversalTime() : null;

    // Hodnota do CSV v uvozovkách; úvodní =, +, -, @ by Excel mohl spustit jako vzorec.
    private static string Csv(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Length > 0 && "=+-@".Contains(v[0]))
        {
            v = "'" + v;
        }

        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    private static string Truncate(string? value, int maxLength)
    {
        var v = value?.Trim() ?? string.Empty;
        return v.Length <= maxLength ? v : v[..maxLength];
    }

    // Prázdné řádky se vynechají, řádek bez názvu nebo s neplatnou kategorií se zahodí.
    // Neúplné řádky (bez správce, účelu nebo expirace) se uloží, ale spočítají pro upozornění.
    private static List<CookieDeclaration> NormalizeCookies(List<CookieDeclaration>? input, out int incomplete)
    {
        incomplete = 0;
        var result = new List<CookieDeclaration>();

        foreach (var c in input ?? [])
        {
            var item = new CookieDeclaration
            {
                Name = Truncate(c.Name, 100),
                Provider = Truncate(c.Provider, 200),
                Category = CookieDeclaration.Categories.Contains(c.Category) ? c.Category : CookieDeclaration.CategoryEssential,
                Purpose = Truncate(c.Purpose, 500),
                Expiry = Truncate(c.Expiry, 100),
            };

            if (item.Name.Length == 0 || result.Any(r => r.Name == item.Name))
            {
                continue;
            }

            if (item.Provider.Length == 0 || item.Purpose.Length == 0 || item.Expiry.Length == 0)
            {
                incomplete++;
            }

            result.Add(item);
        }

        return result;
    }

    // Podporované kultury webu kromě výchozí (nastavení lokalizace OrchardCore)
    private List<string> TranslationCultures()
    {
        var options = _localizationOptions.Value;
        var defaultCulture = options.DefaultRequestCulture?.UICulture.Name;

        return (options.SupportedUICultures ?? [])
            .Select(c => c.Name)
            .Where(c => c.Length > 0 && !string.Equals(c, defaultCulture, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // Překlady z formuláře pro podporované jazyky (jen ty, které něco obsahují) + dříve uložené překlady jazyků,
    // které ve formuláři nebyly. Údaje cookies jen pro názvy z hlavního seznamu.
    private List<ConsentTextTranslation> NormalizeTranslations(
        List<ConsentTextTranslation>? input, List<ConsentTextTranslation>? existing, List<CookieDeclaration> cookies, out int invalidUrls)
    {
        invalidUrls = 0;
        var allowedCultures = TranslationCultures();
        var cookieNames = cookies.Select(c => c.Name).ToHashSet(StringComparer.Ordinal);
        var result = new List<ConsentTextTranslation>();

        foreach (var t in input ?? [])
        {
            var culture = allowedCultures.FirstOrDefault(c => string.Equals(c, t.Culture?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (culture == null || result.Any(r => r.Culture == culture))
            {
                continue;
            }

            var item = new ConsentTextTranslation
            {
                Culture = culture,
                BannerText = _htmlSanitizer.Sanitize(t.BannerText?.Trim() ?? string.Empty),
                AcceptButtonText = Truncate(t.AcceptButtonText, 100),
                RejectButtonText = Truncate(t.RejectButtonText, 100),
                SettingsButtonText = Truncate(t.SettingsButtonText, 100),
                PrivacyPolicyUrl = NormalizePrivacyPolicyUrl(t.PrivacyPolicyUrl),
                ControllerInfo = Truncate(t.ControllerInfo, 500),
                Cookies = (t.Cookies ?? [])
                    .Where(c => c.Name != null && cookieNames.Contains(c.Name))
                    .Select(c => new CookieTextTranslation
                    {
                        Name = c.Name,
                        Provider = Truncate(c.Provider, 200),
                        Purpose = Truncate(c.Purpose, 500),
                        Expiry = Truncate(c.Expiry, 100),
                    })
                    .Where(c => c.Provider.Length > 0 || c.Purpose.Length > 0 || c.Expiry.Length > 0)
                    .GroupBy(c => c.Name)
                    .Select(g => g.First())
                    .ToList(),
            };

            if (!string.IsNullOrWhiteSpace(t.PrivacyPolicyUrl) && item.PrivacyPolicyUrl.Length == 0)
            {
                invalidUrls++;
            }

            var isEmpty = item.BannerText.Length == 0 && item.AcceptButtonText.Length == 0 && item.RejectButtonText.Length == 0
                && item.SettingsButtonText.Length == 0 && item.PrivacyPolicyUrl.Length == 0 && item.ControllerInfo.Length == 0
                && item.Cookies.Count == 0;
            if (!isEmpty)
            {
                result.Add(item);
            }
        }

        foreach (var kept in existing ?? [])
        {
            if (!allowedCultures.Contains(kept.Culture, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(kept);
            }
        }

        return result;
    }

    private static string Allowed(string? value, string[] allowed)
        => value is not null && allowed.Contains(value) ? value : allowed[0];

    // Předvolby (Clarity, Sklik) mají pevnou kategorii a ověřené ID; vlastní služba musí mít název, kategorii a kód.
    private static List<ThirdPartyService> NormalizeServices(List<ThirdPartyService>? input, out int rejected)
    {
        rejected = 0;
        var result = new List<ThirdPartyService>();

        foreach (var s in input ?? [])
        {
            var type = ThirdPartyService.Types.Contains(s.Type) ? s.Type : ThirdPartyService.TypeCustom;
            var providerId = s.ProviderId?.Trim() ?? string.Empty;
            var code = s.Code?.Trim() ?? string.Empty;
            var name = s.Name?.Trim() ?? string.Empty;
            var category = ThirdPartyScriptBuilder.FixedCategory(type) ?? s.Category;

            // Úplně prázdný řádek (např. přidaný omylem) se tiše vynechá.
            if (name.Length == 0 && providerId.Length == 0 && code.Length == 0)
            {
                continue;
            }

            if (name.Length == 0)
            {
                name = ThirdPartyScriptBuilder.DefaultName(type);
            }

            var valid = name.Length is > 0 and <= 100
                && ThirdPartyService.Categories.Contains(category)
                && (type == ThirdPartyService.TypeCustom
                    ? code.Length is > 0 and <= ThirdPartyScriptBuilder.MaxCodeLength
                    : ThirdPartyScriptBuilder.ProviderIdRegex().IsMatch(providerId));

            if (!valid)
            {
                rejected++;
                continue;
            }

            var cookies = string.IsNullOrWhiteSpace(s.Cookies) ? ThirdPartyScriptBuilder.DefaultCookies(type) : s.Cookies;

            result.Add(new ThirdPartyService
            {
                Enabled = s.Enabled,
                Type = type,
                Name = name,
                Category = category!,
                ProviderId = type == ThirdPartyService.TypeCustom ? string.Empty : providerId,
                Code = type == ThirdPartyService.TypeCustom ? code : string.Empty,
                Cookies = string.Join(", ", ThirdPartyScriptBuilder.ParseCookies(cookies)),
            });
        }

        return result;
    }

    private static string NormalizeRevision(string? value)
    {
        var revision = value?.Trim() ?? string.Empty;
        return revision.Length is > 0 and <= 32 ? revision : ConsentSettings.DefaultConsentRevision;
    }

    // Povolená je absolutní http(s) adresa nebo cesta v rámci webu ("/..."), ne "//host" ani javascript: apod.
    private static string NormalizePrivacyPolicyUrl(string? value)
    {
        var url = value?.Trim() ?? string.Empty;
        if (url.Length == 0)
        {
            return string.Empty;
        }

        if (url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\"))
        {
            return url;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : string.Empty;
    }
}
