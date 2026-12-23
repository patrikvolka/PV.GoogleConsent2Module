using OrchardCore.Data.Migration;
using PV.GoogleConsent2Module.Indexes;
using YesSql.Sql;

namespace PV.GoogleConsent2Module;

/// <summary>
/// Vytváří indexovou tabulku evidence souhlasů (dokumenty <see cref="Models.ConsentRecord"/>).
/// </summary>
public class Migrations : DataMigration
{
    /// <summary>Vytvoří indexovou tabulku záznamů souhlasu.</summary>
    /// <returns>Číslo verze schématu.</returns>
    public async Task<int> Create()
    {
        await SchemaBuilder.CreateMapIndexTableAsync<ConsentRecordIndex>(table => table
            .Column<string>(nameof(ConsentRecordIndex.ConsentId), c => c.WithLength(36))
            .Column<DateTime>(nameof(ConsentRecordIndex.CreatedUtc))
            .Column<string>(nameof(ConsentRecordIndex.Action), c => c.WithLength(16)));

        await SchemaBuilder.AlterIndexTableAsync<ConsentRecordIndex>(table => table
            .CreateIndex("IDX_ConsentRecord_ConsentId", "DocumentId", nameof(ConsentRecordIndex.ConsentId), nameof(ConsentRecordIndex.CreatedUtc)));

        await SchemaBuilder.AlterIndexTableAsync<ConsentRecordIndex>(table => table
            .CreateIndex("IDX_ConsentRecord_CreatedUtc", "DocumentId", nameof(ConsentRecordIndex.CreatedUtc)));

        return 1;
    }
}
