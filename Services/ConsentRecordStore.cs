using PV.GoogleConsent2Module.Indexes;
using PV.GoogleConsent2Module.Models;
using YesSql;
using YesSql.Services;

namespace PV.GoogleConsent2Module.Services;

/// <summary>
/// Evidence záznamů souhlasu v databázi webu (dokumenty <see cref="ConsentRecord"/>).
/// </summary>
public interface IConsentRecordStore
{
    /// <summary>Uloží záznam a hned ho potvrdí (nezávisle na zbytku požadavku).</summary>
    /// <param name="record">Záznam k uložení.</param>
    Task AddAsync(ConsentRecord record);

    /// <summary>Vyhledá záznamy, nejnovější první.</summary>
    /// <param name="consentId">ID souhlasu (přesná shoda), prázdné = všechny.</param>
    /// <param name="fromUtc">Od (včetně), nebo null.</param>
    /// <param name="toUtc">Do (vyjma), nebo null.</param>
    /// <param name="skip">Počet přeskočených záznamů.</param>
    /// <param name="take">Počet vrácených záznamů.</param>
    /// <returns>Stránka záznamů a celkový počet odpovídajících záznamů.</returns>
    Task<(IReadOnlyList<ConsentRecord> Items, int Total)> QueryAsync(string? consentId, DateTime? fromUtc, DateTime? toUtc, int skip, int take);

    /// <summary>Smaže záznamy přijaté před zadaným okamžikem (po dávkách).</summary>
    /// <param name="cutoffUtc">Hranice; starší záznamy se smažou.</param>
    /// <param name="cancellationToken">Zrušení mezi dávkami.</param>
    /// <returns>Počet smazaných záznamů.</returns>
    Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IConsentRecordStore"/>
public class ConsentRecordStore : IConsentRecordStore
{
    private const int DeleteBatchSize = 500;
    private readonly ISession _session;

    /// <summary>Vytvoří úložiště nad YesSql session aktuálního tenantu.</summary>
    public ConsentRecordStore(ISession session)
    {
        _session = session;
    }

    /// <inheritdoc/>
    public async Task AddAsync(ConsentRecord record)
    {
        await _session.SaveAsync(record);
        await _session.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task<(IReadOnlyList<ConsentRecord> Items, int Total)> QueryAsync(string? consentId, DateTime? fromUtc, DateTime? toUtc, int skip, int take)
    {
        var query = _session.Query<ConsentRecord, ConsentRecordIndex>();

        if (!string.IsNullOrWhiteSpace(consentId))
        {
            var id = consentId.Trim();
            query = query.Where(i => i.ConsentId == id);
        }

        if (fromUtc.HasValue)
        {
            var from = fromUtc.Value;
            query = query.Where(i => i.CreatedUtc >= from);
        }

        if (toUtc.HasValue)
        {
            var to = toUtc.Value;
            query = query.Where(i => i.CreatedUtc < to);
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(i => i.CreatedUtc).Skip(skip).Take(take).ListAsync();
        return (items.ToList(), total);
    }

    /// <inheritdoc/>
    public async Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        var deleted = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            var batch = (await _session
                .Query<ConsentRecord, ConsentRecordIndex>(i => i.CreatedUtc < cutoffUtc)
                .Take(DeleteBatchSize)
                .ListAsync()).ToList();

            if (batch.Count == 0)
            {
                break;
            }

            foreach (var record in batch)
            {
                _session.Delete(record);
            }

            await _session.SaveChangesAsync();
            deleted += batch.Count;

            if (batch.Count < DeleteBatchSize)
            {
                break;
            }
        }

        return deleted;
    }
}
