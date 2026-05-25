using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CheeseChain.Server.Configuration;
using Microsoft.Extensions.Options;

namespace CheeseChain.Server.Services;

/// <summary>
/// Implementación del servicio IPFS usando la API REST de Pinata.
/// Usa HttpClient inyectado por DI (registrado con AddHttpClient).
/// </summary>
public class PinataService : IPinataService
{
    private readonly HttpClient _httpClient;
    private readonly PinataOptions _options;
    private readonly ILogger<PinataService> _logger;

    /// <summary>URL base de la API de Pinata para pinning.</summary>
    private const string PinataApiBase = "https://api.pinata.cloud";

    /// <summary>
    /// Constructor: recibe HttpClient (DI) y opciones de configuración.
    /// </summary>
    public PinataService(
        HttpClient httpClient,
        IOptions<PinataOptions> options,
        ILogger<PinataService> logger)
    {
        _httpClient = httpClient;
        _options    = options.Value;
        _logger     = logger;

        // Configurar headers de autenticación Pinata
        _httpClient.DefaultRequestHeaders.Add("pinata_api_key",        _options.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("pinata_secret_api_key", _options.SecretApiKey);
    }

    /// <inheritdoc/>
    public async Task<string> SubirArchivoAsync(
        byte[] contenido,
        string nombreArchivo,
        Dictionary<string, string>? metadatos = null)
    {
        _logger.LogInformation("Subiendo archivo '{NombreArchivo}' a IPFS via Pinata", nombreArchivo);

        using var form    = new MultipartFormDataContent();
        using var content = new ByteArrayContent(contenido);

        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(content, "file", nombreArchivo);

        // Agregar metadatos opcionales
        if (metadatos is { Count: > 0 })
        {
            var pinataMetadata = new { name = nombreArchivo, keyvalues = metadatos };
            var metadataJson   = JsonSerializer.Serialize(pinataMetadata);
            form.Add(new StringContent(metadataJson, Encoding.UTF8, "application/json"), "pinataMetadata");
        }

        var response = await _httpClient.PostAsync($"{PinataApiBase}/pinning/pinFileToIPFS", form);
        response.EnsureSuccessStatusCode();

        var json     = await response.Content.ReadAsStringAsync();
        var doc      = JsonDocument.Parse(json);
        var cid      = doc.RootElement.GetProperty("IpfsHash").GetString() ?? string.Empty;

        _logger.LogInformation("Archivo subido a IPFS. CID: {Cid}", cid);
        return cid;
    }

    /// <inheritdoc/>
    public async Task<string> SubirJsonAsync(object datos, string nombreArchivo)
    {
        _logger.LogInformation("Subiendo JSON '{NombreArchivo}' a IPFS via Pinata", nombreArchivo);

        var body = new
        {
            pinataContent  = datos,
            pinataMetadata = new { name = nombreArchivo }
        };

        var json     = JsonSerializer.Serialize(body);
        var content  = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync($"{PinataApiBase}/pinning/pinJSONToIPFS", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var doc          = JsonDocument.Parse(responseJson);
        var cid          = doc.RootElement.GetProperty("IpfsHash").GetString() ?? string.Empty;

        _logger.LogInformation("JSON subido a IPFS. CID: {Cid}", cid);
        return cid;
    }

    /// <inheritdoc/>
    public string ObtenerUrlGateway(string cid) =>
        $"{_options.GatewayUrl.TrimEnd('/')}/{cid}";
}
