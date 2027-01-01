# Google Consent Mode v2 for Orchard Core

Cookie consent and Google Consent Mode v2 for [Orchard Core](https://orchardcore.net/) 3.0.2 (.NET 10).

The module adds a consent banner and cookie settings to every front-end page and runs tracking scripts only after the visitor consents to their category.

## Features

- Google Consent Mode v2 for Google Analytics, Google Ads and Google Tag Manager
- Meta Pixel, Microsoft Clarity, Seznam Sklik and custom scripts controlled by consent
- Consent records with search and CSV export, stored without IP addresses
- Configurable consent validity: up to 12 months for consent, at least 6 months for rejection
- Cookie list for visitors, with suggestions based on the enabled services
- Banner texts for each language of the website; Czech translation available

## Installation

1. Add the package to your Orchard Core web project:

   ```shell
   dotnet add package PatrikVolka.OrchardCore.GoogleConsent2
   ```

2. Run the website and enable **Google Consent Mode v2** in **Tools → Features**.
3. Open **Settings → Integrations → Google Consent Mode v2** and enter your Google Tag ID.

The theme layout must render the `HeadScript`, `Stylesheet` and `FootScript` resources and the Content zone. The banner is inserted automatically.

For the Czech translation, copy [PV.GoogleConsent2Module.cs.po](https://github.com/patrikvolka/PV.GoogleConsent2Module/blob/main/Localization/cs/PV.GoogleConsent2Module.cs.po) to `Localization/cs/` of your web project.

## Documentation

- Module page: [English](https://patrik-volka.cz/en/portfolio/google-consent-mode-v2-module), [Czech](https://patrik-volka.cz/portfolio/modul-google-consent-mode-v2)
- Source code: [PV.GoogleConsent2Module on GitHub](https://github.com/patrikvolka/PV.GoogleConsent2Module)
- Administrator guide: [English](https://github.com/patrikvolka/PV.GoogleConsent2Module/blob/main/GUIDE.md), [Czech](https://github.com/patrikvolka/PV.GoogleConsent2Module/blob/main/NAVOD.md)
- Developer documentation: [English](https://github.com/patrikvolka/PV.GoogleConsent2Module/blob/main/README.md), [Czech](https://github.com/patrikvolka/PV.GoogleConsent2Module/blob/main/README.cs.md)
- [Report an issue](https://github.com/patrikvolka/PV.GoogleConsent2Module/issues)

The module ID in Orchard Core is `PV.GoogleConsent2Module`. The first three numbers of the package version match the Orchard Core version. The fourth is the package revision.

License: MIT. The module is free, including commercial use, and needs no license key.
