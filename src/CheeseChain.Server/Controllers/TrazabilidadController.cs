using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// API pública de trazabilidad — accesible sin autenticación.
/// El consumidor escanea el QR del queso y llega a esta ruta para ver
/// toda la historia del lote: fabricación, transporte, cadena de frío.
/// NO requiere MetaMask ni wallet. Es la ventana transparente al blockchain.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[AllowAnonymous]
public class TrazabilidadController : ControllerBase
{
    private readonly ILoteRepository _loteRepo;
    private readonly ICheckpointRepository _checkpointRepo;
    private readonly IActorRepository _actorRepo;
    private readonly ITrazabilidadCacheRepository _cache;
    private readonly ILogger<TrazabilidadController> _logger;

    /// <summary>Constructor: inyecta repositorios y logger.</summary>
    public TrazabilidadController(
        ILoteRepository loteRepo,
        ICheckpointRepository checkpointRepo,
        IActorRepository actorRepo,
        ITrazabilidadCacheRepository cache,
        ILogger<TrazabilidadController> logger)
    {
        _loteRepo       = loteRepo;
        _checkpointRepo = checkpointRepo;
        _actorRepo      = actorRepo;
        _cache          = cache;
        _logger         = logger;
    }

    // ── GET /api/v1/trazabilidad/{loteId} ────────────────────────────────────

    /// <summary>
    /// Obtiene la trazabilidad completa de un lote de queso.
    /// Esta es la ruta pública que consulta el consumidor al escanear el código QR.
    /// Los datos se sirven desde la caché SQLite cuando están disponibles,
    /// y se regeneran desde PostgreSQL si la caché expiró o fue invalidada.
    /// </summary>
    /// <param name="loteId">ID del lote de queso.</param>
    /// <returns>
    /// Toda la información pública del lote: fabricante, tipo de queso,
    /// denominación de origen, checkpoints de la cadena logística,
    /// alertas de cadena de frío, y el hash IPFS con foto y certificados.
    /// </returns>
    /// <response code="200">Trazabilidad del lote devuelta correctamente.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpGet("{loteId:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponseDto<TrazabilidadPublicaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerTrazabilidad(int loteId)
    {
        // 1. Intentar servir desde caché SQLite (sin consultar PostgreSQL)
        var cached = await _cache.ObtenerAsync(loteId);
        if (cached is not null)
        {
            _logger.LogDebug("Trazabilidad lote {LoteId} servida desde caché", loteId);
            return Ok(ApiResponseDto<TrazabilidadPublicaDto>.Ok(cached));
        }

        // 2. Construir desde PostgreSQL
        var lote = await _loteRepo.ObtenerConCheckpointsAsync(loteId);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {loteId} no encontrado"));

        // Obtener datos del fabricante para la respuesta pública
        var fabricante = await _actorRepo.ObtenerPorWalletAsync(lote.FabricanteAddress);

        // Construir el DTO público de trazabilidad
        var dto = new TrazabilidadPublicaDto
        {
            LoteId               = lote.Id,
            TipoQueso            = lote.TipoQueso,
            DenominacionOrigen   = lote.DenominacionOrigen,
            FabricanteNombre     = fabricante?.Nombre    ?? lote.FabricanteAddress,
            FabricanteUbicacion  = fabricante?.Ubicacion ?? string.Empty,
            FechaElaboracion     = lote.FechaElaboracion,
            FechaInicioMaduracion = lote.FechaInicioMaduracion,
            FechaCaducidad       = lote.FechaCaducidad,
            NumUnidades          = lote.NumUnidades,
            CantidadGramos       = lote.CantidadGramos,
            TemperaturaMinRequerida = lote.TemperaturaMinRequerida,
            TemperaturaMaxRequerida = lote.TemperaturaMaxRequerida,
            HumedadMinRequerida  = lote.HumedadMinRequerida,
            HumedadMaxRequerida  = lote.HumedadMaxRequerida,
            IpfsMetadataHash     = lote.IpfsMetadataHash,
            EstadoActual         = lote.Status.ToString(),
            TienAlertaCadenaFrio = lote.Checkpoints.Any(c => c.AlertaCadenaFrio),
            UnidadesVendidas     = lote.UnidadesVendidas,
            Checkpoints          = lote.Checkpoints.Select(c => new CheckpointPublicoDto
            {
                TipoCheckpoint  = c.TipoCheckpoint,
                Timestamp       = c.Timestamp,
                Latitud         = c.Latitud,
                Longitud        = c.Longitud,
                UbicacionNombre = c.UbicacionNombre,
                Temperatura     = c.Temperatura,
                Humedad         = c.Humedad,
                AlertaCadenaFrio = c.AlertaCadenaFrio,
                ActorNombre     = c.ActorNombre,
                TipoActor       = DeterminarTipoActor(c.TipoCheckpoint)
            }).ToList()
        };

        // 3. Guardar en caché SQLite para próximas peticiones
        await _cache.GuardarAsync(dto);

        _logger.LogInformation(
            "Trazabilidad lote {LoteId} construida desde PostgreSQL ({NumCheckpoints} checkpoints)",
            loteId, dto.Checkpoints.Count);

        return Ok(ApiResponseDto<TrazabilidadPublicaDto>.Ok(dto));
    }

    // ── POST /api/v1/trazabilidad/{loteId}/vender ────────────────────────────

    /// <summary>
    /// Registra la compra de unidades de un lote vía Stripe Checkout.
    /// Se llama desde el frontend cuando Stripe redirige al successUrl.
    /// Decrementa el stock disponible e invalida la caché del lote.
    /// </summary>
    /// <param name="loteId">ID del lote.</param>
    /// <param name="cantidad">Número de unidades compradas.</param>
    /// <response code="200">Compra registrada. Devuelve unidades disponibles restantes.</response>
    /// <response code="400">Stock insuficiente o cantidad inválida.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpPost("{loteId:int}/vender")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarVenta(int loteId, [FromBody] RegistrarVentaDto dto)
    {
        if (dto.Cantidad <= 0)
            return BadRequest(ApiResponseDto.Fail("La cantidad debe ser mayor que cero."));

        var disponibles = await _loteRepo.VenderUnidadesAsync(loteId, dto.Cantidad);

        if (disponibles < 0)
        {
            _logger.LogWarning("Stock insuficiente para lote {LoteId} — solicitado: {Cantidad}", loteId, dto.Cantidad);
            return BadRequest(ApiResponseDto.Fail("No hay suficientes unidades disponibles."));
        }

        // Invalidar caché para que la próxima petición refleje el stock actualizado
        await _cache.InvalidarAsync(loteId);

        _logger.LogInformation(
            "Venta registrada — lote {LoteId}: {Cantidad} uds. Disponibles restantes: {Disponibles}",
            loteId, dto.Cantidad, disponibles);

        return Ok(ApiResponseDto<object>.Ok(
            new { disponibles, vendidas = dto.Cantidad },
            $"Compra registrada. Quedan {disponibles} unidades disponibles."));
    }

    // ── Helpers privados ──────────────────────────────────────────────────────

    /// <summary>
    /// Determina el tipo de actor a partir del tipo de checkpoint.
    /// Permite mostrar un label descriptivo al consumidor sin exponer las wallets.
    /// </summary>
    private static string DeterminarTipoActor(string tipoCheckpoint) =>
        tipoCheckpoint switch
        {
            "Fabricacion"    => "Fabricante",
            "SalidaFabrica"  => "Fabricante",
            "LlegadaHub"     => "Hub Logístico",
            "SalidaHub"      => "Hub Logístico",
            "LlegadaComercio" => "Comercio Detallista",
            "EnVenta"        => "Comercio Detallista",
            _                => "Sistema"
        };
}
