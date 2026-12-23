/*
 * PV.GoogleConsent2Module – správa souhlasu s cookies (Google Consent Mode v2).
 *
 * Konfiguraci (window.ConsentConfig), funkci gtag() a výchozí stav souhlasu vkládá server
 * inline do <head> (ConsentService.GenerateConsentScriptAsync), ještě před tímto souborem.
 * Google tag se načte až po udělení souhlasu.
 *
 * Veřejné API pro šablony tématu: window.ConsentManager.showConsentModal(), .revokeConsent().
 * Prvky banneru se ovládají atributem data-consent-action (accept-all, reject-all,
 * open-settings, close-settings, save-settings). Nastavení cookies otevře také každý odkaz
 * s adresou končící #nastaveni-cookies nebo #cookie-settings (např. odkaz v patičce z menu)
 * a načtení stránky s touto kotvou v URL.
 *
 * Platnost volby: udělený souhlas config.consentValidityMonths (12), odmítnutí všech volitelných
 * kategorií config.rejectionValidityMonths (6) od okamžiku volby. Pak se lišta zobrazí znovu.
 *
 * Skripty podléhající souhlasu (služby třetích stran z administrace, konverzní kódy v šabloně):
 *   <template data-consent-category="analytics|advertising|personalization"> … </template>
 *   <script type="text/plain" data-consent-category="…"> … </script>
 * Aktivují se až po souhlasu s kategorií, postupně v pořadí: nejdřív služby (data-consent-service),
 * pak ostatní bloky; externí skript se vždy načte dřív, než se spustí následující kód.
 * Po každé změně souhlasu se na window vyvolá událost "pv-consent-change" (detail.state, detail.previous).
 */
(function () {
    'use strict';

    const config = window.ConsentConfig;
    if (!config) {
        return;
    }

    const OPTIONAL_KEYS = ['analyticsStorage', 'adStorage', 'adUserData', 'adPersonalization', 'personalizationStorage'];
    const CHECKBOX_IDS = {
        analyticsStorage: 'analytics-storage',
        adStorage: 'ad-storage',
        adUserData: 'ad-user-data',
        adPersonalization: 'ad-personalization',
        personalizationStorage: 'personalization-storage'
    };
    // Cookies Google Analytics / Ads a Meta Pixelu, které se mažou po odvolání souhlasu.
    const TRACKING_COOKIE_PATTERN = /^(_ga|_ga_.+|_gid|_gat.*|_gcl_.+|_gac_.+|_dc_gtm_.+|FPID|FPLC|_fbp|_fbc)$/;

    // Cookies služeb třetích stran z administrace ("_clck", "_cl*" …).
    const SERVICE_COOKIE_PATTERNS = (config.serviceCookies || []).map(p =>
        new RegExp('^' + p.replace(/[.+?^${}()|[\]\\]/g, '\\$&').replace(/\*$/, '.*') + '$'));

    // Kategorie skriptů → klíč souhlasu.
    const CATEGORY_KEYS = {
        analytics: 'analyticsStorage',
        advertising: 'adStorage',
        personalization: 'personalizationStorage'
    };
    const CONSENT_SELECTOR = 'template[data-consent-category], script[type="text/plain"][data-consent-category]';

    // Kotvy odkazů, které otevřou nastavení cookies (odkaz v patičce lze vložit i přes menu bez HTML atributů).
    const SETTINGS_HASHES = ['#nastaveni-cookies', '#cookie-settings'];

    // Hodnota z cookie: nové cookies jsou v camelCase, starší ze serveru v PascalCase.
    function prop(state, key) {
        return state[key] ?? state[key.charAt(0).toUpperCase() + key.slice(1)];
    }

    function hasOptionalConsent(state) {
        return OPTIONAL_KEYS.some(k => prop(state, k) === true);
    }

    // Přičte měsíce jako DateTimeOffset.AddMonths na serveru (31. 1. + 1 měsíc = 28./29. 2.).
    function addMonths(date, months) {
        const d = new Date(date.getTime());
        const day = d.getUTCDate();
        d.setUTCDate(1);
        d.setUTCMonth(d.getUTCMonth() + months);
        const lastDay = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + 1, 0)).getUTCDate();
        d.setUTCDate(Math.min(day, lastDay));
        return d;
    }

    // Konec platnosti volby: souhlas po consentValidityMonths, odmítnutí po rejectionValidityMonths.
    function expiryOf(state) {
        const time = new Date(prop(state, 'timestamp'));
        if (isNaN(time.getTime())) {
            return null;
        }
        return addMonths(time, hasOptionalConsent(state) ? config.consentValidityMonths : config.rejectionValidityMonths);
    }

    function isSettingsLink(el) {
        const href = el.getAttribute('href') || '';
        return SETTINGS_HASHES.some(h => href.endsWith(h));
    }

    function isTrackingCookie(name) {
        return TRACKING_COOKIE_PATTERN.test(name) || SERVICE_COOKIE_PATTERNS.some(r => r.test(name));
    }

    // Vytvoří spustitelnou kopii <script> (vložený klon by se nespustil).
    function cloneScript(source) {
        const script = document.createElement('script');
        Array.from(source.attributes).forEach(a => {
            if (a.name !== 'type' && a.name !== 'data-consent-category' && a.name !== 'data-consent-service') {
                script.setAttribute(a.name, a.value);
            }
        });
        const type = source.getAttribute('type');
        if (type && type !== 'text/plain') {
            script.setAttribute('type', type);
        }
        script.text = source.text;
        return script;
    }

    // Vloží uzel za kotvu; externí skript počká na načtení, aby navazující kód našel jeho API.
    function insertNode(node, parent, before) {
        return new Promise(resolve => {
            if (node.tagName === 'SCRIPT' && node.src) {
                node.async = false;
                node.onload = node.onerror = () => resolve();
                parent.insertBefore(node, before);
            } else {
                parent.insertBefore(node, before);
                resolve();
            }
        });
    }

    async function activateElement(el) {
        el.setAttribute('data-consent-activated', '');
        const parent = el.parentNode;
        const anchor = el.nextSibling;

        if (el.tagName === 'SCRIPT') {
            await insertNode(cloneScript(el), parent, anchor);
            return;
        }

        // <template>: projde obsah v pořadí, skripty nahradí spustitelnými kopiemi.
        for (const child of Array.from(el.content.childNodes)) {
            if (child.nodeType === Node.ELEMENT_NODE && child.tagName === 'SCRIPT') {
                await insertNode(cloneScript(child), parent, anchor);
            } else {
                const copy = document.importNode(child, true);
                copy.querySelectorAll && copy.querySelectorAll('script').forEach(s => s.replaceWith(cloneScript(s)));
                await insertNode(copy, parent, anchor);
            }
        }
    }

    function stateWith(value) {
        const state = { functionalityStorage: true, securityStorage: true };
        OPTIONAL_KEYS.forEach(k => { state[k] = value; });
        return state;
    }

    function newConsentId() {
        if (window.crypto && crypto.randomUUID) {
            return crypto.randomUUID();
        }
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, c => {
            const r = Math.random() * 16 | 0;
            return (c === 'x' ? r : (r & 0x3 | 0x8)).toString(16);
        });
    }

    const manager = {
        currentConsent: config.currentConsent,
        googleTagLoaded: false,
        lastFocused: null,

        // Uložená volba, nebo null, pokud chybí, je poškozená, patří ke starší verzi zásad nebo vypršela.
        getStoredConsent: function () {
            const prefix = config.cookieName + '=';
            const raw = document.cookie.split(';').map(c => c.trim()).find(c => c.startsWith(prefix));
            if (!raw) {
                return null;
            }
            try {
                const state = JSON.parse(decodeURIComponent(raw.substring(prefix.length)));
                if (prop(state, 'consentVersion') !== config.consentRevision) {
                    return null;
                }
                const expiry = expiryOf(state);
                return expiry && expiry > new Date() ? state : null;
            } catch (e) {
                return null;
            }
        },

        hasStoredConsent: function () {
            return this.getStoredConsent() !== null;
        },

        // Cookie platí do konce platnosti volby. Server ji při záznamu nastaví znovu hlavičkou Set-Cookie,
        // protože Safari cookies zapsané skriptem zkracuje na 7 dní.
        saveConsentCookie: function (consentState) {
            const expiry = expiryOf(consentState);
            const maxAge = expiry ? Math.max(0, Math.floor((expiry.getTime() - Date.now()) / 1000)) : 0;
            document.cookie = config.cookieName + '=' + encodeURIComponent(JSON.stringify(consentState)) +
                '; max-age=' + maxAge + '; path=' + config.cookiePath + '; SameSite=Lax' +
                (location.protocol === 'https:' ? '; Secure' : '');
        },

        // Odešle volbu na server: záznam jako doklad o souhlasu a cookie přes Set-Cookie.
        recordConsent: function (consentState) {
            fetch(config.endpoint, {
                method: 'POST',
                keepalive: true,
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(consentState)
            }).catch(error => console.warn('Consent could not be recorded on the server.', error));
        },

        deleteConsentCookie: function () {
            document.cookie = config.cookieName + '=; max-age=0; path=' + config.cookiePath + '; SameSite=Lax';
        },

        // Smaže sledovací cookies (Google, Meta) pro aktuální doménu i všechny nadřazené domény.
        deleteTrackingCookies: function () {
            const names = document.cookie.split(';').map(c => c.split('=')[0].trim()).filter(isTrackingCookie);
            const parts = location.hostname.split('.');
            const domains = [''];
            for (let i = 0; i < parts.length - 1; i++) {
                domains.push('; domain=.' + parts.slice(i).join('.'));
            }
            names.forEach(name => domains.forEach(domain => {
                document.cookie = name + '=; max-age=0; path=/' + domain;
            }));
        },

        // true, pokud nová volba odebírá dříve udělený souhlas v některé volitelné kategorii.
        isConsentReduced: function (previous, next) {
            if (!previous) {
                return false;
            }
            return OPTIONAL_KEYS.some(k => previous[k] === true && next[k] !== true);
        },

        loadGoogleTag: function () {
            if (!config.googleTagId || this.googleTagLoaded) {
                return;
            }
            this.googleTagLoaded = true;

            const script = document.createElement('script');
            script.async = true;
            if (config.googleTagId.startsWith('GTM-')) {
                window.dataLayer.push({ 'gtm.start': new Date().getTime(), event: 'gtm.js' });
                script.src = 'https://www.googletagmanager.com/gtm.js?id=' + encodeURIComponent(config.googleTagId);
            } else {
                gtag('js', new Date());
                gtag('config', config.googleTagId);
                script.src = 'https://www.googletagmanager.com/gtag/js?id=' + encodeURIComponent(config.googleTagId);
            }
            script.onerror = () => {
                this.googleTagLoaded = false;
                console.error('Google tag could not be loaded.');
            };
            document.head.appendChild(script);
        },

        applyConsent: function (consentState) {
            const value = key => consentState[key] ? 'granted' : 'denied';
            gtag('consent', 'update', {
                'analytics_storage': value('analyticsStorage'),
                'ad_storage': value('adStorage'),
                'ad_user_data': value('adUserData'),
                'ad_personalization': value('adPersonalization'),
                'personalization_storage': value('personalizationStorage'),
                'functionality_storage': value('functionalityStorage'),
                'security_storage': value('securityStorage')
            });

            if (OPTIONAL_KEYS.some(k => consentState[k])) {
                this.loadGoogleTag();
            }

            this.activateConsentScripts(consentState);
        },

        activatedScripts: 0,
        activation: Promise.resolve(),

        // Aktivuje dosud neaktivované bloky, jejichž kategorie má souhlas. Běží postupně (řetězí se).
        activateConsentScripts: function (consentState) {
            this.activation = this.activation.then(async () => {
                const all = Array.from(document.querySelectorAll(CONSENT_SELECTOR))
                    .filter(el => !el.hasAttribute('data-consent-activated'))
                    .filter(el => consentState[CATEGORY_KEYS[el.getAttribute('data-consent-category')]] === true);
                const ordered = all.filter(el => el.hasAttribute('data-consent-service'))
                    .concat(all.filter(el => !el.hasAttribute('data-consent-service')));

                for (const el of ordered) {
                    try {
                        await activateElement(el);
                        this.activatedScripts++;
                    } catch (e) {
                        console.error('Consent script could not be activated.', e);
                    }
                }
            });
            return this.activation;
        },

        notifyConsentChange: function (state, previous) {
            window.dispatchEvent(new CustomEvent('pv-consent-change', { detail: { state: state, previous: previous } }));
        },

        // action: accept-all | reject-all | custom (zaznamená se jako doklad o souhlasu).
        updateConsent: function (consentState, action) {
            const previous = this.getStoredConsent();
            const reduced = this.isConsentReduced(previous ? this.currentConsent : null, consentState);
            const adGranted = consentState.adStorage === true && !(previous && this.currentConsent.adStorage === true);

            consentState = Object.assign({}, consentState, {
                consentId: (previous && prop(previous, 'consentId')) || this.lastConsentId || newConsentId(),
                consentVersion: config.consentRevision,
                timestamp: new Date().toISOString(),
                action: action || 'custom'
            });

            const before = this.currentConsent;

            // currentConsent musí být nastavený dřív, než se aktivují skripty služeb (čtou ho).
            this.currentConsent = consentState;
            this.saveConsentCookie(consentState);
            this.applyConsent(consentState);
            this.notifyConsentChange(consentState, before);

            // Záznam volby na serveru (doklad o souhlasu); v cookie je uložená i při selhání požadavku.
            this.recordConsent(consentState);

            this.hideConsentBanner();

            if (reduced) {
                this.withdrawTracking();
            } else if (adGranted && config.serverTracking) {
                // Meta Pixel z OrchardCore vkládá server jen s reklamním souhlasem – objeví se po znovunačtení.
                location.reload();
            }
        },

        // Po odebrání souhlasu smaže sledovací cookies. Už načtené skripty (Google tag, Meta Pixel,
        // služby třetích stran) nejde zastavit, proto se stránka znovu načte. Krátká prodleva dá
        // službám čas zpracovat událost pv-consent-change (např. Clarity smaže své cookies).
        withdrawTracking: function () {
            this.deleteTrackingCookies();
            if (this.googleTagLoaded || typeof window.fbq === 'function' || this.activatedScripts > 0) {
                setTimeout(() => {
                    this.deleteTrackingCookies();
                    location.reload();
                }, 300);
            }
        },

        // Odvolá souhlas: zaznamená odvolání, smaže cookie se souhlasem i sledovací cookies a znovu zobrazí lištu.
        revokeConsent: function () {
            const before = this.currentConsent;
            const hadConsent = this.isConsentReduced(before, {});
            const stored = this.getStoredConsent();

            // Stejné ID souhlasu, aby se odvolání v evidenci dalo spárovat s původním souhlasem.
            this.lastConsentId = (stored && prop(stored, 'consentId')) || this.lastConsentId || null;
            if (this.lastConsentId) {
                this.recordConsent(Object.assign(stateWith(false), {
                    consentId: this.lastConsentId,
                    consentVersion: config.consentRevision,
                    timestamp: new Date().toISOString(),
                    action: 'withdraw'
                }));
            }

            this.currentConsent = stateWith(false);
            this.applyConsent(this.currentConsent);
            this.notifyConsentChange(this.currentConsent, before);
            this.deleteConsentCookie();
            if (hadConsent) {
                this.withdrawTracking();
            }
            this.showConsentBanner();
        },

        acceptAll: function () {
            this.hideConsentModal();
            this.updateConsent(stateWith(true), 'accept-all');
        },

        rejectAll: function () {
            this.hideConsentModal();
            this.updateConsent(stateWith(false), 'reject-all');
        },

        saveCustomConsent: function () {
            const state = stateWith(false);
            OPTIONAL_KEYS.forEach(k => {
                const el = document.getElementById(CHECKBOX_IDS[k]);
                state[k] = !!(el && el.checked);
            });
            this.hideConsentModal();
            this.updateConsent(state, 'custom');
        },

        // Zobrazí v nastavení ID souhlasu, datum volby a konec platnosti (návštěvník se na ně může odvolat).
        renderConsentStatus: function () {
            const status = document.getElementById('consent-status');
            if (!status) {
                return;
            }
            const stored = this.getStoredConsent();
            const id = stored && prop(stored, 'consentId');
            status.hidden = !id;
            if (!id) {
                return;
            }
            const format = d => d ? d.toLocaleDateString(document.documentElement.lang || undefined) : '';
            const field = name => status.querySelector('[data-consent-field="' + name + '"]');
            field('id').textContent = id;
            field('timestamp').textContent = format(new Date(prop(stored, 'timestamp')));
            field('expires').textContent = format(expiryOf(stored));
        },

        showConsentBanner: function () {
            const banner = document.getElementById('consent-banner');
            if (banner) {
                banner.style.display = 'block';
            }
        },

        hideConsentBanner: function () {
            const banner = document.getElementById('consent-banner');
            if (banner) {
                banner.style.display = 'none';
            }
        },

        showConsentModal: function () {
            const modal = document.getElementById('consent-modal');
            if (!modal) {
                this.showConsentBanner();
                return;
            }

            // Bez platného souhlasu jsou všechny volitelné kategorie odškrtnuté.
            const state = this.hasStoredConsent() ? this.currentConsent : {};
            OPTIONAL_KEYS.forEach(k => {
                const el = document.getElementById(CHECKBOX_IDS[k]);
                if (el) {
                    el.checked = state[k] === true;
                }
            });
            this.renderConsentStatus();

            this.lastFocused = document.activeElement;
            modal.style.display = 'flex';
            const first = this.getFocusable(modal)[0];
            if (first) {
                first.focus();
            }
        },

        hideConsentModal: function () {
            const modal = document.getElementById('consent-modal');
            if (!modal || modal.style.display === 'none') {
                return;
            }
            modal.style.display = 'none';
            if (this.lastFocused && typeof this.lastFocused.focus === 'function') {
                this.lastFocused.focus();
            }
            this.lastFocused = null;
        },

        getFocusable: function (container) {
            return Array.from(container.querySelectorAll('button, [href], input:not([disabled]), select, textarea, [tabindex]:not([tabindex="-1"])'))
                .filter(el => el.offsetParent !== null);
        }
    };

    const actions = {
        'accept-all': () => manager.acceptAll(),
        'reject-all': () => manager.rejectAll(),
        'open-settings': () => manager.showConsentModal(),
        'close-settings': () => manager.hideConsentModal(),
        'save-settings': () => manager.saveCustomConsent()
    };

    document.addEventListener('click', function (e) {
        const target = e.target.closest('[data-consent-action]');
        if (target && actions[target.dataset.consentAction]) {
            e.preventDefault();
            actions[target.dataset.consentAction]();
            return;
        }

        // Odkaz „Nastavení cookies“ (např. v patičce) s kotvou #nastaveni-cookies / #cookie-settings.
        const link = e.target.closest('a[href]');
        if (link && isSettingsLink(link)) {
            e.preventDefault();
            manager.showConsentModal();
            return;
        }

        // Klik na ztmavené pozadí zavře modální okno.
        if (e.target.id === 'consent-modal') {
            manager.hideConsentModal();
        }
    });

    // Esc zavře modální okno, Tab drží fokus uvnitř něj.
    document.addEventListener('keydown', function (e) {
        const modal = document.getElementById('consent-modal');
        if (!modal || modal.style.display === 'none') {
            return;
        }

        if (e.key === 'Escape') {
            manager.hideConsentModal();
            return;
        }

        if (e.key === 'Tab') {
            const focusable = manager.getFocusable(modal);
            if (focusable.length === 0) {
                return;
            }
            const first = focusable[0];
            const last = focusable[focusable.length - 1];
            if (e.shiftKey && document.activeElement === first) {
                e.preventDefault();
                last.focus();
            } else if (!e.shiftKey && document.activeElement === last) {
                e.preventDefault();
                first.focus();
            }
        }
    });

    function init() {
        if (manager.hasStoredConsent()) {
            manager.applyConsent(manager.currentConsent);
        } else {
            manager.showConsentBanner();
        }

        // Stránka otevřená s kotvou #nastaveni-cookies (odkaz z jiné stránky nebo e-mailu).
        if (SETTINGS_HASHES.includes(location.hash)) {
            manager.showConsentModal();
        }
    }

    window.ConsentManager = manager;

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
