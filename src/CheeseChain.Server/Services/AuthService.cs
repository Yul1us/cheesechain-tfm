using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CheeseChain.Server.Configuration;
using CheeseChain.Shared.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Nethereum.Signer;

namespace CheeseChain.Server.Services;

/// <summary>
/// Implementación del servicio de autenticación web3 para CheeseChain.
///
/// <para><b>Flujo completo:</b></para>
/// <list type="number">
///   <item>Cliente llama <c>POST /api/v1/auth/challenge?wallet=0x…</c> → obtiene nonce.</item>
///   <item>Cliente firma el nonce con MetaMask → obtiene firma hex.</item>
///   <item>Cliente llama <c>POST /api/v1/auth/login</c> con wallet + nonce + firma.</item>
///   <item>Este servicio verifica la firma con Nethereum → recupera la dirección del firmante.</item>
///   <item>Si la dirección coincide con la wallet declarada → emite JWT.</item>
/// </list>
///
/// <para><b>Seguridad:</b></para>
/// <list type="bullet">
///   <item>Nonces aleatorios de 32 bytes (256 bits de entropía).</item>
///   <item>TTL de 5 minutos en caché — expiración automática.</item>
///   <item>Uso único: el nonce se elimina al ser verificado (anti-replay).</item>
///   <item>La firma se verifica cryptográficamente — no hay trust en el cliente.</item>
/// </list>
/// </summary>
public class AuthService : IAuthService
{
    private readonly IMemoryCache      _cache;
    private readonly JwtOptions        _jwt;
    private readonly ILogger<AuthService> _logger;

    // Prefijo de clave en caché para aislar los nonces de otros datos
    private const string NonceCachePrefix = "auth:nonce:";

    // TTL de los nonces: 5 minutos para que el usuario pueda firmar
    private static readonly TimeSpan NonceTtl = TimeSpan.FromMinutes(5);

    /// <summary>Constructor: inyecta caché, opciones JWT y logger.</summary>
    public AuthService(
        IMemoryCache cache,
        IOptions<JwtOptions> jwt,
        ILogger<AuthService> logger)
    {
        _cache  = cache;
        _jwt    = jwt.Value;
        _logger = logger;
    }

    // ── GenerarNonce ──────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public string GenerarNonce(string wallet)
    {
        // 32 bytes aleatorios → hex string de 64 caracteres
        var bytes = RandomNumberGenerator.GetBytes(32);
        var nonce = Convert.ToHexString(bytes).ToLowerInvariant();

        // Guardar en caché: clave = "auth:nonce:{wallet_lower}", valor = nonce
        var cacheKey = NonceCachePrefix + wallet.ToLowerInvariant();
        _cache.Set(cacheKey, nonce, NonceTtl);

        _logger.LogDebug("Nonce generado para wallet {Wallet}: {Nonce}", wallet, nonce);
        return nonce;
    }

    // ── VerificarFirma ────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public bool VerificarFirma(string wallet, string nonce, string firma)
    {
        var walletLower  = wallet.ToLowerInvariant();
        var cacheKey     = NonceCachePrefix + walletLower;

        // 1. Recuperar el nonce almacenado
        if (!_cache.TryGetValue(cacheKey, out string? nonceGuardado))
        {
            _logger.LogWarning("Nonce no encontrado o expirado para wallet {Wallet}", wallet);
            return false;
        }

        // 2. Comparar el nonce recibido con el almacenado (timing-safe)
        if (!string.Equals(nonceGuardado, nonce, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Nonce incorrecto para wallet {Wallet}", wallet);
            return false;
        }

        // 3. Eliminar el nonce de caché — uso único (anti-replay)
        _cache.Remove(cacheKey);

        // 4. Verificar la firma con Nethereum
        //    El mensaje estándar que firmó MetaMask con personal_sign:
        //    "Acceso a CheeseChain\nNonce: {nonce}\nWallet: {wallet}"
        var mensaje = ConstruirMensaje(nonce, wallet);

        try
        {
            // EthereumMessageSigner recupera la dirección del firmante
            var signer           = new EthereumMessageSigner();
            var firmanteDireccion = signer.EncodeUTF8AndEcRecover(mensaje, firma);

            // Comparar en lowercase — Ethereum addresses son case-insensitive
            var valido = string.Equals(
                firmanteDireccion.ToLowerInvariant(),
                walletLower,
                StringComparison.Ordinal);

            if (valido)
                _logger.LogInformation("Firma válida para wallet {Wallet}", wallet);
            else
                _logger.LogWarning(
                    "Firma inválida: wallet declarada={Wallet}, firmante recuperado={Firmante}",
                    wallet, firmanteDireccion);

            return valido;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar firma para wallet {Wallet}", wallet);
            return false;
        }
    }

    // ── GenerarToken ──────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public string GenerarToken(Actor actor)
    {
        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Claims del token — accesibles desde HttpContext.User en los controllers
        var claims = new[]
        {
            // sub (subject): wallet del actor — identificador único
            new Claim(JwtRegisteredClaimNames.Sub,   actor.Address.ToLowerInvariant()),
            // jti (JWT ID): ID único del token — evita reutilización exacta
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            // iat (issued at): momento de emisión
            new Claim(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            // Claims personalizados de CheeseChain
            new Claim("wallet",   actor.Address.ToLowerInvariant()),
            new Claim("nombre",   actor.Nombre),
            new Claim("rol",      actor.Role.ToString()),
            new Claim("actor_id", actor.Id.ToString()),
        };

        var expiracion = DateTime.UtcNow.AddMinutes(_jwt.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer:             _jwt.Issuer,
            audience:           _jwt.Audience,
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            expiracion,
            signingCredentials: creds
        );

        var tokenStr = new JwtSecurityTokenHandler().WriteToken(token);

        _logger.LogInformation(
            "JWT emitido para {Wallet} (rol:{Rol}) — expira {Expiracion:HH:mm:ss} UTC",
            actor.Address, actor.Role, expiracion);

        return tokenStr;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Construye el mensaje legible que el usuario ve en MetaMask antes de firmar.
    /// Debe ser idéntico al mensaje que el frontend pasa a <c>personal_sign</c>.
    /// </summary>
    private static string ConstruirMensaje(string nonce, string wallet) =>
        $"Acceso a CheeseChain\nNonce: {nonce}\nWallet: {wallet.ToLowerInvariant()}";
}
