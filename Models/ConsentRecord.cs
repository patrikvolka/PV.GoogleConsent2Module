namespace PV.GoogleConsent2Module.Models;

/// <summary>
/// Záznam o volbě návštěvníka (doklad o souhlasu podle čl. 7 odst. 1 GDPR). Ukládá se jako dokument
/// YesSql v databázi webu (index <see cref="Indexes.ConsentRecordIndex"/>). Neobsahuje IP adresu ani jiné
/// osobní údaje: návštěvníka identifikuje jen náhodné <see cref="ConsentId"/> z jeho cookie.
/// </summary>
public class ConsentRecord
{
    /// <summary>Id dokumentu (YesSql).</summary>
    public long Id { get; set; }

    /// <summary>Náhodný identifikátor souhlasu (GUID) uložený v cookie návštěvníka.</summary>
    public string ConsentId { get; set; } = string.Empty;

    /// <summary>Okamžik přijetí záznamu serverem (UTC).</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>Do kdy volba platí (UTC); pak se návštěvníkovi znovu zobrazí lišta.</summary>
    public DateTime ExpiresUtc { get; set; }

    /// <summary>Akce návštěvníka (<see cref="ConsentState.Actions"/>).</summary>
    public string Action { get; set; } = ConsentState.ActionCustom;

    /// <summary>Efektivní verze zásad (včetně otisku seznamu služeb), ke které se volba vztahuje.</summary>
    public string ConsentVersion { get; set; } = string.Empty;

    /// <summary>Souhlas s analytickými cookies.</summary>
    public bool AnalyticsStorage { get; set; }

    /// <summary>Souhlas s reklamními cookies.</summary>
    public bool AdStorage { get; set; }

    /// <summary>Souhlas s odesíláním uživatelských dat pro reklamu.</summary>
    public bool AdUserData { get; set; }

    /// <summary>Souhlas s personalizací reklam.</summary>
    public bool AdPersonalization { get; set; }

    /// <summary>Souhlas s personalizačními cookies.</summary>
    public bool PersonalizationStorage { get; set; }

    /// <summary>Služby, kterým návštěvník souhlasem zpřístupnil data, ve tvaru „kategorie: název“.</summary>
    public List<string> Services { get; set; } = [];
}
