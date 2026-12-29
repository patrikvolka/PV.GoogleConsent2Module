# PV.GoogleConsent2Module – dokumentace pro vývojáře

[English](README.md) · **Čeština**

[![Verze na NuGetu](https://img.shields.io/nuget/v/PatrikVolka.OrchardCore.GoogleConsent2?label=NuGet)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2)
[![Stažení z NuGetu](https://img.shields.io/nuget/dt/PatrikVolka.OrchardCore.GoogleConsent2?label=NuGet%20downloads)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2)
[![Licence: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Balíček NuGet:** [`PatrikVolka.OrchardCore.GoogleConsent2`](https://www.nuget.org/packages/PatrikVolka.OrchardCore.GoogleConsent2) · **Stránka modulu:** [patrik-volka.cz](https://patrik-volka.cz/portfolio/modul-google-consent-mode-v2)

`PV.GoogleConsent2Module` a `PatrikVolka.OrchardCore.GoogleConsent2` je stejný modul: první je název projektu a ID funkce v Orchard Core, druhý ID balíčku na nuget.org, kde je předpona `PV.` rezervovaná. Modul je zdarma pod licencí MIT a nepotřebuje licenční klíč.

Modul OrchardCore 3.0.1 (.NET 10) pro správu souhlasu s cookies. Na každou front-end stránku vkládá lištu
a nastavení cookies, nastavuje Google Consent Mode v2 a skripty Googlu, Meta Pixelu a služeb třetích stran
(Microsoft Clarity, Seznam Sklik, vlastní kód) spouští až po souhlasu s jejich kategorií. Hlídá platnost
souhlasu podle doporučení ÚOOÚ, eviduje volby návštěvníků jako doklad o souhlasu a zobrazuje seznam cookies.

Uživatelský návod pro administrátora je v [NAVOD.md](NAVOD.md) (anglicky v [GUIDE.md](GUIDE.md)).

---

## Instalace

Z NuGetu:

```shell
dotnet add package PatrikVolka.OrchardCore.GoogleConsent2
```

Pak pokračujte krokem 3 níže. Pokud chcete místo balíčku použít zdrojový kód:

1. Naklonujte nebo zkopírujte repozitář do řešení OrchardCore, např. vedle webového projektu.
2. Přidejte projekt do řešení a odkažte na něj z webového (hostitelského) projektu:

   ```xml
   <ProjectReference Include="..\PV.GoogleConsent2Module\PV.GoogleConsent2Module.csproj" />
   ```

3. Zkopírujte `Localization/cs/PV.GoogleConsent2Module.cs.po` do `Localization/cs/` hostitelské aplikace (kap. 12).
4. Spusťte web a v **Nástroje → Funkce** zapněte **Google Consent Mode v2** (kategorie Analytics).
5. Pokračujte nastavením podle [NAVOD.md](NAVOD.md).

## 1. Feature a závislosti

| | |
| --- | --- |
| Feature ID | `PV.GoogleConsent2Module` |
| Název / kategorie | Google Consent Mode v2 / Analytics |
| Závislosti v manifestu | `OrchardCore.Settings`, `OrchardCore.Resources` |
| Volitelně | `OrchardCore.Google` (Tag Manager / Analytics: modul převezme jejich `ContainerID` / `TrackingID` a jejich vlastní vkládání potlačí, viz kap. 4), `OrchardCore.Facebook.Pixel` (řízení přes `ITrackingConsentFeature`) |
| Licence | MIT, modul je samostatný a nemá jiné závislosti než OrchardCore |
| NuGet | `OrchardCore.*` 3.0.1: ContentManagement, DisplayManagement, Localization, Module.Targets, Resources, Settings |

Verze modulu se drží verze OrchardCore (`<Version>` v csproj, `Version` v `Manifest.cs`, `SetVersion` u resources).
Po změnách v modulu se nezvedá.

## 2. Struktura projektu

| Cesta | Obsah |
| --- | --- |
| `Startup.cs` | registrace služeb, migrace, indexu, background tasku, result filtru a middleware |
| `Manifest.cs`, `AdminMenu.cs`, `Permissions.cs` | manifest, položka menu, oprávnění |
| `ResourceManagementOptionsConfiguration.cs` | skript `PV-ConsentManager` a styl `PV-ConsentBanner` |
| `Models/ConsentSettings.cs` | nastavení v site settings (kap. 3) |
| `Models/ConsentState.cs` | volba návštěvníka (obsah cookie `user_consent`), akce `accept-all`, `reject-all`, `custom`, `withdraw` |
| `Models/ThirdPartyService.cs` | služba třetí strany (Clarity, Sklik, vlastní) |
| `Models/CookieDeclaration.cs` | položka seznamu cookies pro návštěvníky |
| `Models/ConsentRecord.cs`, `Indexes/ConsentRecordIndex.cs`, `Migrations.cs` | záznam evidence souhlasů, jeho `MapIndex` a migrace |
| `Models/ConsentBannerViewModel.cs` | data pro lištu a nastavení cookies |
| `Services/ConsentService.cs` | nastavení, stav souhlasu, platnost, efektivní verze zásad, záznam volby, inline skript do `<head>` |
| `Services/ConsentRecordStore.cs` | ukládání, vyhledání a mazání záznamů souhlasu (YesSql) |
| `Services/CookieCatalog.cs` | návrh seznamu cookies podle zapnutých služeb |
| `Services/ThirdPartyScriptBuilder.cs` | kód předvoleb Clarity a Sklik, inertní `<template>` služeb |
| `Services/ConsentLocalizationService.cs` | lokalizované texty lišty s přepsáním z nastavení |
| `Services/ConsentTextLocalizer.cs` | výběr textů lišty, odkazu, správce a údajů cookies podle jazyka stránky (kap. 12.1) |
| `Models/ConsentTextTranslation.cs` | překlad textů pro jeden jazyk (`ConsentTextTranslation`, `CookieTextTranslation`) |
| `Services/TrackingConsentFeature.cs`, `Middleware/TrackingConsentMiddleware.cs` | `ITrackingConsentFeature` podle reklamního souhlasu (kap. 8) |
| `Filters/ConsentBannerInjectionFilter.cs` | vložení skriptů a lišty do front-end stránek (kap. 4) |
| `Filters/GoogleTagGuardFilter.cs` | potlačení vkládání Google tagu z OrchardCore.Google při zapnutém Consent Mode (kap. 4) |
| `ViewComponents/ConsentViewComponents.cs` | `ConsentBannerViewComponent` |
| `BackgroundTasks/ConsentRecordCleanupBackgroundTask.cs` | denní mazání starých záznamů souhlasu |
| `Controllers/ConsentController.cs` | veřejné API `POST api/consent/update` |
| `Controllers/AdminController.cs` | nastavení, evidence souhlasů, export CSV |
| `Views/Shared/Components/ConsentBanner/Default.cshtml` | lišta, nastavení cookies (modální okno), plovoucí tlačítko |
| `Views/PV_GoogleConsent2Module_ConsentBanner.cshtml` | shape, který volá view component |
| `Views/Admin/Index.cshtml`, `Views/Admin/Records.cshtml` | formulář nastavení, evidence souhlasů |
| `wwwroot/js/consent-manager.js`, `wwwroot/css/consent-banner.css` | logika souhlasu v prohlížeči a styly (bez minifikace) |
| `Localization/cs/PV.GoogleConsent2Module.cs.po` | zdroj překladů (kap. 12) |

## 3. Nastavení (`ConsentSettings`)

Uloženo v site settings pod klíčem `ConsentSettings` (`site.Properties["ConsentSettings"]`, `System.Text.Json`).
`ConsentService` ho načte jednou za požadavek (scoped cache). Uložení nevyžaduje restart tenantu.
`AdminController.IndexPost` přebírá jen editovatelná pole a každé ověří nebo ořízne na povolený rozsah.

| Vlastnost | Výchozí | Význam |
| --- | --- | --- |
| `EnableConsentMode` | `true` | vkládat lištu a skripty na web |
| `GoogleTagId` | `""` | `G-…`, `AW-…` nebo `GTM-…`; prázdné = `ContainerID` z `GoogleTagManagerSettings`, jinak `TrackingID` z `GoogleAnalyticsSettings` (OrchardCore.Google) |
| `WaitForUpdateTimeout` | `500` | `wait_for_update` ve výchozím stavu Consent Mode, 100–2000 ms |
| `FunctionalityStorageDefault`, `SecurityStorageDefault` | `true` | výchozí stav nezbytných úložišť (v UI se neupravují) |
| `BannerText`, `AcceptButtonText`, `RejectButtonText`, `SettingsButtonText` | `""` | přepsání lokalizovaných textů; `BannerText` je HTML, sanitizuje se (`IHtmlSanitizerService`) |
| `BannerPosition` | `bottom` | `bottom` / `top` |
| `ShowDetailsModal` | `true` | nastavení cookies s kategoriemi (bez něj otevření nastavení zobrazí jen lištu) |
| `ShowFloatingButton`, `FloatingButtonPosition` | `true`, `bottom-left` | plovoucí tlačítko pro otevření nastavení |
| `ConsentRevision` | `1.0` | verze zásad, max. 32 znaků; změna = nový souhlas od všech |
| `PrivacyPolicyUrl` | `""` | `http(s)://…` nebo cesta `/…` (dostane prefix tenantu); jiné hodnoty se odmítnou |
| `ProvideTrackingConsent` | `false` | poskytovat `ITrackingConsentFeature` (kap. 8) |
| `ThirdPartyServices` | `[]` | služby třetích stran (kap. 7) |
| `ConsentValidityMonths` | `12` | platnost uděleného souhlasu, 1–12 (`MaxConsentValidityMonths`) |
| `RejectionValidityMonths` | `6` | platnost odmítnutí, 6–24 (`MinRejectionValidityMonths`, `MaxRejectionValidityMonths`) |
| `RecordConsents` | `true` | ukládat volby do evidence (kap. 6) |
| `RecordRetentionMonths` | `36` | doba uchování záznamů, 12–120 |
| `ControllerInfo` | `""` | identifikace správce zobrazená v nastavení cookies, max. 500 znaků |
| `CookieDeclarations` | `[]` | seznam cookies pro návštěvníky (kap. 9) |
| `Translations` | `[]` | texty pro další jazyky webu (`ConsentTextTranslation`, kap. 12.1); hlavní texty výše platí pro výchozí jazyk |

Nové vlastnosti mají výchozí hodnoty v inicializátorech, takže nastavení uložené starší verzí modulu se načte bez migrace.

## 4. Vkládání do stránek

`ConsentBannerInjectionFilter` (`IAsyncResultFilter`, registrovaný přes `MvcOptions.Filters.AddService`) se uplatní,
pokud výsledek je `ViewResult` nebo `PageResult`, požadavek není v administraci (`AdminAttribute.IsApplied`),
není to náhled PV.LivePreview (`HttpContext.Items["PV.LivePreview.IsRendering"]`), modul ještě nic nevložil
(`Items["PV.GoogleConsent2Module.ConsentInjected"]`) a `EnableConsentMode` je zapnuté. Pak:

1. `RegisterHeadScript`: inline blok z `ConsentService.GenerateConsentScriptAsync()` – `dataLayer`, `gtag()`,
   `gtag('consent', 'default', …)` (vše volitelné `denied`) a `window.ConsentConfig`.
2. `RegisterResource("script", "PV-ConsentManager").AtFoot()` a styl `PV-ConsentBanner`.
3. `RegisterFootScript`: inertní `<template>` služeb třetích stran (`ThirdPartyScriptBuilder.BuildTemplates`).
4. Shape `PV_GoogleConsent2Module_ConsentBanner` do zóny `Content` (pozice `after`), který vykreslí
   `ConsentBannerViewComponent`.

Téma proto musí v layoutu mít `<resources type="HeadScript" />`, `<resources type="Stylesheet" />`,
`<resources type="FootScript" />` a vykreslovat zónu Content (`RenderBodyAsync()`). View component se z layoutu
nevolá, jinak by se lišta vykreslila dvakrát.

### Potlačení vkládání Google tagu z OrchardCore.Google

`GoogleTagManagerFilter` a `GoogleAnalyticsFilter` z OrchardCore.Google vkládají tag do každé front-end stránky.
Respektují jen `ITrackingConsentFeature.CanTrack`, a ten modul nastavuje pouze při `ProvideTrackingConsent`
a podle reklamního souhlasu (kvůli Meta Pixelu). Bez dalšího zásahu by se tak GTM/GA načetl před souhlasem,
případně po reklamním souhlasu dvakrát.

`GoogleTagGuardMvcOptionsSetup` (`IPostConfigureOptions<MvcOptions>`, běží po všech `Configure`) proto
v `MvcOptions.Filters` nahradí tyto filtry (hledá je podle plného názvu typu, bez reference na OrchardCore.Google)
obalem `GoogleTagGuardFilter`. Ten při `EnableConsentMode` původní filtr nespustí. Při vypnutém Consent Mode
vytvoří původní filtr přes `ActivatorUtilities` a zavolá ho. Tag pak načítá jen `consent-manager.js` podle
`GetEffectiveGoogleTagIdAsync()` (vlastní ID → `ContainerID` GTM → `TrackingID` GA). Při upgradu OC ověřit, že
se názvy typů filtrů (`GoogleTagGuardMvcOptionsSetup.GuardedFilterTypes`) nezměnily.

### `window.ConsentConfig`

| Klíč | Obsah |
| --- | --- |
| `currentConsent` | platný stav ze serveru (`GetCurrentConsentStateAsync`), jinak výchozí (vše volitelné `false`) |
| `consentRevision` | efektivní verze zásad (kap. 5) |
| `serviceCookies` | cookies služeb třetích stran ke smazání po odvolání (smí končit `*`) |
| `googleTagId` | efektivní ID Google tagu |
| `endpoint` | `<PathBase>/api/consent/update` |
| `cookieName`, `cookiePath` | `user_consent`, `PathBase` nebo `/` |
| `consentValidityMonths`, `rejectionValidityMonths` | platnost volby v měsících |
| `serverTracking` | `ProvideTrackingConsent` (po udělení reklamního souhlasu reload) |

## 5. Souhlas, platnost a cookie `user_consent`

Cookie obsahuje JSON `ConsentState` v camelCase (URL-encoded): pět volitelných příznaků (`analyticsStorage`,
`adStorage`, `adUserData`, `adPersonalization`, `personalizationStorage`), nezbytné `functionalityStorage`
a `securityStorage`, `timestamp`, `consentVersion`, `consentId` (GUID) a `action`. Starší cookies v PascalCase
se stále čtou.

Volba platí, pokud současně:

- `consentVersion` se rovná **efektivní verzi zásad** = `ConsentRevision` + `-` + prvních 8 hex znaků SHA-256
  seřazeného seznamu služeb (`GetEffectiveConsentRevisionAsync`). Přidání nebo odebrání služby tak automaticky
  vyžádá nový souhlas.
- neuplynula platnost: `timestamp` + `ConsentValidityMonths`, pokud je udělena aspoň jedna volitelná kategorie,
  jinak `timestamp` + `RejectionValidityMonths` (`ConsentService.GetExpiry`, v JS `expiryOf` se stejnou
  aritmetikou jako `DateTimeOffset.AddMonths`).

Platnost se kontroluje podle `timestamp`, ne jen podle expirace cookie, takže zkrácení v nastavení platí i pro
dříve uložené volby. Cookie zapisuje `consent-manager.js` (Max-Age = zbývající platnost) a znovu server
hlavičkou Set-Cookie v odpovědi na `api/consent/update`. Důvod: Safari (ITP) zkracuje cookies zapsané skriptem
na 7 dní, takže by se lišta po odmítnutí zobrazila dřív než za 6 měsíců. Serverová cookie má stejnou cestu,
`SameSite=Lax`, `Secure` na HTTPS a není `HttpOnly` (čte ji JS).

### `consent-manager.js`

- `init`: s platnou volbou zavolá `applyConsent`, jinak zobrazí lištu. URL s kotvou `#nastaveni-cookies` nebo
  `#cookie-settings` otevře nastavení cookies.
- Ovládání atributem `data-consent-action`: `accept-all`, `reject-all`, `open-settings`, `close-settings`,
  `save-settings`. Nastavení otevře také klik na odkaz, jehož `href` končí `#nastaveni-cookies` nebo `#cookie-settings`.
- `updateConsent(state, action)`: doplní `consentId` (zachová původní), `consentVersion`, `timestamp`, `action`,
  uloží cookie, zavolá `gtag('consent', 'update', …)`, aktivuje skripty, vyvolá událost `pv-consent-change`
  (`detail.state`, `detail.previous`) a odešle volbu na server (`fetch` s `keepalive`).
- Při odebrání dříve uděleného souhlasu smaže sledovací cookies (Google, Meta, `serviceCookies`) pro doménu
  i nadřazené domény a pokud už běžel některý skript, po 300 ms stránku znovu načte.
- `revokeConsent()`: zaznamená akci `withdraw` (jen pokud existuje ID souhlasu), smaže cookie se souhlasem
  i sledovací cookies a zobrazí lištu.
- `renderConsentStatus()`: v nastavení cookies vyplní `#consent-status` (ID souhlasu, datum volby, konec platnosti).
- Google tag (`gtag/js` nebo `gtm.js`) se načte až při souhlasu s některou volitelnou kategorií.
- Skripty podléhající souhlasu: `<template data-consent-category="analytics|advertising|personalization">`
  a `<script type="text/plain" data-consent-category="…">`. Aktivují se postupně, nejdřív služby
  (`data-consent-service`), pak ostatní bloky; externí skript se načte dřív, než se spustí navazující kód.

Veřejné API pro šablony: `window.ConsentManager.showConsentModal()`, `.revokeConsent()`, `.currentConsent`.

## 6. Evidence souhlasů (doklad podle čl. 7 odst. 1 GDPR)

### API `POST api/consent/update`

`ConsentController` (`[ApiController]`, `[IgnoreAntiforgeryToken]`, `[RequestSizeLimit(4096)]`):

1. Limit 20 požadavků za 10 minut na IP adresu (`IMemoryCache`, jen v paměti procesu), jinak `429`.
2. `ConsentService.UpdateConsentStateAsync` volbu normalizuje: nezbytná úložiště `true`, čas serveru,
   neplatné `ConsentId` nahradí novým GUID, neznámou akci nahradí `custom`, u `withdraw` vynuluje všechny
   volitelné příznaky. Zapíše řádek do logu (`ILogger`, Information) a při `RecordConsents` uloží `ConsentRecord`.
3. Pokud volba není odvolání a verze odpovídá efektivní verzi zásad, nastaví cookie `user_consent` (Set-Cookie).
4. Vrací `204`, při chybě `500` (detail jen v logu).

Antiforgery token se nevyžaduje: cookie si návštěvník stejně může zapsat sám a podvržený záznam nemá jinou
hodnotu než skutečný klik.

### Data

- Dokument `ConsentRecord` (výchozí kolekce YesSql): `ConsentId`, `CreatedUtc`, `ExpiresUtc` (u odvolání
  = `CreatedUtc`), `Action`, `ConsentVersion`, pět volitelných příznaků a `Services` (snímek služeb ve tvaru
  `kategorie: název`). Žádná IP adresa, user agent ani jiný osobní údaj.
- Index `ConsentRecordIndex : MapIndex`: `ConsentId` (36), `CreatedUtc`, `Action` (16). SQL indexy
  `IDX_ConsentRecord_ConsentId (DocumentId, ConsentId, CreatedUtc)` a `IDX_ConsentRecord_CreatedUtc (DocumentId, CreatedUtc)`.
- `Migrations.Create` (verze 1) vytvoří tabulku indexu. Spustí se automaticky po startu tenantu se zapnutým modulem.
- `IConsentRecordStore`: `AddAsync` (hned `SaveChangesAsync`), `QueryAsync` (filtr ID a období, řazení
  od nejnovějších, stránkování, celkový počet), `DeleteOlderThanAsync` (dávky po 500).

### Úklid

`ConsentRecordCleanupBackgroundTask` (rozvrh `30 3 * * *`) maže záznamy starší než `RecordRetentionMonths`.
Rozvrh lze změnit v **Nástroje → Úlohy na pozadí**.

### Administrace

- `Views/Admin/Index.cshtml` je jeden formulář rozdělený do záložek (Obecné, Lišta, Služby a skripty, Seznam cookies
  a správce, Platnost a evidence). Záložky přepíná vlastní inline skript, ne Bootstrap JS: pamatuje si poslední
  záložku v `sessionStorage` (klíč `pv-consent-settings-tab`, po POST/redirectu se vrátí na stejnou), respektuje
  `#general|banner|services|cookies|records` v URL a při události `invalid` přepne na záložku s neplatným polem
  (jinak by prohlížeč odeslání tiše zablokoval). Ikona varování na záložce se počítá na serveru (chybí Tag ID,
  Meta Pixel bez souhlasu, chybějící cookies nebo správce). Názvy polí a model binding se rozdělením nezměnily.
- `AdminController.Records(consentId, from, to, page)`: 50 záznamů na stránku; data z formuláře jsou v místním
  čase serveru a převádějí se na UTC, `to` je včetně celého dne.
- `AdminController.ExportRecords(...)`: CSV v UTF-8 s BOM, oddělovač `;`, časy v UTC (ISO 8601), nejvýš
  100 000 řádků (`MaxExportRecords`). Textové hodnoty začínající `= + - @` dostanou prefix `'` (ochrana proti
  vzorcům v Excelu).

## 7. Služby třetích stran

`ConsentSettings.ThirdPartyServices` – typ `clarity`, `sklik` nebo `custom`, název, kategorie, ID (předvolby),
vlastní kód (max. 20 000 znaků) a cookies ke smazání po odvolání. Předvolby mají pevnou kategorii
(Clarity = analytika, Sklik = reklama) a ID ověřené regexem `^[A-Za-z0-9_-]{1,64}$`.

- **Clarity:** načte se s analytickým souhlasem, stav předává `clarity('consentv2', …)`, při odvolání
  `clarity('consent', false)`. Výchozí cookies `_clck, _clsk`.
- **Sklik (SEM):** `https://l.seznam.cz/sul.js?id=…`, `SEM('updateConsent', …)` před `SEM('track', 'PageView')`.
  Výchozí cookies `sid, udid`. Konverze se vkládají v šabloně do `<template data-consent-category="advertising">`.
- **Vlastní kód:** vloží se beze změny do `<template>`, spustí se po souhlasu s kategorií.

Oprávnění `ManageGoogleConsentSettings` je proto označené jako bezpečnostně kritické.

## 8. Meta Pixel a `ITrackingConsentFeature`

Při `ProvideTrackingConsent` nastaví `TrackingConsentMiddleware` pro každý požadavek
`ITrackingConsentFeature` s `CanTrack` = platný reklamní souhlas (`AdStorage`). Feature od jiné komponenty
nepřepisuje. `FacebookPixelFilter` z OrchardCore.Facebook pak pixel vloží jen při `CanTrack`. Po udělení
reklamního souhlasu se stránka znovu načte, protože pixel vkládá server. Alternativa bez kódu: pixel jako tag
v GTM s požadavkem na `ad_storage`. Administrace varuje, když je `OrchardCore.Facebook.Pixel` zapnutý
a `ProvideTrackingConsent` vypnuté.

## 9. Informační povinnost

- Nastavení cookies (modální okno) zobrazuje identifikaci správce (`ControllerInfo`), text o odvolání,
  u každé kategorie služby a sbalitelnou tabulku cookies (`<details>`: název, kdo cookie nastavuje, účel,
  expirace) z `CookieDeclarations`, odkaz na zásady a stav souhlasu (ID, datum, platnost).
- `CookieCatalog.GetSuggestionsAsync` navrhuje položky podle zapnutých služeb: `user_consent`,
  `orchantiforgery_*`, `orchauth_*`, `_ga` a `_ga_*` (G- a GTM), `_gcl_*` (AW- a GTM), `_fbp` a `_fbc`
  (Meta Pixel s `ProvideTrackingConsent`), `_clck` a `_clsk` (Clarity), `sid` a `udid` (Sklik, bez expirace –
  Seznam ji v nápovědě neuvádí) a cookies vlastních služeb (bez účelu a expirace). Texty jsou lokalizované.
- V administraci tlačítko „Doplnit navržené cookies“ přidá jen chybějící položky (podle názvu, JSON návrhu je
  ve stránce). `GetMissingAsync` zobrazí upozornění na cookies zapnutých služeb, které v seznamu chybí.
- `NormalizeCookies` při uložení vynechá řádky bez názvu a duplicity, ořízne délky a neúplné řádky (bez
  správce, účelu nebo expirace) uloží s upozorněním.

## 10. Oprávnění, menu a prostředky

- Oprávnění `ManageGoogleConsentSettings` („Manage Google Consent Mode Settings“), bezpečnostně kritické,
  stereotyp Administrator. Chrání nastavení, evidenci souhlasů i export.
- Menu: **Nastavení → Integrace → Google Consent Mode v2** (`AdminMenu`, `LocalNav`). Evidence souhlasů
  (`Admin/Records`) je dostupná tlačítkem ze stránky nastavení.
- Prostředky: `PV-ConsentManager` (`~/PV.GoogleConsent2Module/js/consent-manager.js`) a `PV-ConsentBanner`
  (`~/PV.GoogleConsent2Module/css/consent-banner.css`), verze 3.0.1. Soubory nejsou v `bundleconfig.json`.

## 11. Napojení na téma

Kromě `<resources>` v layoutu (kap. 4) téma potřebuje jen odkaz, kterým návštěvník kdykoli otevře nastavení
cookies (souhlas musí jít odvolat stejně snadno, jako se udělil). Například v patičce:

```html
<a href="#nastaveni-cookies" data-consent-action="open-settings">Nastavení cookies</a>
```

Odkaz zobrazujte jen se zapnutou feature `PV.GoogleConsent2Module` (např. přes `IShellFeaturesManager`),
jinak by nic neotevřel. Stejný odkaz lze dát i do textu stránky se zásadami ochrany osobních údajů.

## 12. Lokalizace

Zdroj je `Localization/cs/PV.GoogleConsent2Module.cs.po`. OrchardCore ale načítá překlady ze složky
`Localization` hostitelské aplikace, takže **soubor je potřeba zkopírovat** do
`<web>/Localization/cs/PV.GoogleConsent2Module.cs.po`, i po každé změně. Soubor má konce řádků CRLF a je bez BOM. Klíče jsou anglické `msgid` s kontextem
(`msgctxt`) podle typu nebo view. Texty lišty jdou přes `ConsentLocalizationService` (kontext této služby,
obecné texty přes `GetText`), návrh seznamu cookies přes kontext `CookieCatalog`.

Pro jiné jazyky než češtinu se `.po` ukládá do `Localization/<jazyk>/PV.GoogleConsent2Module.<jazyk>.po` a stejně
se kopíruje do `<web>/Localization/<jazyk>/`. Bez něj se výchozí texty modulu zobrazí v klíčích `msgid`
(anglicky), což pro angličtinu stačí.

### 12.1 Texty podle jazyka stránky

Jazyk stránky určuje OrchardCore (u obsahu podle `LocalizationPart` a nastavení lokalizace webu). `ConsentBannerViewComponent`
volá `ConsentTextLocalizer.Localize(settings, CultureInfo.CurrentUICulture.Name, výchozí kultura z RequestLocalizationOptions)`:

- **Výchozí jazyk webu:** beze změny, platí hlavní texty nastavení.
- **Jiný jazyk:** překlad se hledá podle přesné kultury, jinak podle dvoupísmenného jazyka (`en-GB` najde `en-US`).
  Vrací se kopie nastavení (uložené nastavení se nemění):
  - `BannerText` a texty tlačítek z překladu; prázdné = výchozí texty modulu z `.po` (české přepisy z hlavního
    nastavení se do jiného jazyka nepřenášejí).
  - `PrivacyPolicyUrl` a `ControllerInfo` z překladu jen když jsou vyplněné, jinak zůstanou hlavní hodnoty.
  - U cookies se podle `Name` přepíšou vyplněné `Provider`, `Purpose`, `Expiry`; kategorie a seznam cookies
    zůstávají společné pro všechny jazyky.
  - Údaj cookie bez překladu, který se shoduje s návrhem `CookieCatalog` ve výchozím jazyce (administrátor ho po
    „Doplnit navržené cookies“ neměnil), se nahradí stejným údajem návrhu v jazyce stránky. View component k tomu
    volá `ICookieCatalog.GetSuggestionsAsync(CultureInfo)` pro výchozí jazyk a jazyk stránky (metoda dočasně přepne
    `CurrentUICulture`). Porovnává se přesně (po oříznutí mezer); upravený údaj zůstane, dokud se nepřeloží.
    Návrh pokrývá jen zapnuté služby a u `user_consent` aktuální platnost souhlasu a odmítnutí.
- Jazyk bez překladu dostane výchozí texty modulu a hlavní odkaz, správce a cookies.

Administrace (záložka **Jazyky**, jen když web podporuje víc jazyků) nabízí podporované UI kultury kromě výchozí.
`AdminController.NormalizeTranslations` ponechá jen tyto kultury, `BannerText` sanitizuje, délky ořízne jako u hlavních
textů, odkaz ověří přes `NormalizePrivacyPolicyUrl` (neplatný se zahodí s varováním), u cookies ponechá jen názvy
z hlavního seznamu a prázdné překlady neukládá. Překlady jazyků, které se ve formuláři nezobrazily (jazyk byl
odebrán z webu), zůstanou uložené pro případ, že se jazyk vrátí.

Volby souhlasu, verze zásad, evidence i cookie `user_consent` jsou společné pro všechny jazyky: souhlas udělený
na české stránce platí i na anglické.

## 13. Známá omezení a rozhodnutí

- **Basic Consent Mode:** Google tagy se bez souhlasu vůbec nenačtou, Google tedy nedostává ani cookieless pingy.
- **Limit požadavků** na `api/consent/update` je jen v paměti procesu, na více serverech se nesdílí.
- **Odvolání** přes `revokeConsent()` se zaznamená jen s existujícím ID souhlasu.
- **Načtené skripty nejdou zastavit:** po odebrání souhlasu se stránka znovu načte. Cookies na doméně
  poskytovatele (např. clarity.ms, seznam.cz) z webu smazat nejde.
- **Seznam cookies** je odpovědnost administrátora; návrh nemusí odpovídat aktuálnímu chování poskytovatelů.
- **Časy v evidenci:** stránka evidence zobrazuje místní čas serveru, ne časovou zónu webu; CSV obsahuje UTC.

## 14. Sestavení a ověření

```powershell
dotnet build PV.GoogleConsent2Module.csproj
```

Modul se spouští v hostitelské aplikaci OrchardCore, která na něj odkazuje.

### Vydání na nuget.org

Pushnutí tagu `v<verze>` spustí `.github/workflows/publish.yml`, který modul zabalí a nahraje na nuget.org:

```shell
git tag v3.0.1.1
git push origin v3.0.1.1
```

- Tag musí odpovídat `<Version>` v csproj, volitelně se čtvrtým číslem pro revizi balíčku. To se použije jen
  pro verzi balíčku; csproj, manifest a prostředky zůstávají na verzi OrchardCore.
- ID balíčku je `PatrikVolka.OrchardCore.GoogleConsent2`, protože předpona `PV.` je na nuget.org rezervovaná. Název
  sestavení i ID funkce zůstávají `PV.GoogleConsent2Module`. Soubor `build/PatrikVolka.OrchardCore.GoogleConsent2.props` registruje
  modul v hostitelské aplikaci, bez něj by se modul neobjevil ve Funkcích. Jeho název musí odpovídat ID balíčku.
- Vydanou verzi nelze přepsat. Pro každé další vydání použijte vyšší čtvrté číslo.
- Přihlášení zajišťuje Trusted Publishing na nuget.org (soubor workflow `publish.yml`) a secret repozitáře
  `NUGET_USER` se jménem profilu na nuget.org.
- `PACKAGE.md` je README zobrazené na nuget.org. Odkazy v něm musí být absolutní.

### Ruční ověření

Testovací projekty nejsou, změny se ověřují ručně:

1. V nastavení vyplnit správce, doplnit navržené cookies a uložit. Upozornění na chybějící cookies zmizí.
2. Na webu v anonymním okně „Odmítnout vše“: po znovunačtení se lišta nezobrazí, cookie `user_consent` vyprší
   za 6 měsíců (DevTools → Application → Cookies). „Přijmout vše“: expirace 12 měsíců, načte se Google tag.
3. Odkaz „Nastavení cookies“ v patičce otevře nastavení s tabulkami cookies a ID souhlasu.
4. V **Evidenci souhlasů** se objeví záznamy, vyhledání podle ID a export CSV fungují.
5. Změna verze zásad nebo přidání služby: lišta se zobrazí znovu.
6. S přidanou kulturou en-US: na záložce **Jazyky** vyplnit anglický text a odkaz `/en/…`, uložit. Na anglické
   stránce (`/en`) má lišta anglický text a tlačítka, nastavení cookies anglické údaje; česká stránka se nezměnila.
