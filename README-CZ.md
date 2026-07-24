# PV.GoogleConsent2Module pro Orchard Core

Enterprise-grade modul pro **Orchard Core**, který implementuje pokročilou správu souhlasů s cookies (Cookie Consent) plně kompatibilní se standardem **Google Consent Mode v2** a evropskou legislativou (GDPR, ePrivacy, DMA).

Modul zajišťuje bezproblémové propojení analytických a reklamních nástrojů s uživatelskými preferencemi, automaticky detekuje existující nastavení Google Tag Manageru a využívá robustní systém záložního vykreslování (Middleware Fallback), aby fungoval s jakýmkoliv frontendovým tématem.

---

## Hlavní funkce (Pro uživatele)

*   **Google Consent Mode v2 Ready:** Plná podpora nových signálů `ad_user_data` a `ad_personalization`.
*   **Automatická detekce GTM:** Pokud používáte vestavěný modul `OrchardCore.Google.TagManager`, systém automaticky načte jeho `ContainerID` a zamezí duplicitnímu načítání skriptů.
*   **Privacy by Default:** Architektura modulu je navržena pro opt-in přístup. Před interakcí uživatele s bannerem se odesílají pouze anonymní "cookieless pings".
*   **Plovoucí ikona (Floating Button):** Návštěvníci mohou kdykoliv změnit své preference nebo odvolat souhlas kliknutím na nenápadnou ikonu v rohu obrazovky.
*   **Lokalizace:** Modul je plně lokalizován do češtiny a angličtiny pomocí standardních PO souborů.

---

## Konfigurace v administraci

Po instalaci a povolení modulu přejděte do **Nastavení -> Integrace -> Google Consent Mode v2**.

1.  **Základní nastavení:** Aktivujte modul a (volitelně) zadejte svůj *Google Tag ID* (`G-XXXXXX` nebo `AW-XXXXXX`). Pokud používáte modul OrchardCore Google Tag Manager, toto pole ponechte prázdné.
2.  **Výchozí stav souhlasu:** Pro dosažení plné legislativní shody s pravidly EU ponechte výchozí stavy pro analytiku a reklamu na `Zakázáno` (odškrtnuté).
3.  **Vzhled a chování:**
    *   Přizpůsobte si texty banneru a tlačítek.
    *   Nastavte pozici banneru (Nahoře/Dole).
    *   Povolte zobrazení plovoucí ikony pro opětovné vyvolání nastavení a zvolte její pozici (Vlevo dole / Vpravo dole).

---

## Technická dokumentace (Pro vývojáře)

Modul je napsán s důrazem na čistou architekturu, **.NET 10** a **Orchard Core 3.0.1**. Využívá konvencí OC (Convention over Configuration) a striktně odděluje prezentační vrstvu od aplikační logiky.

### 🔌 Integrace do tématu (Layout.cshtml)

Modul je automaticky integrován do vašeho motivu pomocí `ViewComponents`. Tento přístup zaručuje, že se kód vloží přesně tam, kam má, aniž by došlo k narušení stylů nebo funkčnosti. 

Tyto komponenty doporučujeme implementovat v `Layout.cshtml` s ochranou `try-catch`, takže fungují bez ohledu na to, zda je modul povolen nebo zakázán:


**1. Vložení do sekce `<head>` (Inicializace DataLayer a GTAG):**
```html
<head>
    <!-- Zde jsou vaše standardní meta tagy, styly atd. -->
    
    @* PV.GoogleConsent2Module: Skripty Consent Mode *@
    @try { @await Component.InvokeAsync("ConsentScripts") } catch { }
</head>
```


** 2. Vložení před `</body>` (HTML Banner a Modal):

```html
<body>
    <!-- Zde je hlavní obsah vašeho webu -->

    @* PV.GoogleConsent2Module: UI Komponenty (Banner, Modal, Plovoucí tlačítko) *@
    @try { @await Component.InvokeAsync("ConsentBanner") } catch { }
</body>
```

## Architektura injektáže (Záchranný Fallback)
Pokud do šablony výše uvedené `ViewComponents` nepřidáte (nebo pokud využíváte cizí téma, ke kterému nemáte přístup), modul obsahuje defenzivní záchrannou vrstvu:

`ConsentInjectionMiddleware`: Pokud standardní komponenty nebyly vyrenderovány, middleware zachytí `HTTP Response Stream`, naparsuje HTML a vloží nezbytné DOM elementy a skripty natvrdo před </head> a </body>.

Obě vrstvy (komponenty i middleware) striktně respektují AdminAttribute – banner se nikdy nevykreslí v administračním rozhraní Orchard Core.

## JavaScript API (window.ConsentManager)
Modul vystavuje globální, bezpečně inicializovaný objekt pro klientskou manipulaci. Můžete jej využít pro integraci vlastních tlačítek (např. custom odkaz v patičce tématu):

```javascript
// Zobrazí primární informační banner
window.ConsentManager.showConsentBanner();

// Zobrazí detailní modální okno s přepínači kategorií
window.ConsentManager.showConsentModal();

// Kompletně vymaže cookie uživatele, resetuje GTM signály přes datalayer a znovu zobrazí banner
window.ConsentManager.revokeConsent();
```

Příklad vlastního tlačítka v Liquid šabloně (Footer.liquid):

```html
<a href="#" onclick="if(window.ConsentManager) { window.ConsentManager.revokeConsent(); return false; }">
    Upravit nastavení cookies
</a>
```

## Přepisování šablon (Overriding)
Pokud chcete změnit DOM strukturu banneru, stačí vytvořit soubor `Views/Shared/Components/ConsentBanner/Default.cshtml` ve vašem hlavním projektu (Theme). Orchard Core Resource Manager automaticky upřednostní vaši šablonu před tou výchozí v modulu. Styly jsou vloženy nezávisle a neovlivňují globální CSS frameworky (Bootstrap, Tailwind).
