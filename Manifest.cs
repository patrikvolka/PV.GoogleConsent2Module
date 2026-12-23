using OrchardCore.Modules.Manifest;

[assembly: Module(
    Name = "Google Consent Mode v2",
    Id = "PV.GoogleConsent2Module",
    Author = "Patrik Volka",
    Website = "https://patrik-volka.cz",
    Version = "3.0.1",
    Description = "Správa souhlasů Google Consent Mode v2; Google tagy načítá až po udělení odpovídajícího souhlasu. Eviduje souhlasy, hlídá jejich platnost a zobrazuje seznam cookies.",
    Dependencies = new[] { "OrchardCore.Settings", "OrchardCore.Resources" },
    Category = "Analytics"
)]
