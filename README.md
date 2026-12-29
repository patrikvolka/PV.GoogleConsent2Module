# PV.GoogleConsent2Module for Orchard Core

**English** · [Čeština](README.cs.md)

[![NuGet version](https://img.shields.io/nuget/v/PatrikVolka.OrchardCore.GoogleConsent2?label=NuGet)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2)
[![NuGet downloads](https://img.shields.io/nuget/dt/PatrikVolka.OrchardCore.GoogleConsent2?label=NuGet%20downloads)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**NuGet package:** [`PatrikVolka.OrchardCore.GoogleConsent2`](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2) · **Module page:** [patrik-volka.cz](https://patrik-volka.cz/en/portfolio/google-consent-mode-v2-module)

`PV.GoogleConsent2Module` and `PatrikVolka.OrchardCore.GoogleConsent2` are the same module: the first is the project name and the Orchard Core feature ID, the second is the package ID on nuget.org, where the `PV.` prefix is reserved. The module is free under the MIT license and needs no license key.

An OrchardCore 3.0.1 (.NET 10) module for managing cookie consent. It inserts a consent banner and cookie settings
into every front-end page, sets up Google Consent Mode v2 and runs the scripts of Google, Meta Pixel and third-party
services (Microsoft Clarity, Seznam Sklik, custom code) only after consent to their category. It enforces consent
validity following the recommendations of the ÚOOÚ (the Czech Office for Personal Data Protection), keeps a record
of visitors' choices as proof of consent and shows a list of cookies.

The administrator guide is in [GUIDE.md](GUIDE.md) (Czech version in [NAVOD.md](NAVOD.md)).

---

## Installation

From NuGet:

```shell
dotnet add package PatrikVolka.OrchardCore.GoogleConsent2
```

Then continue with step 3 below. To use the source code instead:

1. Clone or copy the repository into your OrchardCore solution, e.g. next to the web project.
2. Add the project to the solution and reference it from the web (host) project:

   ```xml
   <ProjectReference Include="..\PV.GoogleConsent2Module\PV.GoogleConsent2Module.csproj" />
   ```

3. Copy `Localization/cs/PV.GoogleConsent2Module.cs.po` to `Localization/cs/` of the host application (chapter 12).
4. Run the website and enable **Google Consent Mode v2** (Analytics category) in **Tools → Features**.
5. Continue with the setup described in [GUIDE.md](GUIDE.md).

## 1. Feature and dependencies

| | |
| --- | --- |
| Feature ID | `PV.GoogleConsent2Module` |
| Name / category | Google Consent Mode v2 / Analytics |
| Dependencies in the manifest | `OrchardCore.Settings`, `OrchardCore.Resources` |
| Optional | `OrchardCore.Google` (Tag Manager / Analytics: the module takes over their `ContainerID` / `TrackingID` and suppresses their own insertion, see chapter 4), `OrchardCore.Facebook.Pixel` (controlled via `ITrackingConsentFeature`) |
| License | MIT, the module is standalone and has no dependencies other than OrchardCore |
| NuGet | `OrchardCore.*` 3.0.1: ContentManagement, DisplayManagement, Localization, Module.Targets, Resources, Settings |

The module version follows the OrchardCore version (`<Version>` in the csproj, `Version` in `Manifest.cs`, `SetVersion`
for resources). It is not bumped after changes in the module.

## 2. Project structure

| Path | Contents |
| --- | --- |
| `Startup.cs` | registration of services, migrations, index, background task, result filter and middleware |
| `Manifest.cs`, `AdminMenu.cs`, `Permissions.cs` | manifest, menu item, permissions |
| `ResourceManagementOptionsConfiguration.cs` | the `PV-ConsentManager` script and the `PV-ConsentBanner` style |
| `Models/ConsentSettings.cs` | settings in site settings (chapter 3) |
| `Models/ConsentState.cs` | the visitor's choice (contents of the `user_consent` cookie), actions `accept-all`, `reject-all`, `custom`, `withdraw` |
| `Models/ThirdPartyService.cs` | a third-party service (Clarity, Sklik, custom) |
| `Models/CookieDeclaration.cs` | an item of the cookie list for visitors |
| `Models/ConsentRecord.cs`, `Indexes/ConsentRecordIndex.cs`, `Migrations.cs` | consent record, its `MapIndex` and migration |
| `Models/ConsentBannerViewModel.cs` | data for the banner and the cookie settings |
| `Services/ConsentService.cs` | settings, consent state, validity, effective policy version, recording the choice, inline script for `<head>` |
| `Services/ConsentRecordStore.cs` | storing, searching and deleting consent records (YesSql) |
| `Services/CookieCatalog.cs` | cookie list suggestion based on the enabled services |
| `Services/ThirdPartyScriptBuilder.cs` | code of the Clarity and Sklik presets, inert `<template>` elements of services |
| `Services/ConsentLocalizationService.cs` | localized banner texts with overrides from the settings |
| `Services/ConsentTextLocalizer.cs` | selection of banner, link, controller and cookie texts by the page language (chapter 12.1) |
| `Models/ConsentTextTranslation.cs` | translation of texts for one language (`ConsentTextTranslation`, `CookieTextTranslation`) |
| `Services/TrackingConsentFeature.cs`, `Middleware/TrackingConsentMiddleware.cs` | `ITrackingConsentFeature` based on advertising consent (chapter 8) |
| `Filters/ConsentBannerInjectionFilter.cs` | insertion of scripts and the banner into front-end pages (chapter 4) |
| `Filters/GoogleTagGuardFilter.cs` | suppression of Google tag insertion by OrchardCore.Google while Consent Mode is enabled (chapter 4) |
| `ViewComponents/ConsentViewComponents.cs` | `ConsentBannerViewComponent` |
| `BackgroundTasks/ConsentRecordCleanupBackgroundTask.cs` | daily deletion of old consent records |
| `Controllers/ConsentController.cs` | public API `POST api/consent/update` |
| `Controllers/AdminController.cs` | settings, consent records, CSV export |
| `Views/Shared/Components/ConsentBanner/Default.cshtml` | banner, cookie settings (modal window), floating button |
| `Views/PV_GoogleConsent2Module_ConsentBanner.cshtml` | shape that invokes the view component |
| `Views/Admin/Index.cshtml`, `Views/Admin/Records.cshtml` | settings form, consent records |
| `wwwroot/js/consent-manager.js`, `wwwroot/css/consent-banner.css` | consent logic in the browser and styles (not minified) |
| `Localization/cs/PV.GoogleConsent2Module.cs.po` | translation source (chapter 12) |

## 3. Settings (`ConsentSettings`)

Stored in site settings under the `ConsentSettings` key (`site.Properties["ConsentSettings"]`, `System.Text.Json`).
`ConsentService` loads it once per request (scoped cache). Saving does not require a tenant restart.
`AdminController.IndexPost` takes over only the editable fields and validates each of them or trims it to the allowed range.

| Property | Default | Meaning |
| --- | --- | --- |
| `EnableConsentMode` | `true` | insert the banner and scripts into the website |
| `GoogleTagId` | `""` | `G-…`, `AW-…` or `GTM-…`; empty = `ContainerID` from `GoogleTagManagerSettings`, otherwise `TrackingID` from `GoogleAnalyticsSettings` (OrchardCore.Google) |
| `WaitForUpdateTimeout` | `500` | `wait_for_update` in the Consent Mode default state, 100–2000 ms |
| `FunctionalityStorageDefault`, `SecurityStorageDefault` | `true` | default state of the essential storages (not editable in the UI) |
| `BannerText`, `AcceptButtonText`, `RejectButtonText`, `SettingsButtonText` | `""` | overrides of the localized texts; `BannerText` is HTML and is sanitized (`IHtmlSanitizerService`) |
| `BannerPosition` | `bottom` | `bottom` / `top` |
| `ShowDetailsModal` | `true` | cookie settings with categories (without it, opening the settings shows only the banner) |
| `ShowFloatingButton`, `FloatingButtonPosition` | `true`, `bottom-left` | floating button for opening the settings |
| `ConsentRevision` | `1.0` | policy version, max. 32 characters; a change = new consent from everyone |
| `PrivacyPolicyUrl` | `""` | `http(s)://…` or a path `/…` (gets the tenant prefix); other values are rejected |
| `ProvideTrackingConsent` | `false` | provide `ITrackingConsentFeature` (chapter 8) |
| `ThirdPartyServices` | `[]` | third-party services (chapter 7) |
| `ConsentValidityMonths` | `12` | validity of given consent, 1–12 (`MaxConsentValidityMonths`) |
| `RejectionValidityMonths` | `6` | validity of rejection, 6–24 (`MinRejectionValidityMonths`, `MaxRejectionValidityMonths`) |
| `RecordConsents` | `true` | store choices in the consent records (chapter 6) |
| `RecordRetentionMonths` | `36` | record retention period, 12–120 |
| `ControllerInfo` | `""` | controller identification shown in the cookie settings, max. 500 characters |
| `CookieDeclarations` | `[]` | cookie list for visitors (chapter 9) |
| `Translations` | `[]` | texts for other languages of the website (`ConsentTextTranslation`, chapter 12.1); the main texts above apply to the default language |

New properties have default values in their initializers, so settings saved by an older version of the module load without a migration.

## 4. Insertion into pages

`ConsentBannerInjectionFilter` (`IAsyncResultFilter`, registered via `MvcOptions.Filters.AddService`) applies
if the result is a `ViewResult` or `PageResult`, the request is not in the admin (`AdminAttribute.IsApplied`),
it is not a PV.LivePreview preview (`HttpContext.Items["PV.LivePreview.IsRendering"]`), the module has not inserted
anything yet (`Items["PV.GoogleConsent2Module.ConsentInjected"]`) and `EnableConsentMode` is enabled. Then:

1. `RegisterHeadScript`: inline block from `ConsentService.GenerateConsentScriptAsync()` – `dataLayer`, `gtag()`,
   `gtag('consent', 'default', …)` (all optional ones `denied`) and `window.ConsentConfig`.
2. `RegisterResource("script", "PV-ConsentManager").AtFoot()` and the `PV-ConsentBanner` style.
3. `RegisterFootScript`: inert `<template>` elements of third-party services (`ThirdPartyScriptBuilder.BuildTemplates`).
4. The `PV_GoogleConsent2Module_ConsentBanner` shape into the `Content` zone (position `after`), which renders
   `ConsentBannerViewComponent`.

The theme layout therefore must contain `<resources type="HeadScript" />`, `<resources type="Stylesheet" />`,
`<resources type="FootScript" />` and render the Content zone (`RenderBodyAsync()`). The view component is not invoked
from the layout, otherwise the banner would be rendered twice.

### Suppressing Google tag insertion by OrchardCore.Google

`GoogleTagManagerFilter` and `GoogleAnalyticsFilter` from OrchardCore.Google insert the tag into every front-end page.
They respect only `ITrackingConsentFeature.CanTrack`, which the module sets only with `ProvideTrackingConsent`
and based on advertising consent (because of Meta Pixel). Without further intervention, GTM/GA would load before consent,
or twice after advertising consent.

`GoogleTagGuardMvcOptionsSetup` (`IPostConfigureOptions<MvcOptions>`, runs after all `Configure` calls) therefore
replaces these filters in `MvcOptions.Filters` (it finds them by full type name, without a reference to OrchardCore.Google)
with the `GoogleTagGuardFilter` wrapper. With `EnableConsentMode`, the wrapper does not run the original filter. With Consent Mode
disabled, it creates the original filter via `ActivatorUtilities` and calls it. The tag is then loaded only by `consent-manager.js` according to
`GetEffectiveGoogleTagIdAsync()` (custom ID → GTM `ContainerID` → GA `TrackingID`). When upgrading OC, verify that
the filter type names (`GoogleTagGuardMvcOptionsSetup.GuardedFilterTypes`) have not changed.

### `window.ConsentConfig`

| Key | Contents |
| --- | --- |
| `currentConsent` | valid state from the server (`GetCurrentConsentStateAsync`), otherwise the default (all optional ones `false`) |
| `consentRevision` | effective policy version (chapter 5) |
| `serviceCookies` | cookies of third-party services to delete after withdrawal (may end with `*`) |
| `googleTagId` | effective Google tag ID |
| `endpoint` | `<PathBase>/api/consent/update` |
| `cookieName`, `cookiePath` | `user_consent`, `PathBase` or `/` |
| `consentValidityMonths`, `rejectionValidityMonths` | validity of the choice in months |
| `serverTracking` | `ProvideTrackingConsent` (reload after advertising consent is granted) |

## 5. Consent, validity and the `user_consent` cookie

The cookie contains the `ConsentState` JSON in camelCase (URL-encoded): five optional flags (`analyticsStorage`,
`adStorage`, `adUserData`, `adPersonalization`, `personalizationStorage`), the essential `functionalityStorage`
and `securityStorage`, `timestamp`, `consentVersion`, `consentId` (GUID) and `action`. Older cookies in PascalCase
are still read.

The choice is valid if both of the following hold:

- `consentVersion` equals the **effective policy version** = `ConsentRevision` + `-` + the first 8 hex characters of the SHA-256
  of the sorted list of services (`GetEffectiveConsentRevisionAsync`). Adding or removing a service therefore automatically
  requests new consent.
- the validity has not expired: `timestamp` + `ConsentValidityMonths` if at least one optional category is granted,
  otherwise `timestamp` + `RejectionValidityMonths` (`ConsentService.GetExpiry`, in JS `expiryOf` with the same
  arithmetic as `DateTimeOffset.AddMonths`).

Validity is checked against `timestamp`, not only against the cookie expiration, so shortening it in the settings also applies to
previously stored choices. The cookie is written by `consent-manager.js` (Max-Age = remaining validity) and again by the server
with a Set-Cookie header in the response to `api/consent/update`. Reason: Safari (ITP) shortens cookies written by a script
to 7 days, so the banner would be shown again after a rejection sooner than in 6 months. The server cookie has the same path,
`SameSite=Lax`, `Secure` on HTTPS and is not `HttpOnly` (JS reads it).

### `consent-manager.js`

- `init`: with a valid choice it calls `applyConsent`, otherwise it shows the banner. A URL with the `#nastaveni-cookies` or
  `#cookie-settings` anchor opens the cookie settings.
- Control via the `data-consent-action` attribute: `accept-all`, `reject-all`, `open-settings`, `close-settings`,
  `save-settings`. The settings are also opened by clicking a link whose `href` ends with `#nastaveni-cookies` or `#cookie-settings`.
- `updateConsent(state, action)`: fills in `consentId` (keeps the original one), `consentVersion`, `timestamp`, `action`,
  stores the cookie, calls `gtag('consent', 'update', …)`, activates scripts, raises the `pv-consent-change` event
  (`detail.state`, `detail.previous`) and sends the choice to the server (`fetch` with `keepalive`).
- When previously granted consent is removed, it deletes tracking cookies (Google, Meta, `serviceCookies`) for the domain
  and parent domains, and if any script has already run, it reloads the page after 300 ms.
- `revokeConsent()`: records the `withdraw` action (only if a consent ID exists), deletes the consent cookie
  and tracking cookies and shows the banner.
- `renderConsentStatus()`: fills in `#consent-status` in the cookie settings (consent ID, date of choice, end of validity).
- The Google tag (`gtag/js` or `gtm.js`) is loaded only upon consent to one of the optional categories.
- Scripts subject to consent: `<template data-consent-category="analytics|advertising|personalization">`
  and `<script type="text/plain" data-consent-category="…">`. They are activated sequentially, services first
  (`data-consent-service`), then other blocks; an external script is loaded before the dependent code runs.

Public API for templates: `window.ConsentManager.showConsentModal()`, `.revokeConsent()`, `.currentConsent`.

## 6. Consent records (proof under Art. 7(1) GDPR)

### API `POST api/consent/update`

`ConsentController` (`[ApiController]`, `[IgnoreAntiforgeryToken]`, `[RequestSizeLimit(4096)]`):

1. Limit of 20 requests per 10 minutes per IP address (`IMemoryCache`, in process memory only), otherwise `429`.
2. `ConsentService.UpdateConsentStateAsync` normalizes the choice: essential storages `true`, server time,
   an invalid `ConsentId` is replaced with a new GUID, an unknown action with `custom`, for `withdraw` all
   optional flags are reset. It writes a log line (`ILogger`, Information) and with `RecordConsents` stores a `ConsentRecord`.
3. If the choice is not a withdrawal and the version matches the effective policy version, it sets the `user_consent` cookie (Set-Cookie).
4. Returns `204`, on error `500` (details only in the log).

No antiforgery token is required: the visitor can write the cookie themselves anyway, and a forged record has no other
value than a real click.

### Data

- `ConsentRecord` document (default YesSql collection): `ConsentId`, `CreatedUtc`, `ExpiresUtc` (for a withdrawal
  = `CreatedUtc`), `Action`, `ConsentVersion`, five optional flags and `Services` (snapshot of services in the form
  `category: name`). No IP address, user agent or other personal data.
- Index `ConsentRecordIndex : MapIndex`: `ConsentId` (36), `CreatedUtc`, `Action` (16). SQL indexes
  `IDX_ConsentRecord_ConsentId (DocumentId, ConsentId, CreatedUtc)` and `IDX_ConsentRecord_CreatedUtc (DocumentId, CreatedUtc)`.
- `Migrations.Create` (version 1) creates the index table. It runs automatically after the tenant starts with the module enabled.
- `IConsentRecordStore`: `AddAsync` (`SaveChangesAsync` immediately), `QueryAsync` (filter by ID and period, sorted
  newest first, paging, total count), `DeleteOlderThanAsync` (batches of 500).

### Cleanup

`ConsentRecordCleanupBackgroundTask` (schedule `30 3 * * *`) deletes records older than `RecordRetentionMonths`.
The schedule can be changed in **Tools → Background Tasks**.

### Administration

- `Views/Admin/Index.cshtml` is a single form split into tabs (General, Banner, Services and scripts, Cookie list
  and controller, Validity and records). The tabs are switched by a custom inline script, not Bootstrap JS: it remembers the last
  tab in `sessionStorage` (key `pv-consent-settings-tab`, after POST/redirect it returns to the same tab), respects
  `#general|banner|services|cookies|records` in the URL and on the `invalid` event switches to the tab with the invalid field
  (otherwise the browser would silently block the submission). The warning icon on a tab is computed on the server (missing Tag ID,
  Meta Pixel without consent, missing cookies or controller). Field names and model binding have not changed with the split.
- `AdminController.Records(consentId, from, to, page)`: 50 records per page; dates from the form are in the server's local
  time and are converted to UTC, `to` includes the whole day.
- `AdminController.ExportRecords(...)`: CSV in UTF-8 with BOM, `;` separator, times in UTC (ISO 8601), at most
  100,000 rows (`MaxExportRecords`). Text values starting with `= + - @` get a `'` prefix (protection against
  formulas in Excel).

## 7. Third-party services

`ConsentSettings.ThirdPartyServices` – type `clarity`, `sklik` or `custom`, name, category, ID (presets),
custom code (max. 20,000 characters) and cookies to delete after withdrawal. Presets have a fixed category
(Clarity = analytics, Sklik = advertising) and an ID validated by the regex `^[A-Za-z0-9_-]{1,64}$`.

- **Clarity:** loaded with analytics consent, the state is passed via `clarity('consentv2', …)`, on withdrawal
  `clarity('consent', false)`. Default cookies `_clck, _clsk`.
- **Sklik (SEM):** `https://l.seznam.cz/sul.js?id=…`, `SEM('updateConsent', …)` before `SEM('track', 'PageView')`.
  Default cookies `sid, udid`. Conversions are placed in the template inside `<template data-consent-category="advertising">`.
- **Custom code:** inserted unchanged into a `<template>`, runs after consent to the category.

The `ManageGoogleConsentSettings` permission is therefore marked as security critical.

## 8. Meta Pixel and `ITrackingConsentFeature`

With `ProvideTrackingConsent`, `TrackingConsentMiddleware` sets for each request
`ITrackingConsentFeature` with `CanTrack` = valid advertising consent (`AdStorage`). It does not overwrite a feature set by another
component. `FacebookPixelFilter` from OrchardCore.Facebook then inserts the pixel only with `CanTrack`. After advertising
consent is granted, the page reloads, because the pixel is inserted by the server. Alternative without code: the pixel as a tag
in GTM requiring `ad_storage`. The admin shows a warning when `OrchardCore.Facebook.Pixel` is enabled
and `ProvideTrackingConsent` is disabled.

## 9. Information obligation

- The cookie settings (modal window) show the controller identification (`ControllerInfo`), a text about withdrawal,
  for each category its services and a collapsible table of cookies (`<details>`: name, who sets the cookie, purpose,
  expiry) from `CookieDeclarations`, a link to the policy and the consent status (ID, date, validity).
- `CookieCatalog.GetSuggestionsAsync` suggests items based on the enabled services: `user_consent`,
  `orchantiforgery_*`, `orchauth_*`, `_ga` and `_ga_*` (G- and GTM), `_gcl_*` (AW- and GTM), `_fbp` and `_fbc`
  (Meta Pixel with `ProvideTrackingConsent`), `_clck` and `_clsk` (Clarity), `sid` and `udid` (Sklik, without expiry –
  Seznam does not state it in its help) and cookies of custom services (without purpose and expiry). The texts are localized.
- In the admin, the "Add suggested cookies" button adds only missing items (by name, the suggestion JSON is
  in the page). `GetMissingAsync` shows a notice about cookies of enabled services that are missing from the list.
- On save, `NormalizeCookies` skips rows without a name and duplicates, trims lengths and saves incomplete rows (without
  controller, purpose or expiry) with a warning.

## 10. Permissions, menu and resources

- Permission `ManageGoogleConsentSettings` ("Manage Google Consent Mode Settings"), security critical,
  Administrator stereotype. It protects the settings, the consent records and the export.
- Menu: **Settings → Integrations → Google Consent Mode v2** (`AdminMenu`, `LocalNav`). The consent records
  (`Admin/Records`) are available via a button on the settings page.
- Resources: `PV-ConsentManager` (`~/PV.GoogleConsent2Module/js/consent-manager.js`) and `PV-ConsentBanner`
  (`~/PV.GoogleConsent2Module/css/consent-banner.css`), version 3.0.1. The files are not in `bundleconfig.json`.

## 11. Theme integration

Apart from `<resources>` in the layout (chapter 4), the theme only needs a link through which the visitor can open the cookie
settings at any time (withdrawing consent must be as easy as giving it). For example in the footer:

```html
<a href="#nastaveni-cookies" data-consent-action="open-settings">Cookie settings</a>
```

Show the link only when the `PV.GoogleConsent2Module` feature is enabled (e.g. via `IShellFeaturesManager`),
otherwise it would open nothing. The same link can also be placed in the text of the privacy policy page.

## 12. Localization

The source is `Localization/cs/PV.GoogleConsent2Module.cs.po`. However, OrchardCore loads translations from the
`Localization` folder of the host application, so **the file needs to be copied** to
`<web>/Localization/cs/PV.GoogleConsent2Module.cs.po`, also after every change. The file has CRLF line endings and no BOM. The keys are English `msgid` with a context
(`msgctxt`) by type or view. Banner texts go through `ConsentLocalizationService` (context of this service,
general texts via `GetText`), the cookie list suggestion through the `CookieCatalog` context.

For languages other than Czech, the `.po` file is stored in `Localization/<language>/PV.GoogleConsent2Module.<language>.po` and is likewise
copied to `<web>/Localization/<language>/`. Without it, the module's default texts are shown as the `msgid` keys
(in English), which is enough for English.

### 12.1 Texts by page language

The page language is determined by OrchardCore (for content by `LocalizationPart` and the website's localization settings). `ConsentBannerViewComponent`
calls `ConsentTextLocalizer.Localize(settings, CultureInfo.CurrentUICulture.Name, default culture from RequestLocalizationOptions)`:

- **Default language of the website:** unchanged, the main texts of the settings apply.
- **Other language:** the translation is looked up by the exact culture, otherwise by the two-letter language (`en-GB` finds `en-US`).
  A copy of the settings is returned (the stored settings do not change):
  - `BannerText` and button texts from the translation; empty = the module's default texts from the `.po` file (Czech overrides from the main
    settings are not carried over to another language).
  - `PrivacyPolicyUrl` and `ControllerInfo` from the translation only when filled in, otherwise the main values remain.
  - For cookies, the filled-in `Provider`, `Purpose`, `Expiry` are overridden by `Name`; categories and the cookie list
    remain shared by all languages.
  - A cookie detail without a translation that matches the `CookieCatalog` suggestion in the default language (the administrator has not
    changed it after "Add suggested cookies") is replaced with the same detail of the suggestion in the page language. For this, the view component
    calls `ICookieCatalog.GetSuggestionsAsync(CultureInfo)` for the default language and the page language (the method temporarily switches
    `CurrentUICulture`). The comparison is exact (after trimming whitespace); a modified detail stays until it is translated.
    The suggestion covers only enabled services and, for `user_consent`, the current validity of consent and rejection.
- A language without a translation gets the module's default texts and the main link, controller and cookies.

The admin (the **Languages** tab, only when the website supports multiple languages) offers the supported UI cultures except the default one.
`AdminController.NormalizeTranslations` keeps only these cultures, sanitizes `BannerText`, trims lengths as for the main
texts, validates the link via `NormalizePrivacyPolicyUrl` (an invalid one is discarded with a warning), for cookies keeps only names
from the main list and does not store empty translations. Translations of languages that were not shown in the form (the language was
removed from the website) stay stored in case the language returns.

Consent choices, the policy version, the records and the `user_consent` cookie are shared by all languages: consent given
on a Czech page also applies on an English one.

## 13. Known limitations and decisions

- **Basic Consent Mode:** without consent, Google tags are not loaded at all, so Google does not receive even cookieless pings.
- **The request limit** on `api/consent/update` is only in process memory and is not shared across multiple servers.
- **Withdrawal** via `revokeConsent()` is recorded only with an existing consent ID.
- **Loaded scripts cannot be stopped:** after consent is removed, the page reloads. Cookies on the provider's domain
  (e.g. clarity.ms, seznam.cz) cannot be deleted from the website.
- **The cookie list** is the administrator's responsibility; the suggestion may not match the current behaviour of the providers.
- **Times in the records:** the records page shows the server's local time, not the website's time zone; the CSV contains UTC.

## 14. Build and verification

```powershell
dotnet build PV.GoogleConsent2Module.csproj
```

The module runs in the OrchardCore host application that references it.

### Publishing to nuget.org

Pushing a tag `v<version>` runs `.github/workflows/publish.yml`, which packs the module and uploads it to nuget.org:

```shell
git tag v3.0.1.1
git push origin v3.0.1.1
```

- The tag must match `<Version>` in the csproj, optionally with a fourth number for the package revision. Only the
  package version uses that number; the csproj, manifest and resources keep the OrchardCore version.
- The package ID is `PatrikVolka.OrchardCore.GoogleConsent2`, because the `PV.` prefix is reserved on nuget.org. The assembly and
  the feature ID stay `PV.GoogleConsent2Module`. `build/PatrikVolka.OrchardCore.GoogleConsent2.props` registers the module in the host
  application; without it, the module would not appear in Features. Its name must match the package ID.
- A published version cannot be overwritten. Use a higher fourth number for every further release.
- Sign-in uses nuget.org Trusted Publishing (workflow file `publish.yml`) and the repository secret `NUGET_USER`
  with the nuget.org profile name.
- `PACKAGE.md` is the readme shown on nuget.org. Its links must be absolute.

### Manual verification

There are no test projects; changes are verified manually:

1. In the settings, fill in the controller, add the suggested cookies and save. The missing cookies notice disappears.
2. On the website in a private window, "Reject all": after reloading, the banner is not shown, the `user_consent` cookie expires
   in 6 months (DevTools → Application → Cookies). "Accept all": expiry 12 months, the Google tag loads.
3. The "Cookie settings" link in the footer opens the settings with cookie tables and the consent ID.
4. Records appear in **Consent records**, searching by ID and the CSV export work.
5. Changing the policy version or adding a service: the banner is shown again.
6. With the en-US culture added: on the **Languages** tab, fill in an English text and the link `/en/…`, save. On an English
   page (`/en`) the banner has English text and buttons, the cookie settings have English details; the Czech page has not changed.
