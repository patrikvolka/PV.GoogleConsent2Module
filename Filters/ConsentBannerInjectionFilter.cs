using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Layout;
using OrchardCore.ResourceManagement;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.Filters;

/// <summary>
/// Vkládá consent skripty a banner do všech front-end stránek.
/// Inline konfigurace jde přes ResourceManager do &lt;resources type="HeadScript" /&gt;,
/// consent-manager.js do &lt;resources type="FootScript" /&gt; a styl do &lt;resources type="Stylesheet" /&gt;.
/// Banner se vkládá jako shape do zóny Content, kterou vykresluje každé téma (RenderBodyAsync).
/// </summary>
public class ConsentBannerInjectionFilter : IAsyncResultFilter
{
    private const string InjectedItemKey = "PV.GoogleConsent2Module.ConsentInjected";

    // Značka náhledu PV.LivePreview (LivePreviewController.IsRenderingItemKey) – náhled není návštěva,
    // banner ani skripty služeb třetích stran do něj nepatří. Řetězec místo reference na modul.
    private const string LivePreviewItemKey = "PV.LivePreview.IsRendering";

    private readonly ILayoutAccessor _layoutAccessor;
    private readonly IShapeFactory _shapeFactory;
    private readonly IConsentService _consentService;
    private readonly IResourceManager _resourceManager;
    private readonly ILogger<ConsentBannerInjectionFilter> _logger;

    public ConsentBannerInjectionFilter(
        ILayoutAccessor layoutAccessor,
        IShapeFactory shapeFactory,
        IConsentService consentService,
        IResourceManager resourceManager,
        ILogger<ConsentBannerInjectionFilter> logger)
    {
        _layoutAccessor = layoutAccessor;
        _shapeFactory = shapeFactory;
        _consentService = consentService;
        _resourceManager = resourceManager;
        _logger = logger;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var httpContext = context.HttpContext;

        if (AdminAttribute.IsApplied(httpContext)
            || !(context.Result is ViewResult || context.Result is PageResult)
            || httpContext.Items.ContainsKey(InjectedItemKey)
            || httpContext.Items.ContainsKey(LivePreviewItemKey))
        {
            await next();
            return;
        }

        try
        {
            var settings = await _consentService.GetConsentSettingsAsync();
            if (settings.EnableConsentMode)
            {
                // Pojistka proti dvojímu vložení (např. re-execute chybové stránky).
                httpContext.Items[InjectedItemKey] = true;

                // Inline konfigurace a výchozí stav Consent Mode musí být v <head> před jakýmkoli Google tagem.
                _resourceManager.RegisterHeadScript(new HtmlString(await _consentService.GenerateConsentScriptAsync()));
                _resourceManager.RegisterResource("script", ResourceManagementOptionsConfiguration.ScriptName).AtFoot();
                _resourceManager.RegisterResource("stylesheet", ResourceManagementOptionsConfiguration.StyleName);

                // Služby třetích stran jako inertní <template>; aktivuje je consent-manager.js až po souhlasu.
                var thirdPartyTemplates = await _consentService.GenerateThirdPartyTemplatesAsync();
                if (!string.IsNullOrEmpty(thirdPartyTemplates))
                {
                    _resourceManager.RegisterFootScript(new HtmlString(thirdPartyTemplates));
                }

                var layout = await _layoutAccessor.GetLayoutAsync();
                var bannerShape = await _shapeFactory.CreateAsync("PV_GoogleConsent2Module_ConsentBanner");
                await layout.Zones["Content"].AddAsync(bannerShape, "after");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ConsentBannerInjectionFilter: Nepodařilo se vložit consent skripty nebo banner.");
        }

        await next();
    }
}
