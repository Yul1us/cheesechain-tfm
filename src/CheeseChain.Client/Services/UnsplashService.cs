using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CheeseChain.Client.Services;

/// <summary>
/// Obtiene imágenes de referencia de quesos llamando al proxy backend
/// (GET /api/v1/unsplash/thumbnail?query=...) para evitar restricciones CORP/COEP
/// del navegador al llamar directamente a dominios externos.
/// Cachea las URLs en memoria para no repetir llamadas.
/// </summary>
public class UnsplashService
{
    private readonly HttpClient _http;

    /// <summary>Caché en memoria: query normalizada → URL de imagen (o null si no encontró).</summary>
    private readonly Dictionary<string, string?> _cache = new();

    // Términos en inglés más específicos para cada familia de queso
    private static readonly (string[] Keywords, string Query)[] _mapping =
    [
        (["manchego"],                    "manchego cheese spain"),
        (["idiazabal", "idiazábal"],      "idiazabal basque cheese"),
        (["edam"],                        "edam cheese round"),
        (["gouda"],                       "gouda cheese wheel"),
        (["brie"],                        "brie soft cheese france"),
        (["camembert"],                   "camembert french cheese"),
        (["roquefort"],                   "roquefort blue cheese"),
        (["gorgonzola"],                  "gorgonzola blue cheese"),
        (["parmesano", "parmesan",
          "parmigiano"],                  "parmigiano reggiano cheese"),
        (["mozzarella"],                  "fresh mozzarella cheese"),
        (["cheddar"],                     "cheddar cheese block"),
        (["gruyere", "gruyère"],          "gruyere swiss cheese"),
        (["emmental", "emmentaler"],      "emmental swiss cheese holes"),
        (["ricotta"],                     "ricotta fresh cheese"),
        (["feta"],                        "feta greek cheese"),
        (["queso fresco", "fresco"],      "fresh white cheese"),
        (["tetilla"],                     "tetilla galician cheese spain"),
        (["cabrales"],                    "cabrales blue cheese asturias"),
        (["torta del casar"],             "torta del casar spanish cheese"),
        (["mahon", "mahón"],              "mahon menorca cheese"),
        (["zamorano"],                    "zamorano sheep cheese spain"),
        (["curado"],                      "cured hard cheese wheel"),
        (["tierno"],                      "soft fresh cheese"),
        (["semicurado"],                  "semi-cured cheese slice"),
    ];

    public UnsplashService(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Devuelve la URL de una foto para el tipo de queso dado,
    /// consultando el proxy backend (evita CORP/COEP del navegador).
    /// </summary>
    public async Task<string?> GetThumbnailAsync(string tipoQueso)
    {
        if (string.IsNullOrWhiteSpace(tipoQueso)) return null;

        var normalizado = tipoQueso.ToLowerInvariant().Trim();
        if (_cache.TryGetValue(normalizado, out var cached)) return cached;

        var query = ResolverQuery(normalizado);
        var url   = await BuscarEnBackendAsync(query);

        // Segundo intento genérico si la búsqueda específica no dio resultado
        if (url is null)
            url = await BuscarEnBackendAsync($"{tipoQueso} cheese");

        _cache[normalizado] = url;
        return url;
    }

    // ── Privados ─────────────────────────────────────────────────────────────

    private static string ResolverQuery(string tipo)
    {
        foreach (var (keywords, query) in _mapping)
            if (keywords.Any(kw => tipo.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                return query;
        return $"{tipo} cheese";
    }

    private async Task<string?> BuscarEnBackendAsync(string query)
    {
        try
        {
            var encoded  = Uri.EscapeDataString(query);
            var response = await _http.GetFromJsonAsync<BackendResponse>(
                $"api/v1/unsplash/thumbnail?query={encoded}");
            return response?.ImageUrl;
        }
        catch
        {
            return null;
        }
    }

    private record BackendResponse(
        [property: JsonPropertyName("imageUrl")] string? ImageUrl);
}
