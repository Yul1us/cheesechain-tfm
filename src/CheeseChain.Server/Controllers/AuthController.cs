using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Autenticación web3 para actores de CheeseChain.
///
/// <para><b>Flujo Sign-In with Ethereum (SIWE):</b></para>
/// <list type="number">
///   <item><c>GET /api/v1/auth/challenge?wallet=0x…</c> — obtener nonce a firmar.</item>
///   <item>El usuario firma el nonce en MetaMask (personal_sign).</item>
///   <item><c>POST /api/v1/auth/login</c> — verificar firma y recibir JWT.</item>
///   <item>Usar el JWT como <c>Bearer</c> en el header <c>Authorization</c>.</item>
/// </list>
///
/// <para>En entorno Development está disponible <c>POST /api/v1/auth/dev-token</c>
/// para obtener un token sin firma (solo para pruebas con Scalar).</para>
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IAuthService      _auth;
    private readonly IActorRepository  _actorRepo;
    private readonly ILogger<AuthController> _logger;

    /// <summary>Constructor: inyecta AuthService, repositorio de actores y logger.</summary>
    public AuthController(
        IAuthService auth,
        IActorRepository actorRepo,
        ILogger<AuthController> logger)
    {
        _auth      = auth;
        _actorRepo = actorRepo;
        _logger    = logger;
    }

    // ── GET /api/v1/auth/challenge ────────────────────────────────────────────

    /// <summary>
    /// Paso 1 del login web3: genera un nonce efímero para la wallet indicada.
    /// El nonce caduca en 5 minutos y solo puede usarse una vez.
    /// El cliente debe firmar el mensaje completo con MetaMask (personal_sign).
    /// </summary>
    /// <param name="wallet">Dirección Ethereum del actor (0x...).</param>
    /// <returns>Nonce y el mensaje exacto que debe firmarse.</returns>
    /// <response code="200">Nonce generado correctamente.</response>
    /// <response code="400">Wallet no proporcionada o formato inválido.</response>
    [HttpGet("challenge")]
    [ProducesResponseType(typeof(ApiResponseDto<ChallengeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
    public IActionResult Challenge([FromQuery] string wallet)
    {
        if (string.IsNullOrWhiteSpace(wallet) || !wallet.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return BadRequest(ApiResponseDto<object>.Fail("Wallet inválida — debe comenzar con 0x"));

        var nonce   = _auth.GenerarNonce(wallet);
        var mensaje = $"Acceso a CheeseChain\nNonce: {nonce}\nWallet: {wallet.ToLowerInvariant()}";

        return Ok(ApiResponseDto<ChallengeResponseDto>.Ok(
            new ChallengeResponseDto { Nonce = nonce, Mensaje = mensaje },
            "Firma este mensaje con MetaMask usando personal_sign"));
    }

    // ── POST /api/v1/auth/login ───────────────────────────────────────────────

    /// <summary>
    /// Paso 2 del login web3: verifica la firma y emite un JWT si es válida.
    /// El actor debe estar registrado y aprobado en el sistema para recibir token.
    /// </summary>
    /// <param name="dto">Wallet, nonce y firma hex producida por MetaMask.</param>
    /// <returns>JWT Bearer token y datos del actor autenticado.</returns>
    /// <response code="200">Login correcto — JWT incluido en la respuesta.</response>
    /// <response code="400">Parámetros inválidos o firma incorrecta.</response>
    /// <response code="403">Actor no registrado o pendiente de aprobación.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponseDto<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Wallet) ||
            string.IsNullOrWhiteSpace(dto.Nonce)  ||
            string.IsNullOrWhiteSpace(dto.Firma))
            return BadRequest(ApiResponseDto<object>.Fail("Wallet, nonce y firma son obligatorios"));

        // 1. Verificar la firma criptográficamente
        var firmaValida = _auth.VerificarFirma(dto.Wallet, dto.Nonce, dto.Firma);
        if (!firmaValida)
        {
            _logger.LogWarning("Login fallido — firma inválida para wallet {Wallet}", dto.Wallet);
            return BadRequest(ApiResponseDto<object>.Fail("Firma inválida o nonce expirado"));
        }

        // 2. Buscar el actor en la BD — debe estar registrado
        var actor = await _actorRepo.ObtenerPorWalletAsync(dto.Wallet);
        if (actor is null)
        {
            _logger.LogWarning("Login fallido — wallet {Wallet} no está registrada", dto.Wallet);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponseDto<object>.Fail("Wallet no registrada en CheeseChain"));
        }

        // 3. Verificar que el actor fue aprobado por el administrador
        if (actor.Status != CheeseChain.Shared.Enums.ActorStatus.Approved)
        {
            _logger.LogWarning(
                "Login fallido — actor {Wallet} en estado {Status}",
                dto.Wallet, actor.Status);
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponseDto<object>.Fail(
                    $"Actor pendiente de aprobación (estado: {actor.Status})"));
        }

        // 4. Emitir JWT
        var token = _auth.GenerarToken(actor);

        return Ok(ApiResponseDto<LoginResponseDto>.Ok(
            new LoginResponseDto
            {
                Token      = token,
                Wallet     = actor.Address.ToLowerInvariant(),
                Nombre     = actor.Nombre,
                Rol        = actor.Role.ToString(),
                ExpiraUtc  = DateTime.UtcNow.AddMinutes(60) // referencia — el JWT tiene su propia expiración
            },
            "Login correcto"));
    }

    // ── POST /api/v1/auth/dev-token ───────────────────────────────────────────

    /// <summary>
    /// [Solo Development] Emite un JWT sin verificar firma.
    /// Permite probar endpoints protegidos desde Scalar sin MetaMask.
    /// No disponible en producción.
    /// </summary>
    /// <param name="wallet">Wallet del actor a simular (debe existir en la BD).</param>
    /// <param name="env">Entorno de ejecución inyectado por DI (bloquea en producción).</param>
    /// <returns>JWT de prueba.</returns>
    /// <response code="200">Token de prueba emitido.</response>
    /// <response code="404">Wallet no encontrada en la BD.</response>
    /// <response code="503">Endpoint no disponible fuera de Development.</response>
    [HttpPost("dev-token")]
    [ProducesResponseType(typeof(ApiResponseDto<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> DevToken(
        [FromQuery] string wallet,
        [FromServices] IWebHostEnvironment env)
    {
        // Bloquear en producción — este endpoint no debe existir en prod
        if (!env.IsDevelopment())
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                ApiResponseDto<object>.Fail("Endpoint solo disponible en Development"));

        if (string.IsNullOrWhiteSpace(wallet))
            return BadRequest(ApiResponseDto<object>.Fail("Wallet requerida"));

        var actor = await _actorRepo.ObtenerPorWalletAsync(wallet);
        if (actor is null)
        {
            // En dev, si no existe, crear un actor ficticio para probar
            actor = new Actor
            {
                Id      = 0,
                Address = wallet.ToLowerInvariant(),
                Nombre  = "Dev Tester",
                Role    = CheeseChain.Shared.Enums.ActorRole.Fabricante,
                Status  = CheeseChain.Shared.Enums.ActorStatus.Approved
            };
            _logger.LogWarning(
                "DevToken: wallet {Wallet} no encontrada — usando actor ficticio para testing",
                wallet);
        }

        var token = _auth.GenerarToken(actor);

        return Ok(ApiResponseDto<LoginResponseDto>.Ok(
            new LoginResponseDto
            {
                Token     = token,
                Wallet    = actor.Address.ToLowerInvariant(),
                Nombre    = actor.Nombre,
                Rol       = actor.Role.ToString(),
                ExpiraUtc = DateTime.UtcNow.AddMinutes(60)
            },
            "⚠️ Token de desarrollo — NO usar en producción"));
    }
}

// ── DTOs locales del módulo de Auth ──────────────────────────────────────────

/// <summary>Respuesta del endpoint challenge con nonce y mensaje a firmar.</summary>
public class ChallengeResponseDto
{
    /// <summary>Nonce aleatorio de 32 bytes (64 chars hex).</summary>
    public string Nonce { get; set; } = string.Empty;

    /// <summary>Mensaje completo que el usuario debe firmar con MetaMask.</summary>
    public string Mensaje { get; set; } = string.Empty;
}

/// <summary>Request del endpoint login con la firma producida por MetaMask.</summary>
public class LoginRequestDto
{
    /// <summary>Dirección Ethereum del actor (0x...).</summary>
    public string Wallet { get; set; } = string.Empty;

    /// <summary>Nonce obtenido de /challenge.</summary>
    public string Nonce { get; set; } = string.Empty;

    /// <summary>Firma hex producida por MetaMask con personal_sign.</summary>
    public string Firma { get; set; } = string.Empty;
}

/// <summary>Respuesta del login exitoso con JWT y datos del actor.</summary>
public class LoginResponseDto
{
    /// <summary>JWT Bearer token para usar en el header Authorization.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Wallet del actor autenticado.</summary>
    public string Wallet { get; set; } = string.Empty;

    /// <summary>Nombre del actor.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Rol del actor: Fabricante, HubLogistico, ComercioDetallista.</summary>
    public string Rol { get; set; } = string.Empty;

    /// <summary>Timestamp UTC de expiración del token.</summary>
    public DateTime ExpiraUtc { get; set; }
}
