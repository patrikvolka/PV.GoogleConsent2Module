using PV.GoogleConsent2Module.Models;
using YesSql.Indexes;

namespace PV.GoogleConsent2Module.Indexes;

/// <summary>
/// Index záznamů souhlasu pro vyhledání podle ID souhlasu, data a akce a pro mazání po uplynutí doby uchování.
/// </summary>
public class ConsentRecordIndex : MapIndex
{
    /// <summary>Náhodný identifikátor souhlasu (GUID).</summary>
    public string ConsentId { get; set; } = string.Empty;

    /// <summary>Okamžik přijetí záznamu (UTC).</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>Akce návštěvníka.</summary>
    public string Action { get; set; } = string.Empty;
}

/// <summary>
/// Mapuje <see cref="ConsentRecord"/> na <see cref="ConsentRecordIndex"/>.
/// </summary>
public class ConsentRecordIndexProvider : IndexProvider<ConsentRecord>
{
    /// <inheritdoc/>
    public override void Describe(DescribeContext<ConsentRecord> context)
    {
        context.For<ConsentRecordIndex>()
            .Map(record => new ConsentRecordIndex
            {
                ConsentId = record.ConsentId,
                CreatedUtc = record.CreatedUtc,
                Action = record.Action,
            });
    }
}
