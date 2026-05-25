using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Herramientas de seeding y sincronización para entorno de desarrollo.
///
/// ⚠️  Solo disponible en Development. En Production estos endpoints
/// devuelven 404 porque el middleware de desarrollo no mapea este controller.
///
/// Flujo de uso típico:
///   1. Arrancar Anvil:       anvil
///   2. Desplegar contrato:   forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --broadcast
///   3. Sembrar blockchain:   forge script script/Seed.s.sol  --rpc-url http://localhost:8545 --broadcast
///   4. Sincronizar BD:       POST /api/v1/seed/sync
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[AllowAnonymous]
[Produces("application/json")]
public class SeedController : ControllerBase
{
    private readonly ISyncService              _sync;
    private readonly IBlockchainService        _blockchain;
    private readonly ILogger<SeedController>  _logger;

    /// <summary>Constructor.</summary>
    public SeedController(
        ISyncService             sync,
        IBlockchainService       blockchain,
        ILogger<SeedController>  logger)
    {
        _sync       = sync;
        _blockchain = blockchain;
        _logger     = logger;
    }

    // ── GET /api/v1/seed/status ──────────────────────────────────────────

    /// <summary>
    /// Verifica la conectividad con Anvil y muestra el bloque actual.
    /// Útil para confirmar que el nodo está corriendo antes de ejecutar el sync.
    /// </summary>
    /// <response code="200">Nodo conectado — devuelve número de bloque.</response>
    /// <response code="503">Anvil no disponible.</response>
    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Status()
    {
        var conectado = await _blockchain.VerificarConexionAsync();
        if (!conectado)
            return StatusCode(503, ApiResponseDto.Fail("Anvil no disponible — arranca con: anvil"));

        var bloque = await _blockchain.ObtenerBloqueActualAsync();
        return Ok(ApiResponseDto<object>.Ok(
            new { bloque, rpc = "http://localhost:8545" },
            $"Anvil conectado. Bloque actual: {bloque}"));
    }

    // ── POST /api/v1/seed/sync ───────────────────────────────────────────

    /// <summary>
    /// Sincroniza incrementalmente los eventos blockchain → PostgreSQL.
    ///
    /// Lee todos los eventos emitidos por el contrato (desde el bloque 0)
    /// y hace upsert en las tablas de PostgreSQL. Los actores y lotes existentes
    /// se actualizan; los checkpoints y transferencias del mismo lote se
    /// borran y re-insertan para garantizar consistencia.
    ///
    /// Ejecutar DESPUÉS de correr el script Foundry Seed.s.sol.
    /// </summary>
    /// <response code="200">Sincronización completada.</response>
    /// <response code="500">Error durante la sincronización.</response>
    [HttpPost("sync")]
    [ProducesResponseType(typeof(ApiResponseDto<SyncResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Sync()
    {
        _logger.LogInformation("POST /api/v1/seed/sync — sync incremental iniciado");

        try
        {
            var result = await _sync.SincronizarAsync(reset: false);
            return Ok(ApiResponseDto<SyncResultDto>.Ok(result,
                $"Sync completado en {result.Duracion.TotalSeconds:F2}s — " +
                $"A={result.ActoresSincronizados} L={result.LotesSincronizados} " +
                $"C={result.CheckpointsSincronizados} T={result.TransferenciasSincronizadas}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en POST /api/v1/seed/sync");
            return StatusCode(500, ApiResponseDto.Fail($"Error de sincronización: {ex.Message}"));
        }
    }

    // ── POST /api/v1/seed/reset ──────────────────────────────────────────

    /// <summary>
    /// TRUNCATE completo de todas las tablas de negocio + reseed desde blockchain.
    ///
    /// ⚠️ DESTRUCTIVO — borra pagos_stripe, transferencias, checkpoints, lotes y actores.
    /// Los audit_logs se conservan.
    ///
    /// Útil cuando se vuelve a desplegar el contrato y se quiere empezar desde cero.
    /// </summary>
    /// <response code="200">Reset + reseed completados.</response>
    /// <response code="500">Error durante el reset.</response>
    [HttpPost("reset")]
    [ProducesResponseType(typeof(ApiResponseDto<SyncResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reset()
    {
        _logger.LogWarning("POST /api/v1/seed/reset — TRUNCATE + reseed iniciado");

        try
        {
            var result = await _sync.SincronizarAsync(reset: true);
            return Ok(ApiResponseDto<SyncResultDto>.Ok(result,
                $"Reset + reseed completado en {result.Duracion.TotalSeconds:F2}s — " +
                $"A={result.ActoresSincronizados} L={result.LotesSincronizados} " +
                $"C={result.CheckpointsSincronizados} T={result.TransferenciasSincronizadas}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en POST /api/v1/seed/reset");
            return StatusCode(500, ApiResponseDto.Fail($"Error de reset: {ex.Message}"));
        }
    }
}
