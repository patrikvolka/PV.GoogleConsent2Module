using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace PV.GoogleConsent2Module
{
    public class AdminMenu : AdminNavigationProvider
    {
        private static readonly RouteValueDictionary _routeValues = new()
        {
            {"area", "PV.GoogleConsent2Module"},
            {"groupId", "googleConsent" },
        };

        internal readonly IStringLocalizer S;

        public AdminMenu(IStringLocalizer<AdminMenu> localizer)
        {
            S = localizer;
        }

        protected override ValueTask BuildAsync(NavigationBuilder builder)
        {
            builder
                .Add(S["Settings"], configuration => configuration
                    .Add(S["Integrations"], S["Integrations"].PrefixPosition(), settings => settings
                        .Add(S["Google Consent Mode v2"], "1", entry => entry
                            .AddClass("google-consent")
                            .Id("googleConsent")
                            .Action("Index", "Admin", _routeValues)
                            .Permission(Permissions.ManageGoogleConsentSettings)
                            .LocalNav()
                        ),
                    priority: 1)
                );

            return ValueTask.CompletedTask;
        }
    }
}