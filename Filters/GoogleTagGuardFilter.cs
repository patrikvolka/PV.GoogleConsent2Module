using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.Filters;

/// <summary>
/// Obal filtrů OrchardCore.Google (Tag Manager, Analytics), které vkládají Google tag do každé stránky
/// bez ohledu na souhlas. Při zapnutém Consent Mode obalený filtr nespustí – Google tag pak načítá
/// jen consent-manager.js po udělení souhlasu. Při vypnutém Consent Mode se chová jako původní filtr.
/// </summary>
public sealed class GoogleTagGuardFilter : IAsyncResultFilter
{
    private readonly Type _innerType;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConsentService _consentService;
    private readonly ILogger<GoogleTagGuardFilter> _logger;

    /// <summary>Vytvoří obal pro filtr daného typu.</summary>
    /// <param name="innerType">Typ původního filtru OrchardCore.</param>
    /// <param name="serviceProvider">Služby požadavku pro vytvoření původního filtru.</param>
    /// <param name="consentService">Služba souhlasu (nastavení modulu).</param>
    /// <param name="logger">Logger.</param>
    public GoogleTagGuardFilter(
        Type innerType,
        IServiceProvider serviceProvider,
        IConsentService consentService,
        ILogger<GoogleTagGuardFilter> logger)
    {
        _innerType = innerType;
        _serviceProvider = serviceProvider;
        _consentService = consentService;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var settings = await _consentService.GetConsentSettingsAsync();
        if (settings.EnableConsentMode)
        {
            await next();
            return;
        }

        if (ActivatorUtilities.CreateInstance(_serviceProvider, _innerType) is IAsyncResultFilter inner)
        {
            await inner.OnResultExecutionAsync(context, next);
            return;
        }

        _logger.LogWarning("Filtr {FilterType} není IAsyncResultFilter, nespustí se.", _innerType.FullName);
        await next();
    }
}

/// <summary>
/// Nahradí v <see cref="MvcOptions.Filters"/> filtry OrchardCore.Google, které vkládají Google tag,
/// obalem <see cref="GoogleTagGuardFilter"/>. Běží jako PostConfigure, tedy až po registraci filtrů
/// ostatními moduly. Typy se hledají podle názvu, modul tak na OrchardCore.Google nezávisí.
/// </summary>
public sealed class GoogleTagGuardMvcOptionsSetup : IPostConfigureOptions<MvcOptions>
{
    /// <summary>Plné názvy filtrů OrchardCore, které vkládají Google tag bez ohledu na souhlas.</summary>
    internal static readonly string[] GuardedFilterTypes =
    [
        "OrchardCore.Google.TagManager.GoogleTagManagerFilter",
        "OrchardCore.Google.Analytics.GoogleAnalyticsFilter",
    ];

    /// <inheritdoc/>
    public void PostConfigure(string? name, MvcOptions options)
    {
        for (var i = 0; i < options.Filters.Count; i++)
        {
            var filter = options.Filters[i];
            var type = filter switch
            {
                TypeFilterAttribute tf => tf.ImplementationType,
                ServiceFilterAttribute sf => sf.ServiceType,
                _ => filter.GetType(),
            };

            if (type.FullName is not { } fullName || !GuardedFilterTypes.Contains(fullName))
            {
                continue;
            }

            options.Filters[i] = new TypeFilterAttribute(typeof(GoogleTagGuardFilter))
            {
                Arguments = [type],
                Order = filter is IOrderedFilter ordered ? ordered.Order : 0,
            };
        }
    }
}
