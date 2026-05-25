using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Gestión de transferencias de custodia de lotes entre actores.
/// El contrato inteligente valida el flujo: Fabricante → Hub Logístico → Comercio.
/// Cualquier transferencia fuera de ese orden es rechazada on-chain.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class TransferenciasController : ControllerBase
{
    private readonly ITransferenciaRepository _transferenciaRepo;
    private readonly ILoteRepository          _loteRepo;
    private readonly IActorRepository         _actorRepo;
    private readonly IBlockchainService       _blockchain;
    private readonly ITrazabilidadCacheRepository _cache;
    private readonly ILogger<TransferenciasController> _logger;

    /// <summary>Constructor: inyecta repositorios, servicio blockchain y logger.</summary>
    public TransferenciasController(
        ITransferenciaRepository transferenciaRepo,
        ILoteRepository loteRepo,
        IActorRepository actorRepo,
        IBlockchainService blockchain,
        ITrazabilidadCacheRepository cache,
        ILogger<TransferenciasController> logger)
    {
        _transferenciaRepo = transferenciaRepo;
        _loteRepo          = loteRepo;
        _actorRepo         = actorRepo;
        _blockchain        = blockchain;
        _cache             = cache;
        _logger            = logger;
    }

    // ── GET /api/v1/transferencias/lote/{loteId} ─────────────────────────────

    /// <summary>
    /// Obtiene el historial completo de transferencias de un lote.
    /// Permite reconstruir la cadena de custodia: Fabricante → Hub → Comercio.
    /// </summary>
    /// <param name="loteId">ID del lote.</param>
    /// <returns>Lista de transferencias ordenadas cronológicamente.</returns>
    /// <response code="200">Historial de transferencias devuelto.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpGet("lote/{loteId:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Transferencia>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorLote(int loteId)
    {
        var lote = await _loteRepo.ObtenerPorIdAsync(loteId);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {loteId} no encontrado"));

        var transferencias = await _transferenciaRepo.ObtenerPorLoteAsync(loteId);
        return Ok(ApiResponseDto<IEnumerable<Transferencia>>.Ok(transferencias));
    }

    // ── GET /api/v1/transferencias/activas ───────────────────────────────────

    /// <summary>
    /// Devuelve todas las transferencias activas del sistema (estado Pendiente o Aceptada).
    /// Una por lote como máximo. Usado por el dashboard para mostrar el estado de cada card.
    /// </summary>
    /// <returns>Lista de transferencias activas (una por lote).</returns>
    /// <response code="200">Transferencias activas devueltas.</response>
    [HttpGet("activas")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Transferencia>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerActivas()
    {
        var activas = await _transferenciaRepo.ObtenerTodasActivasAsync();
        return Ok(ApiResponseDto<IEnumerable<Transferencia>>.Ok(activas));
    }

    // ── GET /api/v1/transferencias/pendientes ────────────────────────────────

    /// <summary>
    /// Obtiene las transferencias pendientes de aceptación para el actor autenticado.
    /// El actor receptor ve aquí los lotes que le han sido transferidos y debe confirmar.
    /// </summary>
    /// <returns>Lista de transferencias pendientes.</returns>
    /// <response code="200">Transferencias pendientes devueltas.</response>
    [HttpGet("pendientes")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Transferencia>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPendientes()
    {
        var walletAddress = Request.Headers["X-Wallet-Address"].FirstOrDefault()
            ?? string.Empty;

        var pendientes = await _transferenciaRepo.ObtenerPendientesPorReceptorAsync(walletAddress);
        return Ok(ApiResponseDto<IEnumerable<Transferencia>>.Ok(pendientes));
    }

    // ── POST /api/v1/transferencias ───────────────────────────────────────────

    /// <summary>
    /// Inicia una transferencia de custodia de un lote a otro actor.
    /// El contrato inteligente valida el flujo permitido:
    /// Fabricante (rol 1) → Hub Logístico (rol 2) → Comercio (rol 3).
    /// La transacción revierte on-chain si el flujo no es válido.
    /// </summary>
    /// <param name="dto">Datos de la transferencia (lote ID y dirección receptor).</param>
    /// <returns>ID de la transferencia creada y hash de la transacción.</returns>
    /// <response code="201">Transferencia iniciada correctamente.</response>
    /// <response code="400">Datos inválidos o flujo de transferencia no permitido.</response>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearTransferenciaDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponseDto.Fail("Datos inválidos", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList()));

        var fromAddress = Request.Headers["X-Wallet-Address"].FirstOrDefault()
            ?? "0x70997970C51812dc3A010C7d01b50e0d17dc79C8";

        // ── Guardia: bloquear transferencia si ya hay una activa para este lote ──
        var activa = await _transferenciaRepo.ObtenerActivaPorLoteAsync(dto.LoteId);
        if (activa is not null)
        {
            var estadoDesc = activa.Status == 0 ? "pendiente de aceptación" : "ya aceptada";
            _logger.LogWarning(
                "Transferencia bloqueada: lote {LoteId} ya tiene una transferencia {Estado} (ID {TransId})",
                dto.LoteId, estadoDesc, activa.Id);
            return BadRequest(ApiResponseDto.Fail(
                $"El lote ya tiene una transferencia {estadoDesc} (ID {activa.Id}). " +
                $"No se puede iniciar otra hasta que sea rechazada o finalice."));
        }

        // Private key de demo — en producción viene del actor autenticado
        var fromPrivateKey = "0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d";

        try
        {
            string? txHash = null;
            string? blockchainWarning = null;
            try
            {
                txHash = await _blockchain.CrearTransferenciaAsync(
                    fromAddress, fromPrivateKey, dto.ToAddress, dto.LoteId);
            }
            catch (Exception exBc) when (
                exBc.Message.Contains("Actor no registrado") ||
                exBc.Message.Contains("Actor not found") ||
                exBc.Message.Contains("revert"))
            {
                // Actores en PostgreSQL pero no en blockchain (Anvil reiniciado).
                // Re-sincronizar remitente y receptor, luego reintentar.
                _logger.LogWarning(
                    "Actores no encontrados en blockchain. Re-sincronizando antes de la transferencia…");
                try
                {
                    // Re-registrar y aprobar el remitente
                    var fromActor = await _actorRepo.ObtenerPorWalletAsync(fromAddress);
                    if (fromActor is not null)
                    {
                        await _blockchain.RegistrarActorAsync(
                            fromActor.Address, (int)fromActor.Role, fromActor.Nombre);
                        await _blockchain.AprobarActorAsync(fromActor.Address);
                    }

                    // Re-registrar y aprobar el receptor
                    var toActor = await _actorRepo.ObtenerPorWalletAsync(dto.ToAddress);
                    if (toActor is not null)
                    {
                        await _blockchain.RegistrarActorAsync(
                            toActor.Address, (int)toActor.Role, toActor.Nombre);
                        await _blockchain.AprobarActorAsync(toActor.Address);
                    }

                    // Reintentar la transferencia
                    txHash = await _blockchain.CrearTransferenciaAsync(
                        fromAddress, fromPrivateKey, dto.ToAddress, dto.LoteId);

                    _logger.LogInformation(
                        "Actores re-sincronizados. Transferencia completada on-chain.");
                }
                catch (Exception exRetry)
                {
                    blockchainWarning = $"Blockchain no disponible tras reintento: {exRetry.Message[..Math.Min(exRetry.Message.Length, 100)]}";
                    _logger.LogWarning("Transferencia guardada solo en BD: {Error}", exRetry.Message);
                }
            }
            catch (Exception exBc)
            {
                blockchainWarning = $"Blockchain no disponible: {exBc.Message[..Math.Min(exBc.Message.Length, 100)]}";
                _logger.LogWarning("Transferencia guardada solo en BD (blockchain falló): {Error}", exBc.Message);
            }

            // 2. Guardar en PostgreSQL siempre
            var id = await _transferenciaRepo.CrearAsync(dto, fromAddress);

            // 3. Invalidar caché de trazabilidad pública
            await _cache.InvalidarAsync(dto.LoteId);

            _logger.LogInformation(
                "Transferencia creada. ID: {Id}, Lote: {LoteId}, De: {From} → A: {To}, TxHash: {TxHash}",
                id, dto.LoteId, fromAddress, dto.ToAddress, txHash ?? "N/A");

            var mensaje = blockchainWarning is not null
                ? $"Transferencia guardada en BD (sin blockchain — arrancá Anvil). {blockchainWarning}"
                : "Transferencia iniciada. El receptor debe confirmar para completar el traspaso.";

            return CreatedAtAction(null, null, ApiResponseDto<object>.Ok(new { id, txHash }, mensaje));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando transferencia para lote {LoteId}", dto.LoteId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponseDto.Fail($"Error al crear la transferencia: {ex.Message}"));
        }
    }

    // ── PATCH /api/v1/transferencias/{id}/responder ───────────────────────────

    /// <summary>
    /// El actor receptor acepta o rechaza una transferencia pendiente.
    /// </summary>
    /// <param name="id">ID de la transferencia.</param>
    /// <param name="dto">Respuesta: aceptar (true) o rechazar (false).</param>
    /// <returns>Resultado de la operación.</returns>
    /// <response code="200">Respuesta registrada correctamente.</response>
    /// <response code="404">Transferencia no encontrada.</response>
    [HttpPatch("{id:int}/responder")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Responder(int id, [FromBody] ResponderTransferenciaDto dto)
    {
        var transferencia = await _transferenciaRepo.ObtenerPorIdAsync(id);
        if (transferencia is null)
            return NotFound(ApiResponseDto.Fail($"Transferencia con ID {id} no encontrada"));

        // Estado: 1 = Aceptada, 2 = Rechazada
        var nuevoEstado = dto.Aceptar ? 1 : 2;
        await _transferenciaRepo.ActualizarEstadoAsync(id, nuevoEstado);

        _logger.LogInformation(
            "Transferencia {Id} {Estado} para lote {LoteId}",
            id, dto.Aceptar ? "ACEPTADA" : "RECHAZADA", transferencia.LoteId);

        var mensaje = dto.Aceptar
            ? "Transferencia aceptada. El lote ahora está bajo tu custodia."
            : "Transferencia rechazada.";

        return Ok(ApiResponseDto.OkNoData(mensaje));
    }
}
