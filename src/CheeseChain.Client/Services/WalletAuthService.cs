using System.Net.Http.Json;
using Microsoft.JSInterop;

namespace CheeseChain.Client.Services;

/// <summary>
/// Gestiona la autenticación web3 del actor en el cliente Blazor.
///
/// Flujo MetaMask:
///   1. getMetaMaskAccount()     → dirección Ethereum
///   2. GET /api/v1/auth/challenge?wallet={addr}  → nonce + mensaje
///   3. signMessage(addr, msg)   → firma hex
///   4. POST /api/v1/auth/login  → JWT
///
/// Flujo Dev (sin MetaMask):
///   POST /api/v1/auth/dev-token?wallet={addr}  → JWT directo
/// </summary>
public class WalletAuthService
{
    // ── Estado público ───────────────────────────────────────────────────────
    public string? Address        { get; private set; }
    public string? Token          { get; private set; }
    public string? Nombre         { get; private set; }
    public string? Rol            { get; private set; }
    public bool    IsAuthenticated => Token is not null;

    /// <summary>Se dispara cuando cambia el estado de autenticación.</summary>
    public event Action? OnChange;

    // ── Dependencias ─────────────────────────────────────────────────────────
    private readonly HttpClient  _http;
    private readonly IJSRuntime  _js;

    public WalletAuthService(HttpClient http, IJSRuntime js)
    {
        _http = http;
        _js   = js;
    }

    // ── MetaMask flow ────────────────────────────────────────────────────────

    /// <summary>
    /// Conecta MetaMask, obtiene el challenge, firma y hace login.
    /// Retorna (true, "") si tiene éxito, o (false, mensajeError) si falla.
    /// </summary>
    public async Task<(bool Ok, string Error)> ConnectAndLoginAsync()
    {
        // 1. Obtener cuenta
        string? address;
        try
        {
            address = await _js.InvokeAsync<string?>("CheeseChain.getMetaMaskAccount");
        }
        catch
        {
            return (false, "MetaMask no está instalado o bloqueó la conexión.");
        }

        if (string.IsNullOrEmpty(address))
            return (false, "No se obtuvo ninguna cuenta de MetaMask. ¿Está desbloqueado?");

        // 2. Challenge
        ApiWrap<ChallengeDto>? challengeResp;
        try
        {
            challengeResp = await _http.GetFromJsonAsync<ApiWrap<ChallengeDto>>(
                $"api/v1/auth/challenge?wallet={address}");
        }
        catch
        {
            return (false, "No se pudo conectar con el servidor. ¿Está corriendo el backend?");
        }

        if (challengeResp?.Success != true || challengeResp.Data is null)
            return (false, challengeResp?.Message ?? "Error al obtener el challenge.");

        // 3. Firmar con MetaMask
        string? signature;
        try
        {
            signature = await _js.InvokeAsync<string?>(
                "CheeseChain.signMessage", address, challengeResp.Data.Mensaje);
        }
        catch
        {
            return (false, "Error al firmar con MetaMask.");
        }

        if (string.IsNullOrEmpty(signature))
            return (false, "Firma cancelada por el usuario.");

        // 4. Login
        try
        {
            var body     = new { wallet = address, nonce = challengeResp.Data.Nonce, firma = signature };
            var response = await _http.PostAsJsonAsync("api/v1/auth/login", body);
            var loginData = await response.Content.ReadFromJsonAsync<ApiWrap<LoginDto>>();

            if (loginData?.Success != true || loginData.Data is null)
                return (false, loginData?.Message ?? "Login fallido.");

            SetAuth(loginData.Data);
            return (true, string.Empty);
        }
        catch
        {
            return (false, "Error en la verificación de la firma.");
        }
    }

    // ── Dev-token flow (solo Development) ───────────────────────────────────

    /// <summary>
    /// Login de desarrollo: obtiene JWT directamente sin firmar con MetaMask.
    /// Solo funciona si el backend está en modo Development.
    /// </summary>
    public async Task<(bool Ok, string Error)> DevLoginAsync(string wallet)
    {
        if (string.IsNullOrWhiteSpace(wallet))
            return (false, "Selecciona una wallet.");

        try
        {
            var response = await _http.PostAsync(
                $"api/v1/auth/dev-token?wallet={wallet}",
                new StringContent(string.Empty));

            var data = await response.Content.ReadFromJsonAsync<ApiWrap<LoginDto>>();

            if (data?.Success != true || data.Data is null)
                return (false, data?.Message ?? "Dev-token fallido.");

            SetAuth(data.Data);
            return (true, string.Empty);
        }
        catch
        {
            return (false, "No se pudo obtener el dev-token. ¿Está el backend corriendo?");
        }
    }

    // ── Logout ───────────────────────────────────────────────────────────────

    public void Logout()
    {
        Address = null;
        Token   = null;
        Nombre  = null;
        Rol     = null;
        OnChange?.Invoke();
    }

    // ── Helpers privados ─────────────────────────────────────────────────────

    private void SetAuth(LoginDto dto)
    {
        Address = dto.Wallet;
        Token   = dto.Token;
        Nombre  = dto.Nombre;
        Rol     = dto.Rol;
        OnChange?.Invoke();
    }

    // Wrappers de respuesta de la API (internos a este servicio)
    private sealed record ApiWrap<T>(bool Success, T? Data, string? Message);
    private sealed record ChallengeDto(string Nonce, string Mensaje);
    private sealed record LoginDto(
        string Token, string Wallet, string Nombre, string Rol, DateTime ExpiraUtc);
}
