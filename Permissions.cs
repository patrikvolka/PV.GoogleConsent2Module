using OrchardCore;
using OrchardCore.Security.Permissions;

namespace PV.GoogleConsent2Module
{
    public sealed class Permissions : IPermissionProvider
    {
        // Bezpečnostně kritické: nastavení umožňuje vložit do webu vlastní JavaScript (služby třetích stran).
        public static readonly Permission ManageGoogleConsentSettings = new("ManageGoogleConsentSettings", "Manage Google Consent Mode Settings", isSecurityCritical: true);

        private readonly IEnumerable<Permission> _allPermissions =
        [
            ManageGoogleConsentSettings,
        ];

        public Task<IEnumerable<Permission>> GetPermissionsAsync()
            => Task.FromResult(_allPermissions);

        public IEnumerable<PermissionStereotype> GetDefaultStereotypes() =>
        [
            new PermissionStereotype
            {
                Name = OrchardCoreConstants.Roles.Administrator,
                Permissions = _allPermissions,
            },
        ];
    }
}
