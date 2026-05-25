using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Registro y consulta de checkpoints de trazabilidad de los lotes.
/// Los checkpoints capturan el estado del lote en cada punto de la cadena logística:
/// fabricación, salida de fábrica, llegada al hub, salida del hub,
/// llegada al comercio y puesta en venta.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class CheckpointsController : ControllerBase
{
    private readonly ICheckpointRepository _checkpointRepo;
    private readonly ILoteRepository _loteRepo;
    private readonly IActorRepository _actorRepo;
    private readonly IBlockchainService _blockchain;
    private readonly ITrazabilidadCacheRepository _cache;
    private readonly ILogger<CheckpointsController> _logger;

    /// <summary>Constructor: inyecta repositorios, servicio blockchain y logger.</summary>
    public CheckpointsController(
        ICheckpointRepository checkpointRepo,
        ILoteRepository loteRepo,
        IActorRepository actorRepo,
        IBlockchainService blockchain,
        ITrazabilidadCacheRepository cache,
        ILogger<CheckpointsController> logger)
    {
        _checkpointRepo = checkpointRepo;
        _loteRepo       = loteRepo;
        _actorRepo      = actorRepo;
        _blockchain     = blockchain;
        _cache          = cache;
        _logger         = logger;
    }

    // ── GET /api/v1/checkpoints/lote/{loteId} ────────────────────────────────

    /// <summary>
    /// Obtiene todos los checkpoints de un lote, ordenados cronológicamente.
    /// </summary>
    /// <param name="loteId">ID del lote.</param>
    /// <returns>Lista de checkpoints del lote.</returns>
    /// <response code="200">Checkpoints devueltos correctamente.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpGet("lote/{loteId:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Checkpoint>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorLote(int loteId)
    {
        var lote = await _loteRepo.ObtenerPorIdAsync(loteId);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {loteId} no encontrado"));

        var checkpoints = await _checkpointRepo.ObtenerPorLoteAsync(loteId);
        return Ok(ApiResponseDto<IEnumerable<Checkpoint>>.Ok(checkpoints));
    }

    // ── GET /api/v1/checkpoints/alertas ──────────────────────────────────────

    /// <summary>
    /// Obtiene todos los checkpoints con alerta de cadena de frío activa.
    /// Una alerta se activa cuando la temperatura registrada está fuera
    /// del rango [TemperaturaMinRequerida, TemperaturaMaxRequerida] del lote.
    /// </summary>
    /// <returns>Lista de checkpoints con alerta.</returns>
    /// <response code="200">Checkpoints con alerta devueltos.</response>
    [HttpGet("alertas")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Checkpoint>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerConAlertas()
    {
        var alertas = await _checkpointRepo.ObtenerConAlertasAsync();
        return Ok(ApiResponseDto<IEnumerable<Checkpoint>>.Ok(alertas));
    }

    // ── POST /api/v1/checkpoints ──────────────────────────────────────────────

    /// <summary>
    /// Registra un nuevo checkpoint de trazabilidad para un lote.
    /// El checkpoint se registra primero on-chain y luego en PostgreSQL.
    /// Si la temperatura está fuera de rango, se activa la alerta de cadena de frío.
    /// La caché de trazabilidad pública se invalida automáticamente.
    /// </summary>
    /// <param name="dto">Datos del checkpoint a registrar.</param>
    /// <returns>ID del checkpoint creado, hash de transacción y si hay alerta.</returns>
    /// <response code="201">Checkpoint registrado correctamente.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear([FromBody] CrearCheckpointDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponseDto.Fail("Datos inválidos", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList()));

        // Verificar que el lote existe
        var lote = await _loteRepo.ObtenerPorIdAsync(dto.LoteId);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {dto.LoteId} no encontrado"));

        // Obtener actor autenticado
        var actorAddress = Request.Headers["X-Wallet-Address"].FirstOrDefault()
            ?? "0x70997970C51812dc3A010C7d01b50e0d17dc79C8";

        var actor = await _actorRepo.ObtenerPorWalletAsync(actorAddress);
        var actorNombre = actor?.Nombre ?? actorAddress;

        // Evaluar alerta de cadena de frío
        var alertaCadenaFrio = dto.Temperatura < lote.TemperaturaMinRequerida
                            || dto.Temperatura > lote.TemperaturaMaxRequerida;

        if (alertaCadenaFrio)
            _logger.LogWarning(
                "⚠️ ALERTA CADENA FRÍO — Lote {LoteId}: temp {Temp}°C fuera de rango [{Min},{Max}]",
                dto.LoteId, dto.Temperatura,
                lote.TemperaturaMinRequerida, lote.TemperaturaMaxRequerida);

        // Conversiones para el contrato (GPS × 1e6, Temperatura × 10)
        var latX1e6  = (int)(dto.Latitud    * 1_000_000);
        var lonX1e6  = (int)(dto.Longitud   * 1_000_000);
        var tempX10  = (int)(dto.Temperatura * 10);

        // Private key de demo (en producción viene del request seguro del actor)
        var actorPrivateKey = "0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d";

        try
        {
            // 1. Registrar on-chain
            string? txHash = null;
            string? blockchainWarning = null;
            try
            {
                txHash = await _blockchain.RegistrarCheckpointAsync(
                    actorAddress, actorPrivateKey, dto.LoteId,
                    dto.TipoCheckpoint, latX1e6, lonX1e6, tempX10, dto.Humedad);
            }
            catch (Exception exBc)
            {
                var msg = exBc.Message;
                bool esLoteAusente  = msg.Contains("Lote no existe") || msg.Contains("Lote not found");
                bool esActorAusente = msg.Contains("Actor no registrado") || msg.Contains("Actor not found");

                if (esLoteAusente || esActorAusente)
                {
                    _logger.LogWarning(
                        "Recovery blockchain: actor={ActorAusente} lote={LoteAusente}. Re-sincronizando…",
                        esActorAusente, esLoteAusente);
                    try
                    {
                        // 1. Asegurar TODOS los actores que aparecen como fabricantes on-chain
                        var todosActores = (await _actorRepo.ObtenerTodosAsync()).ToList();
                        foreach (var a in todosActores)
                        {
                            try { await _blockchain.RegistrarActorAsync(a.Address, (int)a.Role, a.Nombre); } catch { }
                            try { await _blockchain.AprobarActorAsync(a.Address); } catch { }
                        }

                        // 2. Si el lote no existe on-chain, re-crear todos los lotes de PG en orden
                        //    (así blockchain IDs 1,2,3… coinciden con PG IDs 1,2,3…)
                        if (esLoteAusente)
                        {
                            var todosLotes = (await _loteRepo.ObtenerTodosAsync())
                                .OrderBy(l => l.Id)
                                .Where(l => l.Id <= dto.LoteId)
                                .ToList();

                            // Private keys de desarrollo (Anvil) por rol de fabricante
                            var pkPorWallet = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                            {
                                ["0x70997970C51812dc3A010C7d01b50e0d17dc79C8"] =
                                    "0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d"
                            };

                            foreach (var l in todosLotes)
                            {
                                try
                                {
                                    var pk = pkPorWallet.TryGetValue(l.FabricanteAddress, out var k)
                                        ? k : "0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d";

                                    await _blockchain.CrearLoteAsync(
                                        l.FabricanteAddress, pk,
                                        l.TipoQueso, l.FechaElaboracion, l.FechaCaducidad,
                                        l.CantidadGramos, l.NumUnidades,
                                        (int)(l.TemperaturaMinRequerida * 10),
                                        (int)(l.TemperaturaMaxRequerida * 10),
                                        l.HumedadMinRequerida, l.HumedadMaxRequerida,
                                        l.IpfsMetadataHash);

                                    _logger.LogInformation("Lote {Id} re-creado on-chain", l.Id);
                                }
                                catch (Exception exL)
                                {
                                    _logger.LogWarning("No se pudo re-crear lote {Id}: {E}", l.Id, exL.Message);
                                }
                            }
                        }

                        // 3. Reintentar el checkpoint
                        txHash = await _blockchain.RegistrarCheckpointAsync(
                            actorAddress, actorPrivateKey, dto.LoteId,
                            dto.TipoCheckpoint, latX1e6, lonX1e6, tempX10, dto.Humedad);
                        _logger.LogInformation("Recovery exitoso. Checkpoint registrado. TxHash: {Tx}", txHash);
                    }
                    catch (Exception exRetry)
                    {
                        blockchainWarning = $"Recovery falló: {exRetry.Message[..Math.Min(exRetry.Message.Length, 120)]}";
                        _logger.LogWarning("Checkpoint guardado solo en BD (blockchain falló tras recovery): {Error}", exRetry.Message);
                    }
                }
                else
                {
                    blockchainWarning = $"Blockchain no disponible: {msg[..Math.Min(msg.Length, 100)]}";
                    _logger.LogWarning("Checkpoint guardado solo en BD (blockchain falló): {Error}", msg);
                }
            }

            // 2. Guardar en PostgreSQL siempre
            var id = await _checkpointRepo.CrearAsync(dto, actorAddress, actorNombre, alertaCadenaFrio);

            // 3. Invalidar caché pública
            await _cache.InvalidarAsync(dto.LoteId);

            _logger.LogInformation(
                "Checkpoint '{Tipo}' registrado. ID: {Id}, TxHash: {TxHash}",
                dto.TipoCheckpoint, id, txHash ?? "N/A");

            var mensaje = blockchainWarning is not null
                ? $"Checkpoint guardado en BD (sin blockchain — arrancá Anvil). {blockchainWarning}"
                : alertaCadenaFrio
                    ? "Checkpoint registrado — ¡ALERTA DE CADENA DE FRÍO ACTIVADA!"
                    : "Checkpoint registrado correctamente";

            return CreatedAtAction(null, null, ApiResponseDto<object>.Ok(new
            {
                id,
                txHash,
                alertaCadenaFrio
            }, mensaje));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registrando checkpoint para lote {LoteId}", dto.LoteId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponseDto.Fail($"Error al registrar el checkpoint: {ex.Message}"));
        }
    }
}
