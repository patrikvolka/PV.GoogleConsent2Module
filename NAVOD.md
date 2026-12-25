# Google Consent Mode v2 – příručka pro administrátora

Modul **Google Consent Mode v2** zobrazuje návštěvníkům webu lištu se souhlasem s cookies. Analytické a reklamní nástroje (Google Analytics, Google Ads, Google Tag Manager, Meta Pixel, Microsoft Clarity, Seznam Sklik a další) spustí až tehdy, když s nimi návštěvník souhlasí. Modul také:

- hlídá, jak dlouho souhlas platí (souhlas 12 měsíců, odmítnutí 6 měsíců),
- umožňuje souhlas kdykoli změnit nebo odvolat odkazem v patičce,
- ukládá každou volbu návštěvníka, abyste mohli doložit, kdy a k čemu souhlas dal,
- zobrazuje návštěvníkům seznam cookies s účelem, dobou platnosti a tím, kdo je nastavuje.

Technické podrobnosti pro vývojáře jsou v [README.cs.md](README.cs.md). Anglická verze této příručky je v [GUIDE.md](GUIDE.md).

---

## 1. Než začnete

Budete potřebovat:

- přístup do administrace s rolí **Administrator** (nebo s oprávněním z kapitoly 9),
- zapnutý modul **Google Consent Mode v2** v **Nástroje → Funkce** (Features),
- ID Google tagu (`G-…`, `AW-…` nebo `GTM-…`), pokud používáte nástroje Googlu,
- znalost, jaké nástroje web používá a kdo je provozovatel (správce osobních údajů).

> Kódy Google Analytics, Tag Manageru, Clarity ani Skliku **nevkládejte do šablony webu**. Spustily by se bez souhlasu. Všechno zadejte v tomto modulu.

## 2. Kde nastavení najdete

Otevřete **Nastavení → Integrace → Google Consent Mode v2**. Nastavení je rozdělené do záložek:

| Záložka | Co v ní najdete | Kapitola |
| --- | --- | --- |
| **Obecné** | zapnutí, Google Tag ID, verze zásad, stav napojení na Google | 3 |
| **Lišta** | texty, pozice, podrobné nastavení, plovoucí tlačítko, odkaz na zásady | 7 |
| **Služby a skripty** | Microsoft Clarity, Seznam Sklik, vlastní skripty, Meta Pixel | 6 |
| **Seznam cookies a správce** | údaje o provozovateli webu a tabulka cookies | 5 |
| **Jazyky** | texty lišty, odkaz na zásady a údaje cookies pro další jazyky webu (jen když má web víc jazyků) | 7.1 |
| **Platnost a evidence** | jak dlouho platí souhlas a odmítnutí, evidence voleb | 4 |

Žlutý trojúhelník u názvu záložky znamená, že v ní je potřeba něco doplnit nebo opravit (např. chybí Google Tag ID, správce webu nebo cookies zapnuté služby).

Tlačítko **Uložit nastavení** je pod záložkami a uloží všechny záložky najednou. Po uložení zůstane otevřená stejná záložka. Pokud je některé pole vyplněné špatně (např. číslo mimo povolený rozsah), přepne se stránka sama na záložku s tímto polem. Změny platí hned.

## 3. Základní nastavení

Záložka **Obecné**. Nahoře je barevný rámeček se stavem: jaké Google ID modul používá, nebo upozornění, že ID chybí.

| Pole | Co zadat |
| --- | --- |
| **Povolit Consent Mode** / **Aktivovat Google Consent Mode v2** | Zaškrtněte. Bez toho se lišta na webu nezobrazí. |
| **Google Tag ID** | ID z Google Analytics (`G-…`), Google Ads (`AW-…`) nebo Tag Manageru (`GTM-…`). Pokud máte nastavený Google Tag Manager nebo Google Analytics v **Nastavení → Integrace**, modul ID převezme sám a pole může zůstat prázdné. |
| **Časový limit aktualizace (ms)** | Nechte výchozí 500. |
| **Verze zásad souhlasu** | Změňte (např. z `1.0` na `1.1`), když podstatně změníte zásady nebo účely zpracování. Všem návštěvníkům se pak lišta zobrazí znovu. |

> Používáte-li Google Tag Manager nebo Google Analytics z **Nastavení → Integrace**, nemusíte tam nic vypínat. Dokud je Consent Mode zapnutý, modul jejich vlastní vkládání na web zablokuje a načte je sám, až když návštěvník souhlasí. Když do pole **Google Tag ID** zadáte jiné ID, kontejner z Tag Manageru se nenačte vůbec. Administrace na to upozorní žlutým rámečkem.

## 4. Platnost souhlasu a evidence

Záložka **Platnost a evidence**:

| Pole | Co zadat |
| --- | --- |
| **Platnost uděleného souhlasu (měsíce)** | Nechte **12**. Úřad pro ochranu osobních údajů (ÚOOÚ) považuje 12 měsíců za přiměřenou dobu. Delší platnost modul nedovolí. Pak se návštěvníka zeptá znovu. |
| **Platnost odmítnutí (měsíce)** | Nechte **6** nebo zadejte víc (nejvýš 24). Když návštěvník všechno odmítne, lišta se mu po tuto dobu znovu nezobrazí. Kratší dobu než 6 měsíců modul nedovolí. |
| **Evidovat souhlasy v databázi** | Nechte zaškrtnuté. Každá volba návštěvníka se uloží jako doklad o souhlasu. |
| **Uchovávat záznamy (měsíce)** | Jak dlouho se záznamy uchovávají (12 až 120 měsíců, výchozí 36). Starší záznamy se každou noc smažou samy. |

Lišta se návštěvníkovi zobrazí znovu i dřív, když:

- změníte **Verzi zásad souhlasu**,
- přidáte nebo odeberete službu (Google tag, Meta Pixel, službu třetí strany),
- si návštěvník v prohlížeči smaže cookies.

Tlačítko **Evidence souhlasů** otevře seznam uložených voleb (kapitola 8).

## 5. Informace pro návštěvníky

Zákon vyžaduje, aby návštěvník věděl, kdo jeho údaje zpracovává a jaké cookies web používá. Obojí vyplníte v záložce **Seznam cookies a správce** a návštěvníkovi se zobrazí v okně **Nastavení cookies** na webu.

### Správce

Do pole **Správce (provozovatel webu)** napište, kdo web provozuje, například:

`Jan Novák, IČO 12345678, Hlavní 1, 110 00 Praha 1, info@example.cz`

Dokud pole nevyplníte, administrace po každém uložení upozorní.

### Seznam cookies

Tabulka **Seznam cookies** má pro každou cookie tato pole:

| Sloupec | Co zadat |
| --- | --- |
| **Název cookie** | Přesný název, např. `_ga`. Skupinu cookies se společným začátkem zapište s hvězdičkou, např. `_ga_*`. |
| **Správce / třetí strana** | Kdo cookie nastavuje: „Provozovatel webu“, nebo firma, např. „Google Ireland Limited“, „Meta Platforms Ireland Limited“, „Microsoft Corporation“, „Seznam.cz, a.s.“. |
| **Kategorie** | Nezbytné, Analytika, Reklama nebo Personalizace. Musí odpovídat kategorii služby. |
| **Účel** | Srozumitelně, k čemu cookie slouží. |
| **Expirace** | Jak dlouho cookie platí, např. „2 roky“, „90 dní“, „Do zavření prohlížeče“. |

Postup:

1. Klikněte na **Doplnit navržené cookies**. Modul přidá cookies podle služeb, které máte zapnuté (vlastní cookie souhlasu, cookies přihlášení a formulářů, Google, Meta Pixel, Clarity, Sklik, vlastní služby). Cookies, které už v seznamu jsou, nepřidá znovu.
2. **Návrh zkontrolujte.** U Skliku a u vlastních služeb modul expiraci nebo účel nezná a pole nechá prázdná. Doplňte je.
3. Porovnejte seznam se skutečností: otevřete web v prohlížeči, přijměte všechny cookies, stiskněte **F12** a v záložce **Aplikace → Soubory cookie** (v Chrome/Edge *Application → Cookies*) uvidíte názvy a expirace všech cookies.
4. Další cookie přidáte tlačítkem **Přidat cookie**, řádek smažete tlačítkem **×**.
5. Klikněte na **Uložit nastavení**.

Když v seznamu chybí cookies některé zapnuté služby, zobrazí se nad tabulkou žluté upozornění s jejich názvy. Řádky bez správce, účelu nebo expirace se uloží, ale administrace na ně upozorní.

## 6. Služby třetích stran a Meta Pixel

### Microsoft Clarity, Seznam Sklik a další skripty

V záložce **Služby a skripty** klikněte na **Přidat službu**:

| Pole | Co zadat |
| --- | --- |
| **Typ služby** | Microsoft Clarity, Seznam Sklik (SEM) nebo Vlastní skript. |
| **Název zobrazený návštěvníkům** | U Clarity a Skliku můžete nechat prázdné. |
| **Kategorie souhlasu** | Jen u vlastního skriptu: Analytika, Reklama nebo Personalizace. Clarity je vždy analytika, Sklik vždy reklama. |
| **Project ID / SEM ID** | U Clarity ID projektu, u Skliku SEM ID ze Skliku (Nastavení účtu). |
| **Kód (HTML/JavaScript)** | Jen u vlastního skriptu: kód přesně tak, jak ho poskytovatel dal, včetně značek `<script>`. |
| **Cookies ke smazání po odvolání souhlasu** | Názvy cookies služby oddělené čárkou. U Clarity a Skliku můžete nechat prázdné. |
| **Zapnuto** | Odškrtnutím službu dočasně vypnete bez smazání. |

Po přidání služby nezapomeňte doplnit její cookies do seznamu (kapitola 5).

### Meta Pixel

Ve spodní části záložky **Služby a skripty**. Máte dvě možnosti:

- **Pixel z OrchardCore** (funkce Meta Pixel v **Nástroje → Funkce**): zaškrtněte **Řídit sledovací funkce OrchardCore reklamním souhlasem**. Pixel se pak načte jen s reklamním souhlasem. Pokud je funkce Meta Pixel zapnutá a tato volba ne, administrace ukáže červené varování – pixel by se načítal bez souhlasu.
- **Pixel přes Google Tag Manager**: funkci Meta Pixel nechte vypnutou a v GTM nastavte u tagu pixelu požadavek na souhlas `ad_storage`.

## 7. Vzhled lišty

Záložka **Lišta**:

| Pole | Co zadat |
| --- | --- |
| **Text banneru**, **Text tlačítka pro přijetí / odmítnutí / nastavení** | Vlastní texty. Prázdná pole = výchozí české texty. Platí pro výchozí jazyk webu (češtinu), další jazyky viz kapitola 7.1. |
| **Odkaz na zásady ochrany osobních údajů** | Adresa stránky se zásadami, např. `/zasady-ochrany-osobnich-udaju`. Vyplňte jen tehdy, když odkaz není přímo v textu lišty. |
| **Pozice banneru** | Dolní nebo horní část stránky. |
| **Zobrazit podrobné nastavení** | Nechte zapnuté. Návštěvník pak může volit jednotlivé kategorie a vidí seznam cookies. |
| **Zobrazit plovoucí tlačítko nastavení cookies** | Kulaté tlačítko s ikonou cookie v rohu stránky, kterým návštěvník kdykoli otevře nastavení. Doporučujeme nechat zapnuté. |
| **Pozice plovoucího tlačítka** | Vlevo dole nebo vpravo dole. |

Tlačítka „Přijmout vše“ a „Odmítnout vše“ mají záměrně stejný vzhled – odmítnutí musí být stejně snadné jako souhlas.

### 7.1 Lišta v dalších jazycích

Když má web víc jazyků (např. angličtinu přidanou v **Nastavení → Lokalizace**), objeví se záložka **Jazyky**. Lišta se na každé stránce zobrazí v jazyce stránky: na české stránce s texty ze záložek **Lišta** a **Seznam cookies a správce**, na anglické s texty ze záložky **Jazyky**.

Pro každý další jazyk vyplňte:

| Pole | Co zadat |
| --- | --- |
| **Text banneru**, texty tlačítek | Texty v daném jazyce. Prázdná pole = výchozí texty modulu (pro angličtinu anglické). Odkaz na zásady můžete vložit přímo do textu. |
| **Odkaz na zásady ochrany osobních údajů** | Adresa zásad v daném jazyce, např. `/en/privacy-policy`. Prázdné = použije se český odkaz. |
| **Správce (provozovatel webu)** | Údaje o správci v daném jazyce. Prázdné = použije se český text. |
| **Seznam cookies** | U každé cookie přeložte **Správce / třetí strana**, **Účel** a **Expiraci**. Šedý text v poli ukazuje českou hodnotu. Prázdné pole použije českou hodnotu, ale údaje, které jste po **Doplnit navržené cookies** neměnili, se zobrazí v jazyce stránky samy (např. „Provozovatel webu“ jako „Website operator“). Překládat stačí jen údaje, které jste upravili nebo doplnili. |

Cookies samotné (názvy a kategorie) se přidávají a mažou jen na záložce **Seznam cookies a správce**. Nová cookie se na záložce **Jazyky** objeví po uložení.

Souhlas je společný pro všechny jazyky: kdo souhlasil na české stránce, nebude se ho anglická stránka ptát znovu.

### Co vidí návštěvník

- **Lišta** s tlačítky Přijmout vše, Odmítnout vše a Nastavení.
- **Nastavení cookies**: správce webu, informace o odvolání, kategorie se zaškrtávátky, u každé kategorie služby a rozbalovací seznam „Použité cookies“, odkaz na zásady a dole **ID vašeho souhlasu**, datum volby a do kdy platí. Tlačítka Odmítnout vše, Uložit nastavení a Přijmout vše.
- **Odkaz „Nastavení cookies“ v patičce** a plovoucí tlačítko – oba otevřou nastavení cookies, kde návštěvník souhlas kdykoli změní nebo odvolá.

> Pokud odkaz „Nastavení cookies“ v patičce webu chybí, požádejte vývojáře o jeho doplnění. Stačí, aby odkaz vedl na `#nastaveni-cookies`. Totéž můžete použít v textu stránky se zásadami, třeba odkaz „Souhlas můžete změnit zde“ s adresou `#nastaveni-cookies`.

## 8. Evidence souhlasů

Na stránce nastavení klikněte v záložce **Platnost a evidence** na **Evidence souhlasů**.

Každý řádek je jedna volba návštěvníka:

| Sloupec | Význam |
| --- | --- |
| **Čas** | kdy návštěvník volbu provedl (čas serveru) |
| **ID souhlasu** | náhodné číslo, které návštěvník vidí v nastavení cookies; kliknutím zobrazíte všechny volby téhož návštěvníka |
| **Akce** | `accept-all` = přijal vše, `reject-all` = odmítl vše, `custom` = vlastní výběr, `withdraw` = odvolání |
| **Verze** | verze zásad, ke které se volba vztahuje |
| **Analytika, Reklama, Data pro reklamu, Personalizace reklam, Personalizace** | ✔ = souhlas udělen, – = neudělen |
| **Platí do** | kdy volba vyprší a lišta se zobrazí znovu |
| **Služby** | služby, které byly v době volby na webu (komu souhlas dával) |

Záznamy neobsahují IP adresu ani jiné osobní údaje.

### Doložení souhlasu

Když návštěvník nebo úřad žádá doložení souhlasu:

1. Požádejte návštěvníka o **ID souhlasu** – najde ho na webu v **Nastavení cookies** dole („ID vašeho souhlasu“).
2. Zadejte ID do pole **ID souhlasu** a klikněte na **Hledat**.
3. Klikněte na **Export CSV**. Soubor otevřete v Excelu; časy v něm jsou v UTC (letní čas = +2 h, zimní = +1 h).

Export bez vyplněných filtrů obsahuje všechny záznamy (nejvýš 100 000 řádků). Filtry **Od** a **Do** omezí období.

## 9. Kdo smí modul spravovat

Role **Administrator** má přístup automaticky. Jiné roli ho přidělíte v **Řízení přístupu → Role** oprávněním **Manage Google Consent Mode Settings**. Oprávnění povoluje nastavení i evidenci souhlasů.

> Oprávnění je bezpečnostně citlivé: kdo ho má, může do webu vložit vlastní JavaScript (vlastní služby). Přidělujte ho jen důvěryhodným lidem.

## 10. Časté problémy

| Problém | Řešení |
| --- | --- |
| Lišta se na webu nezobrazuje | Zkontrolujte **Povolit Consent Mode**. Pokud jste si volbu už udělali, lišta se zobrazí až po vypršení – zkuste anonymní okno prohlížeče. V náhledu stránky (Live Preview) se lišta záměrně nezobrazuje. |
| Lišta se zobrazuje pořád znovu | Prohlížeč návštěvníka maže cookies při zavření, nebo cookies úplně blokuje. Vyzkoušejte jiný prohlížeč nebo běžné (ne anonymní) okno. |
| Po změně nastavení se lišta všem zobrazila znovu | Změnili jste verzi zásad nebo seznam služeb. Je to správně – návštěvníci musí souhlasit s novými službami. |
| Odkaz „Nastavení cookies“ nic neotevře | Modul je vypnutý v **Nástroje → Funkce** nebo je vypnuté **Povolit Consent Mode**. |
| Google Analytics nesbírá data | Data přicházejí jen od návštěvníků, kteří souhlasili s analytikou. Ověřte **Google Tag ID**. |
| V evidenci nejsou žádné záznamy | Zkontrolujte **Evidovat souhlasy v databázi**. Záznamy vznikají až od zapnutí této verze modulu. |
| Žluté upozornění „V seznamu chybí cookies zapnutých služeb“ | Klikněte na **Doplnit navržené cookies**, doplňte prázdná pole a uložte. |
| Záložka **Jazyky** chybí | Web má jen jeden jazyk. Další přidáte v **Nastavení → Lokalizace**. |
| Na anglické stránce jsou některé údaje v tabulce cookies nebo správce česky | Jde o údaje, které jste zadali nebo upravili sami. Přeložte je na záložce **Jazyky**. Správce se nepřekládá nikdy sám. |
| Na anglické stránce je lišta česky | Stránka nemá nastavený anglický jazyk (pole jazyka u obsahu), nebo jsou na záložce **Jazyky** vyplněné české texty. Prázdná pole zobrazí výchozí anglické texty. |
| Červené varování u Meta Pixelu | Zaškrtněte **Řídit sledovací funkce OrchardCore reklamním souhlasem**, nebo vypněte funkci Meta Pixel. |
