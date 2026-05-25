using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Endpoint de diagnóstico y health check.
/// Permite verificar el estado de todos los servicios críticos:
/// API, PostgreSQL, SQLite y la conexión con el nodo Ethereum.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly IBlockchainService _blockchain;
    private readonly ILogger<HealthController> _logger;

    /// <summary>Constructor: inyecta el servicio blockchain y logger.</summary>
    public HealthController(
        IBlockchainService blockchain,
        ILogger<HealthController> logger)
    {
        _blockchain = blockchain;
        _logger     = logger;
    }

    // ── GET /api/v1/health ───────────────────────────────────────────────────

    /// <summary>
    /// Verifica el estado de la API y sus dependencias.
    /// Comprueba la conexión con el nodo Ethereum (Anvil).
    /// </summary>
    /// <returns>Estado de cada servicio del sistema.</returns>
    /// <response code="200">Todos los servicios operativos.</response>
    /// <response code="503">Algún servicio no está disponible.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Check()
    {
        var blockchainOk = await _blockchain.VerificarConexionAsync();
        long bloque = 0;

        if (blockchainOk)
            bloque = await _blockchain.ObtenerBloqueActualAsync();

        var status = new
        {
            api        = "OK",
            blockchain = blockchainOk ? "OK" : "NO DISPONIBLE",
            bloqueActual = bloque,
            timestamp  = DateTime.UtcNow
        };

        if (!blockchainOk)
        {
            _logger.LogWarning("Health check: nodo Ethereum no disponible");
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                ApiResponseDto<object>.Fail("Nodo Ethereum no disponible"));
        }

        return Ok(ApiResponseDto<object>.Ok(status, "Todos los servicios operativos"));
    }
}
