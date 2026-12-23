using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PV.GoogleConsent2Module.Models;

namespace PV.GoogleConsent2Module.Services;

/// <summary>
/// Vytváří kód služeb třetích stran zabalený do &lt;template data-consent-category&gt;.
/// Obsah &lt;template&gt; je pro prohlížeč inertní (skripty se nespustí, obrázky nenačtou);
/// consent-manager.js ho aktivuje až po souhlasu s danou kategorií.
///
/// Předvolby používají oficiální API pro souhlas (ověřeno v dokumentaci 2026-11):
/// - Microsoft Clarity: window.clarity('consentv2', { ad_Storage, analytics_Storage }), smazání cookies clarity('consent', false)
///   https://learn.microsoft.com/en-us/clarity/setup-and-installation/clarity-consent-api-v2
/// - Seznam Sklik (SEM): https://l.seznam.cz/sul.js?id=…, SEM('updateConsent', { consent_mode: {…} }) před SEM('track', 'PageView')
///   https://napoveda.sklik.cz/merici-skripty/seznam-event-measurement/konfigurace-sem/consent-a-sprava-souhlasu/
/// Na změnu souhlasu reagují přes událost "pv-consent-change" (detail.state = nový stav).
/// </summary>
public static partial class ThirdPartyScriptBuilder
{
    public const int MaxCodeLength = 20_000;

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    public static partial Regex ProviderIdRegex();

    [GeneratedRegex(@"^[A-Za-z0-9_.\-]+\*?$")]
    public static partial Regex CookieNameRegex();

    public static string DefaultName(string type) => type switch
    {
        ThirdPartyService.TypeClarity => "Microsoft Clarity",
        ThirdPartyService.TypeSklik => "Seznam Sklik",
        _ => string.Empty,
    };

    /// <summary>Kategorie předvolby je pevná: Clarity = analytika, Sklik = reklama.</summary>
    public static string? FixedCategory(string type) => type switch
    {
        ThirdPartyService.TypeClarity => ThirdPartyService.CategoryAnalytics,
        ThirdPartyService.TypeSklik => ThirdPartyService.CategoryAdvertising,
        _ => null,
    };

    /// <summary>Cookies, které předvolba nastavuje na doméně webu (cookies na doméně poskytovatele smazat nejde).</summary>
    public static string DefaultCookies(string type) => type switch
    {
        ThirdPartyService.TypeClarity => "_clck, _clsk",
        ThirdPartyService.TypeSklik => "sid, udid",
        _ => string.Empty,
    };

    public static IEnumerable<string> ParseCookies(string? cookies)
        => (cookies ?? string.Empty)
            .Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Where(c => CookieNameRegex().IsMatch(c))
            .Distinct(StringComparer.Ordinal);

    public static string BuildTemplates(IEnumerable<ThirdPartyService> services)
    {
        var sb = new StringBuilder();
        foreach (var service in services)
        {
            var code = BuildCode(service);
            if (string.IsNullOrWhiteSpace(code))
            {
                continue;
            }

            sb.Append("<template data-consent-category=\"").Append(WebUtility.HtmlEncode(service.Category))
              .Append("\" data-consent-service=\"").Append(WebUtility.HtmlEncode(service.Name)).Append("\">")
              .Append(code)
              .AppendLine("</template>");
        }

        return sb.ToString();
    }

    private static string BuildCode(ThirdPartyService service) => service.Type switch
    {
        ThirdPartyService.TypeClarity when ProviderIdRegex().IsMatch(service.ProviderId) => ClarityCode(service.ProviderId),
        ThirdPartyService.TypeSklik when ProviderIdRegex().IsMatch(service.ProviderId) => SklikCode(service.ProviderId),
        ThirdPartyService.TypeCustom => service.Code,
        _ => string.Empty,
    };

    private static string ClarityCode(string projectId) => $$"""
        <script>
        (function(c,l,a,r,i,t,y){c[a]=c[a]||function(){(c[a].q=c[a].q||[]).push(arguments)};t=l.createElement(r);t.async=1;t.src="https://www.clarity.ms/tag/"+i;y=l.getElementsByTagName(r)[0];y.parentNode.insertBefore(t,y);})(window,document,"clarity","script",{{JsonSerializer.Serialize(projectId)}});
        (function(){
            function send(s){
                window.clarity('consentv2', { ad_Storage: s.adStorage ? 'granted' : 'denied', analytics_Storage: s.analyticsStorage ? 'granted' : 'denied' });
            }
            send(window.ConsentManager.currentConsent);
            window.addEventListener('pv-consent-change', function(e){
                send(e.detail.state);
                if (!e.detail.state.analyticsStorage) { window.clarity('consent', false); }
            });
        })();
        </script>
        """;

    private static string SklikCode(string semId) => $$"""
        <script src="https://l.seznam.cz/sul.js?id={{Uri.EscapeDataString(semId)}}"></script>
        <script>
        (function(){
            if (typeof window.SEM !== 'function') { return; }
            function mode(s){
                function g(b){ return b ? 'granted' : 'denied'; }
                return { consent_mode: { ad_storage: g(s.adStorage), ad_user_data: g(s.adUserData), ad_personalization: g(s.adPersonalization), analytics_storage: g(s.analyticsStorage), functionality_storage: 'granted' } };
            }
            SEM('updateConsent', mode(window.ConsentManager.currentConsent));
            SEM('track', 'PageView');
            window.addEventListener('pv-consent-change', function(e){ SEM('updateConsent', mode(e.detail.state)); });
        })();
        </script>
        """;
}
