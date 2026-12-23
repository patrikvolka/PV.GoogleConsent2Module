using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PV.GoogleConsent2Module.Models;
using PV.GoogleConsent2Module.Services;

namespace PV.GoogleConsent2Module.Controllers
{
    /// <summary>
    /// Přijímá volbu návštěvníka: zaznamená ji jako doklad o souhlasu a nastaví cookie se souhlasem
    /// hlavičkou Set-Cookie (cookie zapsané skriptem Safari zkracuje na 7 dní). Cookie zapisuje i klientský
    /// skript, endpoint proto nevyžaduje antiforgery token; proti zahlcení evidence má limit požadavků na IP adresu.
    /// </summary>
    [Route("api/consent")]
    [ApiController]
    [IgnoreAntiforgeryToken]
    public class ConsentController : ControllerBase
    {
        private const int MaxRequestsPerWindow = 20;
        private static readonly TimeSpan RateLimitWindow = TimeSpan.FromMinutes(10);
        private static readonly JsonSerializerOptions CookieJsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IConsentService _consentService;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<ConsentController> _logger;

        /// <summary>Vytvoří controller.</summary>
        public ConsentController(IConsentService consentService, IMemoryCache memoryCache, ILogger<ConsentController> logger)
        {
            _consentService = consentService;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        /// <summary>Zaznamená volbu návštěvníka a nastaví cookie se souhlasem.</summary>
        /// <param name="consentState">Volba z consent-manager.js.</param>
        /// <returns>204, 429 při překročení limitu, 500 při chybě.</returns>
        [HttpPost("update")]
        [RequestSizeLimit(4096)]
        public async Task<IActionResult> UpdateConsent([FromBody] ConsentState consentState)
        {
            if (IsRateLimited())
            {
                return StatusCode(StatusCodes.Status429TooManyRequests);
            }

            try
            {
                var state = await _consentService.UpdateConsentStateAsync(consentState);
                if (state != null)
                {
                    var settings = await _consentService.GetConsentSettingsAsync();
                    var expires = _consentService.GetExpiry(state, settings);
                    var pathBase = Request.PathBase.Value;

                    Response.Cookies.Append(ConsentService.ConsentCookieName, JsonSerializer.Serialize(state, CookieJsonOptions), new CookieOptions
                    {
                        // Stejná cesta jako v consent-manager.js (config.cookiePath), jinak by vznikly dvě cookies.
                        Path = string.IsNullOrEmpty(pathBase) ? "/" : pathBase,
                        Expires = expires,
                        MaxAge = expires - DateTimeOffset.UtcNow,
                        SameSite = SameSiteMode.Lax,
                        Secure = Request.IsHttps,

                        // Čte ji consent-manager.js.
                        HttpOnly = false,
                        IsEssential = true,
                    });
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Nepodařilo se zaznamenat volbu souhlasu.");
                return Problem();
            }
        }

        // Jednoduchý limit v paměti procesu: nejvýš MaxRequestsPerWindow záznamů z jedné IP adresy za RateLimitWindow.
        private bool IsRateLimited()
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var counter = _memoryCache.GetOrCreate("PV.GoogleConsent2Module.Rate:" + ip, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = RateLimitWindow;
                return new StrongBox<int>();
            })!;

            return Interlocked.Increment(ref counter.Value) > MaxRequestsPerWindow;
        }
    }
}
