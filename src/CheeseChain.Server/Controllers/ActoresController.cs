using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Gestión de actores del ecosistema CheeseChain.
/// Los actores son los participantes de la cadena de suministro:
/// Fabricantes, Hubs Logísticos y Comercios Detallistas.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class ActoresController : ControllerBase
{
    private readonly IActorRepository _actorRepo;
    private readonly IBlockchainService _blockchain;
    private readonly ILogger<ActoresController> _logger;

    /// <summary>Constructor: inyecta repositorio, servicio blockchain y logger.</summary>
    public ActoresController(
        IActorRepository actorRepo,
        IBlockchainService blockchain,
        ILogger<ActoresController> logger)
    {
        _actorRepo  = actorRepo;
        _blockchain = blockchain;
        _logger     = logger;
    }

    // ── GET /api/v1/actores ──────────────────────────────────────────────────

    /// <summary>
    /// Obtiene todos los actores registrados en el sistema.
    /// </summary>
    /// <returns>Lista de actores con su estado y datos de ubicación.</returns>
    /// <response code="200">Lista de actores devuelta correctamente.</response>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<Actor>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerTodos()
    {
        var actores = await _actorRepo.ObtenerTodosAsync();
        return Ok(ApiResponseDto<IEnumerable<Actor>>.Ok(actores));
    }

    // ── GET /api/v1/actores/{id} ─────────────────────────────────────────────

    /// <summary>
    /// Obtiene un actor específico por su ID.
    /// </summary>
    /// <param name="id">ID interno del actor en PostgreSQL.</param>
    /// <returns>Datos completos del actor.</returns>
    /// <response code="200">Actor encontrado.</response>
    /// <response code="404">Actor no encontrado.</response>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<Actor>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var actor = await _actorRepo.ObtenerPorIdAsync(id);
        if (actor is null)
            return NotFound(ApiResponseDto.Fail($"Actor con ID {id} no encontrado"));

        return Ok(ApiResponseDto<Actor>.Ok(actor));
    }

    // ── GET /api/v1/actores/wallet/{address} ─────────────────────────────────

    /// <summary>
    /// Obtiene un actor por su dirección Ethereum (wallet).
    /// </summary>
    /// <param name="address">Dirección Ethereum del actor (42 chars, empieza con 0x).</param>
    /// <returns>Datos del actor o 404 si no existe.</returns>
    /// <response code="200">Actor encontrado.</response>
    /// <response code="404">No existe actor con esa wallet.</response>
    [HttpGet("wallet/{address}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<Actor>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorWallet(string address)
    {
        var actor = await _actorRepo.ObtenerPorWalletAsync(address);
        if (actor is null)
            return NotFound(ApiResponseDto.Fail($"No existe actor con wallet {address}"));

        return Ok(ApiResponseDto<Actor>.Ok(actor));
    }

    // ── POST /api/v1/actores ─────────────────────────────────────────────────

    /// <summary>
    /// Registra un nuevo actor en el contrato inteligente y en PostgreSQL.
    /// Solo el administrador puede registrar actores.
    /// El actor queda en estado Pendiente hasta que sea aprobado.
    /// </summary>
    /// <param name="dto">Datos del nuevo actor.</param>
    /// <returns>ID del actor creado y hash de la transacción blockchain.</returns>
    /// <response code="201">Actor registrado correctamente.</response>
    /// <response code="400">Datos inválidos o actor ya existe.</response>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearActorDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponseDto.Fail("Datos inválidos", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList()));

        // Verificar que la wallet no está ya registrada
        if (await _actorRepo.ExistePorWalletAsync(dto.DireccionWallet))
            return BadRequest(ApiResponseDto.Fail($"Ya existe un actor con wallet {dto.DireccionWallet}"));

        // 1. Intentar registrar en blockchain (tolerante a fallos en dev)
        string? txHash = null;
        string? blockchainWarning = null;
        try
        {
            txHash = await _blockchain.RegistrarActorAsync(
                dto.DireccionWallet, (int)dto.Rol, dto.Nombre);
        }
        catch (Exception ex)
        {
            // En desarrollo, si Anvil no está corriendo o el contrato no está
            // desplegado, continuamos guardando en PostgreSQL y avisamos.
            blockchainWarning = $"Blockchain no disponible: {ex.Message[..Math.Min(ex.Message.Length, 120)]}";
            _logger.LogWarning("Actor '{Nombre}' guardado solo en BD (blockchain falló): {Error}",
                dto.Nombre, ex.Message);
        }

        // 2. Guardar en PostgreSQL siempre
        var id = await _actorRepo.CrearAsync(dto);

        _logger.LogInformation("Actor '{Nombre}' registrado. ID: {Id}, TxHash: {TxHash}",
            dto.Nombre, id, txHash ?? "N/A");

        return CreatedAtAction(nameof(ObtenerPorId), new { id },
            ApiResponseDto<object>.Ok(
                new { id, txHash, blockchainWarning },
                blockchainWarning is null
                    ? "Actor registrado correctamente"
                    : "Actor guardado en BD (sin blockchain — arrancá Anvil y redesplegá el contrato)"));
    }

    // ── PATCH /api/v1/actores/{id}/aprobar ────────────────────────────────────

    /// <summary>
    /// Aprueba un actor previamente registrado, cambiando su estado a Aprobado.
    /// Solo el administrador puede aprobar actores.
    /// También llama al contrato para aprobar el actor on-chain.
    /// </summary>
    /// <param name="id">ID del actor a aprobar.</param>
    /// <response code="200">Actor aprobado correctamente.</response>
    /// <response code="404">Actor no encontrado.</response>
    [HttpPatch("{id:int}/aprobar")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Aprobar(int id)
    {
        var actor = await _actorRepo.ObtenerPorIdAsync(id);
        if (actor is null)
            return NotFound(ApiResponseDto.Fail($"Actor con ID {id} no encontrado"));

        try
        {
            string? txHash = null;
            string? warning = null;

            try
            {
                // Intentar aprobar on-chain directamente
                txHash = await _blockchain.AprobarActorAsync(actor.Address);
            }
            catch (Exception exAprobar) when (
                exAprobar.Message.Contains("Actor no encontrado") ||
                exAprobar.Message.Contains("not found") ||
                exAprobar.Message.Contains("revert"))
            {
                // El actor no está registrado en blockchain → registrarlo primero
                _logger.LogWarning(
                    "Actor {Id} no estaba en blockchain. Registrando antes de aprobar…", id);
                try
                {
                    await _blockchain.RegistrarActorAsync(
                        actor.Address, (int)actor.Role, actor.Nombre);

                    txHash = await _blockchain.AprobarActorAsync(actor.Address);
                }
                catch (Exception exRegistro)
                {
                    // Blockchain no disponible — aprobar solo en PostgreSQL
                    warning = $"Aprobado solo en BD (blockchain: {exRegistro.Message[..Math.Min(exRegistro.Message.Length, 100)]})";
                    _logger.LogWarning("Actor {Id} aprobado sin blockchain: {Error}", id, exRegistro.Message);
                }
            }

            // Actualizar estado en PostgreSQL siempre (1 = Aprobado)
            await _actorRepo.ActualizarEstadoAsync(id, 1);

            _logger.LogInformation("Actor {Id} ({Wallet}) aprobado. TxHash: {TxHash}",
                id, actor.Address, txHash ?? "N/A");

            var mensaje = warning is not null
                ? warning
                : $"Actor aprobado correctamente. TxHash: {txHash}";

            return Ok(ApiResponseDto.OkNoData(mensaje));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error aprobando actor {Id} ({Wallet}): {Mensaje}", id, actor.Address, ex.Message);

            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponseDto.Fail($"Error al aprobar: {ex.Message}"));
        }
    }
}
