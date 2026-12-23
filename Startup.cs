using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using PV.GoogleConsent2Module.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;
using PV.GoogleConsent2Module.BackgroundTasks;
using PV.GoogleConsent2Module.Indexes;
using OrchardCore.Navigation;
using OrchardCore.ResourceManagement;
using OrchardCore.Security.Permissions;
using PV.GoogleConsent2Module.Filters;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module
{
    public class Startup : StartupBase
    {
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddScoped<IConsentLocalizationService, ConsentLocalizationService>();
            services.AddScoped<IConsentService, ConsentService>();
            services.AddScoped<ICookieCatalog, CookieCatalog>();

            // Evidence souhlasů (doklad o souhlasu) a její pravidelné čištění.
            services.AddScoped<IConsentRecordStore, ConsentRecordStore>();
            services.AddDataMigration<Migrations>();
            services.AddIndexProvider<ConsentRecordIndexProvider>();
            services.AddSingleton<IBackgroundTask, ConsentRecordCleanupBackgroundTask>();

            services.AddNavigationProvider<AdminMenu>();
            services.AddPermissionProvider<Permissions>();

            services.AddTransient<IConfigureOptions<ResourceManagementOptions>, ResourceManagementOptionsConfiguration>();

            // Vkládání banneru a skriptů do front-end stránek
            services.AddScoped<ConsentBannerInjectionFilter>();
            services.Configure<MvcOptions>(options =>
            {
                options.Filters.AddService<ConsentBannerInjectionFilter>();
            });

            // Google tag z OrchardCore.Google (Tag Manager, Analytics) se při zapnutém Consent Mode nevkládá,
            // načte ho až consent-manager.js po souhlasu.
            services.AddTransient<IPostConfigureOptions<MvcOptions>, GoogleTagGuardMvcOptionsSetup>();
        }

        public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
        {
            // Volitelně (ConsentSettings.ProvideTrackingConsent) poskytne ITrackingConsentFeature
            // pro funkce OrchardCore, např. Meta Pixel.
            app.UseMiddleware<TrackingConsentMiddleware>();
        }
    }
}
