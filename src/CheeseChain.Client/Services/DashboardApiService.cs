using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using CheeseChain.Shared.Enums;

namespace CheeseChain.Client.Services;

/// <summary>
/// Servicio de API autenticado para el dashboard de actores.
/// Usa el JWT de WalletAuthService en cada petición.
/// </summary>
public class DashboardApiService
{
    private readonly HttpClient        _http;
    private readonly WalletAuthService _auth;

    // Opciones JSON tolerantes: case-insensitive + enums como string o número
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public DashboardApiService(HttpClient http, WalletAuthService auth)
    {
        _http = http;
        _auth = auth;
    }

    // ── GET /api/v1/lotes ────────────────────────────────────────────────────

    /// <summary>Obtiene todos los lotes del sistema (requiere JWT).</summary>
    public async Task<List<LoteQueso>> GetLotesAsync()
    {
        if (!_auth.IsAuthenticated) return new();
        return await GetAuthAsync<List<LoteQueso>>("api/v1/lotes") ?? new();
    }

    /// <summary>Obtiene los lotes de una wallet concreta (fabricante).</summary>
    public async Task<List<LoteQueso>> GetLotesPorFabricanteAsync(string wallet)
    {
        if (!_auth.IsAuthenticated) return new();
        return await GetAuthAsync<List<LoteQueso>>($"api/v1/lotes/fabricante/{wallet}") ?? new();
    }

    /// <summary>Obtiene los lotes bajo la custodia de un Hub o Comercio.</summary>
    public async Task<List<LoteQueso>> GetLotesBajoCustodiaAsync(string wallet)
    {
        if (!_auth.IsAuthenticated) return new();
        return await GetAuthAsync<List<LoteQueso>>($"api/v1/lotes/custodia/{wallet}") ?? new();
    }

    // ── POST /api/v1/pinata/upload ───────────────────────────────────────────

    /// <summary>
    /// Sube un archivo de imagen a Pinata/IPFS y devuelve el CID resultante.
    /// </summary>
    public async Task<(string? Cid, string Error)> SubirImagenPinataAsync(
        byte[] bytes, string fileName, string contentType)
    {
        if (!_auth.IsAuthenticated) return (null, "No autenticado.");
        try
        {
            using var content = new MultipartFormDataContent();
            var fileContent   = new ByteArrayContent(bytes);
            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            content.Add(fileContent, "file", fileName);

            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/pinata/upload");
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = content;

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(json))
                return (null, $"Error HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(json);

            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error HTTP {(int)response.StatusCode}";
                if (doc.RootElement.TryGetProperty("message", out var m) ||
                    doc.RootElement.TryGetProperty("Message", out m))
                    msg = m.GetString() ?? msg;
                return (null, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (null, "Respuesta inesperada del servidor.");

            string? cid = null;
            if (dataEl.TryGetProperty("cid", out var cidEl) ||
                dataEl.TryGetProperty("Cid", out cidEl))
                cid = cidEl.GetString();

            return string.IsNullOrEmpty(cid)
                ? (null, "No se recibió CID de Pinata.")
                : (cid, string.Empty);
        }
        catch (Exception ex) { return (null, $"Error de conexión: {ex.Message}"); }
    }

    // ── PATCH /api/v1/lotes/{id}/ipfs ───────────────────────────────────────

    /// <summary>Actualiza el CID de IPFS de un lote existente.</summary>
    public async Task<(bool Ok, string Error)> ActualizarIpfsAsync(int id, string nuevoHash)
    {
        if (!_auth.IsAuthenticated) return (false, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/v1/lotes/{id}/ipfs");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = JsonContent.Create(new { IpfsMetadataHash = nuevoHash });

            var response = await _http.SendAsync(request);
            if (response.IsSuccessStatusCode) return (true, string.Empty);

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (false, $"Error HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(json);
            string msg = "Error al actualizar la imagen.";
            if (doc.RootElement.TryGetProperty("message", out var m) ||
                doc.RootElement.TryGetProperty("Message", out m))
                msg = m.GetString() ?? msg;
            return (false, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Error: {ex.Message}");
        }
    }

    // ── POST /api/v1/lotes ───────────────────────────────────────────────────

    /// <summary>
    /// Crea un nuevo lote en blockchain + PostgreSQL.
    /// Devuelve los datos del lote creado (id, txHash, qrBase64…) o null si falla.
    /// </summary>
    public async Task<(LoteCreado? Data, string Error)> CrearLoteAsync(CrearLoteDto dto)
    {
        if (!_auth.IsAuthenticated) return (null, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/lotes");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            // Enviar la wallet autenticada para que el servidor sepa quién firma on-chain
            if (!string.IsNullOrEmpty(_auth.Address))
                request.Headers.TryAddWithoutValidation("X-Wallet-Address", _auth.Address);
            request.Content = JsonContent.Create(dto);

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();

            // Guardia: cuerpo vacío (p. ej. 401/403/500 sin body JSON)
            if (string.IsNullOrWhiteSpace(json))
                return (null, $"El servidor respondió sin contenido (HTTP {(int)response.StatusCode}). " +
                              "Verifica que Anvil y el backend estén activos.");

            using var doc = JsonDocument.Parse(json);

            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error HTTP {(int)response.StatusCode} al crear el lote.";
                if (doc.RootElement.TryGetProperty("message", out var msgEl) ||
                    doc.RootElement.TryGetProperty("Message", out msgEl))
                    msg = msgEl.GetString() ?? msg;
                // Incluir errores de validación si los hay
                if (doc.RootElement.TryGetProperty("errors", out var errorsEl) ||
                    doc.RootElement.TryGetProperty("Errors", out errorsEl))
                {
                    var extras = errorsEl.EnumerateArray()
                        .Select(e => e.GetString())
                        .Where(s => s is not null);
                    if (extras.Any()) msg += " — " + string.Join(", ", extras);
                }
                return (null, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (null, "Respuesta inesperada del servidor.");

            var data = JsonSerializer.Deserialize<LoteCreado>(dataEl.GetRawText(), _jsonOpts);
            return (data, string.Empty);
        }
        catch (Exception ex)
        {
            return (null, $"Error: {ex.Message}");
        }
    }

    // ── GET /api/v1/lotes/{id} ───────────────────────────────────────────────

    /// <summary>Obtiene un lote concreto con todos sus checkpoints.</summary>
    public async Task<LoteQueso?> GetLoteByIdAsync(int id)
    {
        if (!_auth.IsAuthenticated) return null;
        return await GetAuthAsync<LoteQueso>($"api/v1/lotes/{id}");
    }

    // ── GET /api/v1/transferencias/lote/{loteId} ─────────────────────────────

    /// <summary>Obtiene el historial completo de transferencias de un lote.</summary>
    public async Task<List<Transferencia>> GetTransferenciasPorLoteAsync(int loteId)
    {
        if (!_auth.IsAuthenticated) return new();
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"api/v1/transferencias/lote/{loteId}");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json)) return new();

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return new();

            return JsonSerializer.Deserialize<List<Transferencia>>(
                dataEl.GetRawText(), _jsonOpts) ?? new();
        }
        catch { return new(); }
    }

    // ── GET /api/v1/actores ──────────────────────────────────────────────────

    /// <summary>Obtiene todos los actores del sistema (requiere JWT admin).</summary>
    public async Task<List<Actor>> GetActoresAsync()
    {
        if (!_auth.IsAuthenticated) return new();
        return await GetAuthAsync<List<Actor>>("api/v1/actores") ?? new();
    }

    // ── PATCH /api/v1/actores/{id}/aprobar ──────────────────────────────────

    /// <summary>Aprueba un actor en blockchain + PostgreSQL.</summary>
    public async Task<(bool Ok, string Error)> AprobarActorAsync(int id)
    {
        if (!_auth.IsAuthenticated) return (false, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Patch, $"api/v1/actores/{id}/aprobar");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = new StringContent("", System.Text.Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request);
            if (response.IsSuccessStatusCode) return (true, string.Empty);

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (false, $"El servidor respondió sin contenido (HTTP {(int)response.StatusCode}).");

            using var doc = JsonDocument.Parse(json);
            string msg = $"Error HTTP {(int)response.StatusCode} al aprobar el actor.";
            if (doc.RootElement.TryGetProperty("message", out var msgEl) ||
                doc.RootElement.TryGetProperty("Message", out msgEl))
                msg = msgEl.GetString() ?? msg;
            return (false, msg);
        }
        catch (Exception ex)
        {
            return (false, $"Error de conexión: {ex.Message}");
        }
    }

    // ── POST /api/v1/actores ─────────────────────────────────────────────────

    /// <summary>Registra un nuevo actor en blockchain + PostgreSQL.</summary>
    public async Task<(Actor? Data, string Error)> RegistrarActorAsync(CrearActorDto dto)
    {
        if (!_auth.IsAuthenticated) return (null, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/actores");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = JsonContent.Create(dto);

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(json))
                return (null, $"El servidor respondió sin contenido (HTTP {(int)response.StatusCode}).");

            using var doc = JsonDocument.Parse(json);

            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error HTTP {(int)response.StatusCode} al registrar el actor.";
                if (doc.RootElement.TryGetProperty("message", out var msgEl) ||
                    doc.RootElement.TryGetProperty("Message", out msgEl))
                    msg = msgEl.GetString() ?? msg;
                return (null, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (null, "Respuesta inesperada del servidor.");

            var data = JsonSerializer.Deserialize<Actor>(dataEl.GetRawText(), _jsonOpts);
            return (data, string.Empty);
        }
        catch (Exception ex)
        {
            return (null, $"Error de conexión: {ex.Message}");
        }
    }

    // ── POST /api/v1/seed/sync ───────────────────────────────────────────────

    /// <summary>Re-sincroniza todos los actores de PostgreSQL con el contrato on-chain.</summary>
    public async Task<(bool Ok, string Error)> SincronizarBlockchainAsync()
    {
        if (!_auth.IsAuthenticated) return (false, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/seed/sync");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = new StringContent("", System.Text.Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request);
            if (response.IsSuccessStatusCode) return (true, string.Empty);

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (false, $"Error HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(json);
            string msg = $"Error HTTP {(int)response.StatusCode}";
            if (doc.RootElement.TryGetProperty("message", out var m) ||
                doc.RootElement.TryGetProperty("Message", out m))
                msg = m.GetString() ?? msg;
            return (false, msg);
        }
        catch (Exception ex) { return (false, $"Error de conexión: {ex.Message}"); }
    }

    // ── POST /api/v1/checkpoints ─────────────────────────────────────────────

    /// <summary>Registra un checkpoint de trazabilidad para un lote.</summary>
    public async Task<(CheckpointCreado? Data, string Error)> CrearCheckpointAsync(CrearCheckpointDto dto)
    {
        if (!_auth.IsAuthenticated) return (null, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/checkpoints");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            if (!string.IsNullOrEmpty(_auth.Address))
                request.Headers.TryAddWithoutValidation("X-Wallet-Address", _auth.Address);
            request.Content = JsonContent.Create(dto);

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(json))
                return (null, $"El servidor respondió sin contenido (HTTP {(int)response.StatusCode}).");

            using var doc = JsonDocument.Parse(json);

            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error HTTP {(int)response.StatusCode} al registrar el checkpoint.";
                if (doc.RootElement.TryGetProperty("message", out var m) ||
                    doc.RootElement.TryGetProperty("Message", out m))
                    msg = m.GetString() ?? msg;
                return (null, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (null, "Respuesta inesperada del servidor.");

            var data = JsonSerializer.Deserialize<CheckpointCreado>(dataEl.GetRawText(), _jsonOpts);
            return (data, string.Empty);
        }
        catch (Exception ex) { return (null, $"Error de conexión: {ex.Message}"); }
    }

    // ── POST /api/v1/transferencias ──────────────────────────────────────────

    /// <summary>Inicia una transferencia de custodia de un lote a otro actor.</summary>
    public async Task<(TransferenciaCreada? Data, string Error)> TransferirLoteAsync(CrearTransferenciaDto dto)
    {
        if (!_auth.IsAuthenticated) return (null, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/transferencias");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            if (!string.IsNullOrEmpty(_auth.Address))
                request.Headers.TryAddWithoutValidation("X-Wallet-Address", _auth.Address);
            request.Content = JsonContent.Create(dto);

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(json))
                return (null, $"El servidor respondió sin contenido (HTTP {(int)response.StatusCode}).");

            using var doc = JsonDocument.Parse(json);

            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error HTTP {(int)response.StatusCode} al transferir el lote.";
                if (doc.RootElement.TryGetProperty("message", out var m) ||
                    doc.RootElement.TryGetProperty("Message", out m))
                    msg = m.GetString() ?? msg;
                return (null, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (null, "Respuesta inesperada del servidor.");

            var data = JsonSerializer.Deserialize<TransferenciaCreada>(dataEl.GetRawText(), _jsonOpts);
            return (data, string.Empty);
        }
        catch (Exception ex) { return (null, $"Error de conexión: {ex.Message}"); }
    }

    // ── GET actores aprobados (para selector de receptor) ────────────────────

    /// <summary>Devuelve solo los actores con estado Aprobado.</summary>
    public async Task<List<Actor>> GetActoresAprobadosAsync()
    {
        var todos = await GetActoresAsync();
        return todos.Where(a => a.Status == ActorStatus.Approved).ToList();
    }

    // ── GET /api/v1/transferencias/pendientes ────────────────────────────────

    /// <summary>Devuelve las transferencias pendientes de aceptación para el actor conectado.</summary>
    public async Task<List<Transferencia>> GetTransferenciasPendientesAsync()
    {
        if (!_auth.IsAuthenticated) return new();
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/transferencias/pendientes");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            if (!string.IsNullOrEmpty(_auth.Address))
                request.Headers.TryAddWithoutValidation("X-Wallet-Address", _auth.Address);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json)) return new();

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return new();

            return JsonSerializer.Deserialize<List<Transferencia>>(dataEl.GetRawText(), _jsonOpts) ?? new();
        }
        catch { return new(); }
    }

    // ── GET /api/v1/transferencias/activas ──────────────────────────────────

    /// <summary>
    /// Devuelve un diccionario loteId → Transferencia para todas las transferencias
    /// activas (Pendiente o Aceptada). Usado por el carrusel para mostrar el badge.
    /// </summary>
    public async Task<Dictionary<int, Transferencia>> GetTransferenciasActivasAsync()
    {
        if (!_auth.IsAuthenticated) return new();
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/transferencias/activas");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return new();

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json)) return new();

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return new();

            var lista = JsonSerializer.Deserialize<List<Transferencia>>(
                dataEl.GetRawText(), _jsonOpts) ?? new();
            return lista.ToDictionary(t => t.LoteId);
        }
        catch { return new(); }
    }

    // ── PATCH /api/v1/transferencias/{id}/responder ──────────────────────────

    /// <summary>Acepta o rechaza una transferencia pendiente.</summary>
    public async Task<(bool Ok, string Error)> ResponderTransferenciaAsync(int id, bool aceptar)
    {
        if (!_auth.IsAuthenticated) return (false, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Patch,
                $"api/v1/transferencias/{id}/responder");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = JsonContent.Create(new { Aceptar = aceptar });

            var response = await _http.SendAsync(request);
            if (response.IsSuccessStatusCode) return (true, string.Empty);

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (false, $"Error HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(json);
            string msg = $"Error HTTP {(int)response.StatusCode}";
            if (doc.RootElement.TryGetProperty("message", out var m) ||
                doc.RootElement.TryGetProperty("Message", out m))
                msg = m.GetString() ?? msg;
            return (false, msg);
        }
        catch (Exception ex) { return (false, $"Error de conexión: {ex.Message}"); }
    }

    // ── Stripe ───────────────────────────────────────────────────────────────

    /// <summary>Obtiene la Publishable Key de Stripe desde el backend.</summary>
    public async Task<string> GetStripePublishableKeyAsync()
    {
        if (!_auth.IsAuthenticated) return string.Empty;
        try
        {
            var config = await GetAuthAsync<StripeConfigData>("api/v1/stripe/config");
            return config?.PublishableKey ?? string.Empty;
        }
        catch { return string.Empty; }
    }

    /// <summary>Crea un PaymentIntent en Stripe y devuelve el clientSecret.</summary>
    public async Task<(string ClientSecret, string Error)> CrearPaymentIntentAsync(
        long importeCentimos, string descripcion, int loteId)
    {
        if (!_auth.IsAuthenticated) return (string.Empty, "No autenticado.");
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/stripe/payment-intent");
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);
            request.Content = JsonContent.Create(new CrearPaymentIntentDto
            {
                ImporteCentimos = importeCentimos,
                Descripcion     = descripcion,
                LoteId          = loteId
            });

            var response = await _http.SendAsync(request);
            var json     = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (string.Empty, $"Error HTTP {(int)response.StatusCode}");

            using var doc = JsonDocument.Parse(json);
            if (!response.IsSuccessStatusCode)
            {
                string msg = $"Error {(int)response.StatusCode}";
                if (doc.RootElement.TryGetProperty("message", out var m) ||
                    doc.RootElement.TryGetProperty("Message", out m))
                    msg = m.GetString() ?? msg;
                return (string.Empty, msg);
            }

            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return (string.Empty, "Respuesta inesperada del servidor.");

            string? cs = null;
            if (dataEl.TryGetProperty("clientSecret", out var csProp) ||
                dataEl.TryGetProperty("ClientSecret", out csProp))
                cs = csProp.GetString();

            return cs is not null
                ? (cs, string.Empty)
                : (string.Empty, "No se recibió el clientSecret.");
        }
        catch (Exception ex) { return (string.Empty, $"Error de conexión: {ex.Message}"); }
    }

    // ── Helper: petición GET con Bearer token ────────────────────────────────

    private async Task<T?> GetAuthAsync<T>(string url)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _auth.Token);

            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return default;

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json)) return default;

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) &&
                !doc.RootElement.TryGetProperty("Data", out dataEl))
                return default;

            return JsonSerializer.Deserialize<T>(dataEl.GetRawText(), _jsonOpts);
        }
        catch
        {
            return default;
        }
    }
}

/// <summary>Datos devueltos por el backend al crear un lote correctamente.</summary>
public record LoteCreado(
    int    Id,
    int    LoteIdOnChain,
    string TxHash,
    string QrUrl,
    string QrBase64);

/// <summary>Datos devueltos al registrar un checkpoint.</summary>
public record CheckpointCreado(
    int  Id,
    string TxHash,
    bool AlertaCadenaFrio);

/// <summary>Datos devueltos al iniciar una transferencia.</summary>
public record TransferenciaCreada(
    int    Id,
    string TxHash);

/// <summary>Configuración de Stripe devuelta por el backend.</summary>
public record StripeConfigData(string PublishableKey);
