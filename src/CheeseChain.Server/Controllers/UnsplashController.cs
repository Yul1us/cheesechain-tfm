using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Proxy server-side para la API de Unsplash.
/// Evita las restricciones CORP/COEP del navegador al llamar a dominios externos.
/// La Access Key nunca se expone al cliente.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[AllowAnonymous]   // No requiere JWT — se usa también desde la pantalla pública
public class UnsplashController : ControllerBase
{
    private readonly IHttpClientFactory _factory;
    private readonly IConfiguration     _config;
    private readonly ILogger<UnsplashController> _logger;

    public UnsplashController(
        IHttpClientFactory factory,
        IConfiguration config,
        ILogger<UnsplashController> logger)
    {
        _factory = factory;
        _config  = config;
        _logger  = logger;
    }

    /// <summary>
    /// Busca una foto en Unsplash por query y devuelve la URL de la imagen small.
    /// </summary>
    /// <param name="query">Término de búsqueda (ej: "manchego cheese")</param>
    /// <returns>URL de la imagen o null si no hay resultado.</returns>
    [HttpGet("thumbnail")]
    [ProducesResponseType(typeof(UnsplashThumbnailResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetThumbnail([FromQuery] string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Ok(new UnsplashThumbnailResponse(null));

        var accessKey = _config["Unsplash:AccessKey"];
        if (string.IsNullOrWhiteSpace(accessKey))
        {
            _logger.LogWarning("Unsplash:AccessKey no configurada en appsettings.");
            return Ok(new UnsplashThumbnailResponse(null));
        }

        try
        {
            var http    = _factory.CreateClient();
            var encoded = Uri.EscapeDataString(query);
            var url     = $"https://api.unsplash.com/search/photos" +
                          $"?query={encoded}&per_page=1&orientation=landscape" +
                          $"&client_id={accessKey}";

            var response = await http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Unsplash respondió {Status} para query '{Query}'",
                    response.StatusCode, query);
                return Ok(new UnsplashThumbnailResponse(null));
            }

            var json   = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<UnsplashSearchResult>(json);
            var imgUrl = result?.Results?.FirstOrDefault()?.Urls?.Small;

            return Ok(new UnsplashThumbnailResponse(imgUrl));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consultando Unsplash para '{Query}'", query);
            return Ok(new UnsplashThumbnailResponse(null));
        }
    }

    // ── DTOs ─────────────────────────────────────────────────────────────────

    public record UnsplashThumbnailResponse(string? ImageUrl);

    private record UnsplashSearchResult(
        [property: JsonPropertyName("results")] List<UnsplashPhoto>? Results);

    private record UnsplashPhoto(
        [property: JsonPropertyName("urls")] UnsplashUrls? Urls);

    private record UnsplashUrls(
        [property: JsonPropertyName("small")]   string? Small,
        [property: JsonPropertyName("regular")] string? Regular);
}
