using System.Net.Http.Json;
using System.Text.Json;
using CheeseChain.Shared.DTOs;

namespace CheeseChain.Client.Services;

/// <summary>
/// Servicio que llama a la API pública de trazabilidad del backend.
/// No requiere autenticación — es el endpoint para consumidores (QR).
/// Usa typed HttpClient (patrón correcto en Blazor WASM).
/// </summary>
public class TrazabilidadService
{
    private readonly HttpClient _http;

    public TrazabilidadService(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Obtiene la trazabilidad pública de un lote por su ID.
    /// Llama a GET /api/v1/trazabilidad/{loteId}
    /// </summary>
    public async Task<TrazabilidadPublicaDto?> ObtenerAsync(int loteId)
    {
        try
        {
            var result = await _http.GetFromJsonAsync<ApiResponseDto<TrazabilidadPublicaDto>>(
                $"api/v1/trazabilidad/{loteId}");

            return result?.Success == true ? result.Data : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Crea una sesión de Stripe Checkout para compra directa al consumidor.
    /// Llama a POST /api/v1/stripe/checkout-session
    /// Devuelve la URL de checkout de Stripe, o (null, mensaje de error).
    /// </summary>
    public async Task<(string? CheckoutUrl, string Error)> ComprarCheckoutAsync(
        int loteId, string nombreProducto, long importeCentimos, int cantidad, string baseUrl)
    {
        try
        {
            var payload = new
            {
                loteId,
                nombreProducto,
                importeCentimos,
                cantidad,
                baseUrl
            };

            var resp = await _http.PostAsJsonAsync("api/v1/stripe/checkout-session", payload);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                // Intentar extraer mensaje de error del JSON
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("message", out var msg))
                        return (null, msg.GetString() ?? "Error en el servidor de pagos.");
                }
                catch { }
                return (null, $"Error {(int)resp.StatusCode}: no se pudo iniciar el pago.");
            }

            using var respDoc = JsonDocument.Parse(body);
            string? url = null;
            if (respDoc.RootElement.TryGetProperty("data", out var data))
            {
                if (data.TryGetProperty("checkoutUrl", out var u) ||
                    data.TryGetProperty("CheckoutUrl", out u))
                    url = u.GetString();
            }

            return string.IsNullOrEmpty(url)
                ? (null, "Respuesta inesperada del servidor de pagos.")
                : (url, string.Empty);
        }
        catch (Exception ex)
        {
            return (null, $"Error de conexión: {ex.Message}");
        }
    }

    /// <summary>
    /// Registra la compra de unidades en el backend para descontar del stock.
    /// Llama a POST /api/v1/trazabilidad/{loteId}/vender
    /// </summary>
    public async Task<int> RegistrarVentaAsync(int loteId, int cantidad)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync(
                $"api/v1/trazabilidad/{loteId}/vender",
                new { cantidad });

            if (!resp.IsSuccessStatusCode) return -1;

            var body = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.TryGetProperty("disponibles", out var d))
                return d.GetInt32();

            return -1;
        }
        catch
        {
            return -1;
        }
    }
}

/// <summary>DTO de un punto del mapa para enviar a Leaflet via JSInterop.</summary>
public record MapCheckpointDto(
    double   Latitud,
    double   Longitud,
    string   TipoCheckpoint,
    string   ActorNombre,
    double   Temperatura,
    int      Humedad,
    bool     AlertaCadenaFrio,
    string?  UbicacionNombre = null);
