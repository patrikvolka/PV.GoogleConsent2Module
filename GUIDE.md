# Google Consent Mode v2 – administrator guide

The **Google Consent Mode v2** module shows website visitors a cookie consent banner. It runs analytics and advertising tools (Google Analytics, Google Ads, Google Tag Manager, Meta Pixel, Microsoft Clarity, Seznam Sklik and others) only after the visitor consents to them. The module also:

- keeps track of how long consent is valid (consent 12 months, rejection 6 months),
- lets visitors change or withdraw consent at any time via a link in the footer,
- stores every visitor choice so that you can prove when and to what the visitor consented,
- shows visitors a list of cookies with their purpose, expiry and who sets them.

Technical details for developers are in [README.md](README.md). The Czech version of this guide is in [NAVOD.md](NAVOD.md).

---

## 1. Before you start

You will need:

- access to the admin with the **Administrator** role (or with the permission from chapter 9),
- the **Google Consent Mode v2** module enabled in **Configuration → Features**,
- a Google tag ID (`G-…`, `AW-…` or `GTM-…`) if you use Google tools,
- to know which tools the website uses and who operates it (the personal data controller).

> **Do not insert** the Google Analytics, Tag Manager, Clarity or Sklik code **into the website template**. It would run without consent. Enter everything in this module.

## 2. Where to find the settings

Open **Settings → Integrations → Google Consent Mode v2**. The settings are split into tabs:

| Tab | What you find there | Chapter |
| --- | --- | --- |
| **General** | enabling, Google Tag ID, policy version, status of the Google connection | 3 |
| **Banner** | texts, position, detailed settings, floating button, privacy policy link | 7 |
| **Services and scripts** | Microsoft Clarity, Seznam Sklik, custom scripts, Meta Pixel | 6 |
| **Cookie list and controller** | details of the website operator and the cookie table | 5 |
| **Languages** | banner texts, privacy policy link and cookie details for other languages of the website (only when the website has more than one language) | 7.1 |
| **Validity and records** | how long consent and rejection are valid, records of choices | 4 |

A yellow triangle next to a tab name means that something on that tab needs to be filled in or corrected (e.g. the Google Tag ID, the website controller or the cookies of an enabled service are missing).

The **Save Settings** button is below the tabs and saves all tabs at once. After saving, the same tab stays open. If a field is filled in incorrectly (e.g. a number outside the allowed range), the page switches to the tab with that field automatically. Changes take effect immediately.

## 3. Basic settings

The **General** tab. At the top there is a coloured box with the status: which Google ID the module uses, or a warning that the ID is missing.

| Field | What to enter |
| --- | --- |
| **Enabled Consent Mode** / **Activate Google Consent Mode v2** | Tick it. Without it, the banner is not shown on the website. |
| **Google Tag ID** | The ID from Google Analytics (`G-…`), Google Ads (`AW-…`) or Tag Manager (`GTM-…`). If you have Google Tag Manager or Google Analytics set up in **Settings → Google**, the module takes the ID over automatically and the field can stay empty. |
| **Update timeout (ms)** | Leave the default 500. |
| **Consent policy version** | Change it (e.g. from `1.0` to `1.1`) when you substantially change the policy or the purposes of processing. All visitors will then see the banner again. |

> If you use Google Tag Manager or Google Analytics from **Settings → Google**, you do not need to disable anything there. While Consent Mode is enabled, the module blocks their own insertion into the website and loads them itself only after the visitor consents. If you enter a different ID in the **Google Tag ID** field, the Tag Manager container is not loaded at all. The admin warns you about this with a yellow box.

## 4. Consent validity and records

The **Validity and records** tab:

| Field | What to enter |
| --- | --- |
| **Validity of given consent (months)** | Leave **12**. The Czech Office for Personal Data Protection (ÚOOÚ) considers 12 months a reasonable period. The module does not allow a longer validity. After that, the visitor is asked again. |
| **Validity of rejection (months)** | Leave **6** or enter more (at most 24). When a visitor rejects everything, the banner is not shown to them again for this period. The module does not allow less than 6 months. |
| **Keep records of consents in the database** | Leave it ticked. Every visitor choice is stored as proof of consent. |
| **Keep records for (months)** | How long the records are kept (12 to 120 months, default 36). Older records are deleted automatically every night. |

The banner is shown to a visitor again even earlier when:

- you change the **Consent policy version**,
- you add or remove a service (Google tag, Meta Pixel, a third-party service),
- the visitor deletes cookies in their browser.

The **Consent records** button opens the list of stored choices (chapter 8).

## 5. Information for visitors

The law requires that visitors know who processes their data and which cookies the website uses. You fill in both on the **Cookie list and controller** tab, and visitors see them in the **Cookie Settings** window on the website.

### Controller

In the **Controller (website operator)** field, enter who operates the website, for example:

`Jane Doe Ltd., Company ID 12345678, 1 Main Street, London, info@example.com`

Until you fill in this field, the admin shows a warning after every save.

### List of cookies

The **List of cookies** table has the following fields for each cookie:

| Column | What to enter |
| --- | --- |
| **Cookie name** | The exact name, e.g. `_ga`. Write a group of cookies with a common prefix with an asterisk, e.g. `_ga_*`. |
| **Controller / third party** | Who sets the cookie: "Website operator", or a company, e.g. "Google Ireland Limited", "Meta Platforms Ireland Limited", "Microsoft Corporation", "Seznam.cz, a.s.". |
| **Category** | Essential, Analytics, Advertising or Personalization. It must match the category of the service. |
| **Purpose** | What the cookie is used for, in plain language. |
| **Expiry** | How long the cookie is valid, e.g. "2 years", "90 days", "Session". |

Steps:

1. Click **Add suggested cookies**. The module adds cookies based on the services you have enabled (its own consent cookie, login and form cookies, Google, Meta Pixel, Clarity, Sklik, custom services). Cookies that are already in the list are not added again.
2. **Check the suggestion.** For Sklik and custom services, the module does not know the expiry or purpose and leaves the fields empty. Fill them in.
3. Compare the list with reality: open the website in a browser, accept all cookies, press **F12**, and on the **Application → Cookies** tab you will see the names and expiry of all cookies.
4. Add another cookie with the **Add cookie** button, delete a row with the **×** button.
5. Click **Save Settings**.

When cookies of an enabled service are missing from the list, a yellow warning with their names is shown above the table. Rows without a controller, purpose or expiry are saved, but the admin warns you about them.

## 6. Third-party services and Meta Pixel

### Microsoft Clarity, Seznam Sklik and other scripts

On the **Services and scripts** tab, click **Add service**:

| Field | What to enter |
| --- | --- |
| **Service type** | Microsoft Clarity, Seznam Sklik (SEM) or Custom script. |
| **Name shown to visitors** | For Clarity and Sklik you can leave it empty. |
| **Consent category** | Only for a custom script: Analytics, Advertising or Personalization. Clarity is always analytics, Sklik always advertising. |
| **Project ID / SEM ID** | For Clarity the project ID, for Sklik the SEM ID from Sklik (Account settings). |
| **Code (HTML/JavaScript)** | Only for a custom script: the code exactly as provided by the provider, including the `<script>` tags. |
| **Cookies to delete when consent is withdrawn** | Names of the service's cookies separated by commas. For Clarity and Sklik you can leave it empty. |
| **Enabled** | Untick it to temporarily disable the service without deleting it. |

After adding a service, do not forget to add its cookies to the list (chapter 5).

### Meta Pixel

At the bottom of the **Services and scripts** tab. You have two options:

- **Pixel from OrchardCore** (the Meta Pixel feature in **Configuration → Features**): tick **Control OrchardCore tracking features by advertising consent**. The pixel then loads only with advertising consent. If the Meta Pixel feature is enabled and this option is not, the admin shows a red warning – the pixel would load without consent.
- **Pixel via Google Tag Manager**: leave the Meta Pixel feature disabled and in GTM set the `ad_storage` consent requirement on the pixel tag.

## 7. Banner appearance

The **Banner** tab:

| Field | What to enter |
| --- | --- |
| **Banner text**, **Accept / Reject / Settings Button Text** | Your own texts. Empty fields = default Czech texts. They apply to the default language of the website (Czech); for other languages see chapter 7.1. |
| **Privacy policy URL** | The address of the privacy policy page, e.g. `/privacy-policy`. Fill it in only when the link is not directly in the banner text. |
| **Banner Position** | Lower part or upper part of the page. |
| **Show detailed settings** | Leave it enabled. Visitors can then choose individual categories and see the list of cookies. |
| **Show floating cookie settings button** | A round button with a cookie icon in the corner of the page, through which visitors can open the settings at any time. We recommend leaving it enabled. |
| **Floating button position** | Bottom left or bottom right. |

The "Accept all" and "Reject all" buttons intentionally look the same – rejecting must be as easy as consenting.

### 7.1 Banner in other languages

When the website has more than one language (e.g. English added in **Settings → Localization**), the **Languages** tab appears. On every page, the banner is shown in the language of the page: on a Czech page with the texts from the **Banner** and **Cookie list and controller** tabs, on an English page with the texts from the **Languages** tab.

For each additional language, fill in:

| Field | What to enter |
| --- | --- |
| **Banner text**, button texts | Texts in that language. Empty fields = the module's default texts (English for English). You can put the privacy policy link directly into the text. |
| **Privacy policy URL** | The address of the policy in that language, e.g. `/en/privacy-policy`. Empty = the Czech link is used. |
| **Controller (website operator)** | Controller details in that language. Empty = the Czech text is used. |
| **List of cookies** | For each cookie, translate **Controller / third party**, **Purpose** and **Expiry**. The grey text in the field shows the Czech value. An empty field uses the Czech value, but details you have not changed after **Add suggested cookies** are shown in the page language automatically (e.g. "Provozovatel webu" as "Website operator"). You only need to translate the details you changed or added. |

The cookies themselves (names and categories) are added and deleted only on the **Cookie list and controller** tab. A new cookie appears on the **Languages** tab after saving.

Consent is shared by all languages: a visitor who consented on a Czech page is not asked again by the English page.

### What the visitor sees

- **Banner** with the Accept all, Reject all and Settings buttons.
- **Cookie Settings**: the website controller, information about withdrawal, categories with checkboxes, for each category its services and an expandable "Cookies used" list, a link to the policy and at the bottom **Your consent ID**, the date of the choice and until when it is valid. Buttons Reject all, Save Settings and Accept all.
- **"Cookie settings" link in the footer** and the floating button – both open the cookie settings, where the visitor can change or withdraw consent at any time.

> If the "Cookie settings" link is missing from the website footer, ask your developer to add it. The link only needs to point to `#nastaveni-cookies`. You can use the same in the text of the privacy policy page, for example a link "You can change your consent here" with the address `#nastaveni-cookies`.

## 8. Consent records

On the settings page, on the **Validity and records** tab, click **Consent records**.

Each row is one visitor choice:

| Column | Meaning |
| --- | --- |
| **Time** | when the visitor made the choice (server time) |
| **Consent ID** | a random number the visitor sees in the cookie settings; click it to show all choices of the same visitor |
| **Action** | `accept-all` = accepted all, `reject-all` = rejected all, `custom` = custom selection, `withdraw` = withdrawal |
| **Version** | the policy version the choice relates to |
| **Analytics, Advertising, Ad User Data, Ad Personalization, Personalization** | ✔ = consent given, – = not given |
| **Valid until** | when the choice expires and the banner is shown again |
| **Services** | the services that were on the website at the time of the choice (whom the consent was given to) |

The records contain no IP address or other personal data.

### Proving consent

When a visitor or an authority asks for proof of consent:

1. Ask the visitor for their **Consent ID** – they find it on the website at the bottom of **Cookie Settings** ("Your consent ID").
2. Enter the ID in the **Consent ID** field and click **Search**.
3. Click **Export CSV**. Open the file in Excel; the times in it are in UTC (Czech summer time = +2 h, winter time = +1 h).

An export without filters contains all records (at most 100,000 rows). The **From** and **To** filters limit the period.

## 9. Who can manage the module

The **Administrator** role has access automatically. You grant it to another role in **Security → Roles** with the **Manage Google Consent Mode Settings** permission. The permission allows both the settings and the consent records.

> The permission is security sensitive: whoever has it can insert their own JavaScript into the website (custom services). Grant it only to trusted people.

## 10. Common problems

| Problem | Solution |
| --- | --- |
| The banner is not shown on the website | Check **Enabled Consent Mode**. If you have already made a choice, the banner is shown only after it expires – try a private browser window. In the page preview (Live Preview), the banner is intentionally not shown. |
| The banner keeps showing again and again | The visitor's browser deletes cookies on close, or blocks cookies entirely. Try another browser or a normal (not private) window. |
| After changing the settings, the banner was shown to everyone again | You changed the policy version or the list of services. This is correct – visitors must consent to the new services. |
| The "Cookie settings" link opens nothing | The module is disabled in **Configuration → Features**, or **Enabled Consent Mode** is turned off. |
| Google Analytics does not collect data | Data comes only from visitors who consented to analytics. Check the **Google Tag ID**. |
| There are no records in the consent records | Check **Keep records of consents in the database**. Records are created only from the time this version of the module was enabled. |
| Yellow warning "Cookies of enabled services are missing from the list" | Click **Add suggested cookies**, fill in the empty fields and save. |
| The **Languages** tab is missing | The website has only one language. Add more in **Settings → Localization**. |
| On an English page, some details in the cookie table or the controller are in Czech | These are details you entered or changed yourself. Translate them on the **Languages** tab. The controller is never translated automatically. |
| On an English page, the banner is in Czech | The page does not have English set as its language (the language field of the content item), or Czech texts are filled in on the **Languages** tab. Empty fields show the default English texts. |
| Red warning for Meta Pixel | Tick **Control OrchardCore tracking features by advertising consent**, or disable the Meta Pixel feature. |
