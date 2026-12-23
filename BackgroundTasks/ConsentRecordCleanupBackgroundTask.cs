using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;
using PV.GoogleConsent2Module.Models;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.BackgroundTasks;

/// <summary>
/// Jednou denně (3:30) smaže záznamy o souhlasu starší než doba uchování z nastavení (RecordRetentionMonths).
/// </summary>
[BackgroundTask(
    Title = "Mazání starých záznamů o souhlasu s cookies",
    Schedule = "30 3 * * *",
    Description = "Smaže záznamy o souhlasu starší než doba uchování nastavená v modulu Google Consent Mode v2.")]
public class ConsentRecordCleanupBackgroundTask : IBackgroundTask
{
    /// <inheritdoc/>
    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var consentService = serviceProvider.GetRequiredService<IConsentService>();
        var store = serviceProvider.GetRequiredService<IConsentRecordStore>();
        var logger = serviceProvider.GetRequiredService<ILogger<ConsentRecordCleanupBackgroundTask>>();

        var settings = await consentService.GetConsentSettingsAsync();
        var months = Math.Clamp(settings.RecordRetentionMonths, 12, 120);
        var cutoff = DateTime.UtcNow.AddMonths(-months);

        var deleted = await store.DeleteOlderThanAsync(cutoff, cancellationToken);
        if (deleted > 0)
        {
            logger.LogInformation("Smazáno {Count} záznamů o souhlasu starších než {Cutoff:O}.", deleted, cutoff);
        }
    }
}
