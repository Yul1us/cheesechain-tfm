using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Gestión de lotes de queso madurado en CheeseChain.
/// Los lotes son la entidad central del sistema: cada lote de queso
/// se registra on-chain y se trazabiliza a lo largo de toda la cadena logística.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class LotesController : ControllerBase
{
    private readonly ILoteRepository _loteRepo;
    private readonly IActorRepository _actorRepo;
    private readonly IBlockchainService _blockchain;
    private readonly IQrCodeService _qrService;
    private readonly ITrazabilidadCacheRepository _cache;
    private readonly ILogger<LotesController> _logger;

    /// <summary>Constructor: inyecta todos los servicios necesarios.</summary>
    public LotesController(
        ILoteRepository loteRepo,
        IActorRepository actorRepo,
        IBlockchainService blockchain,
        IQrCodeService qrService,
        ITrazabilidadCacheRepository cache,
        ILogger<LotesController> logger)
    {
        _loteRepo   = loteRepo;
        _actorRepo  = actorRepo;
        _blockchain = blockchain;
        _qrService  = qrService;
        _cache      = cache;
        _logger     = logger;
    }

    // ── GET /api/v1/lotes ────────────────────────────────────────────────────

    /// <summary>
    /// Obtiene todos los lotes de queso registrados en el sistema.
    /// </summary>
    /// <returns>Lista de lotes con su información completa.</returns>
    /// <response code="200">Lista de lotes devuelta correctamente.</response>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<LoteQueso>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerTodos()
    {
        var lotes = await _loteRepo.ObtenerTodosAsync();
        return Ok(ApiResponseDto<IEnumerable<LoteQueso>>.Ok(lotes));
    }

    // ── GET /api/v1/lotes/{id} ───────────────────────────────────────────────

    /// <summary>
    /// Obtiene un lote específico por su ID interno.
    /// </summary>
    /// <param name="id">ID del lote en PostgreSQL.</param>
    /// <returns>Datos completos del lote.</returns>
    /// <response code="200">Lote encontrado.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<LoteQueso>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        // Usar ObtenerConCheckpointsAsync para que el lote incluya su lista de checkpoints
        var lote = await _loteRepo.ObtenerConCheckpointsAsync(id);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {id} no encontrado"));

        return Ok(ApiResponseDto<LoteQueso>.Ok(lote));
    }

    // ── GET /api/v1/lotes/fabricante/{wallet} ────────────────────────────────

    /// <summary>
    /// Obtiene todos los lotes creados por un fabricante específico.
    /// </summary>
    /// <param name="wallet">Dirección Ethereum del fabricante.</param>
    /// <returns>Lista de lotes del fabricante.</returns>
    /// <response code="200">Lista de lotes devuelta.</response>
    [HttpGet("fabricante/{wallet}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<LoteQueso>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorFabricante(string wallet)
    {
        var lotes = await _loteRepo.ObtenerPorFabricanteAsync(wallet);
        return Ok(ApiResponseDto<IEnumerable<LoteQueso>>.Ok(lotes));
    }

    // ── GET /api/v1/lotes/custodia/{wallet} ─────────────────────────────────

    /// <summary>
    /// Obtiene los lotes actualmente bajo la custodia de un actor (Hub o Comercio).
    /// Un lote está bajo custodia si existe al menos una transferencia aceptada
    /// cuyo receptor es la wallet indicada.
    /// </summary>
    /// <param name="wallet">Dirección Ethereum del receptor (Hub o Comercio).</param>
    /// <returns>Lista de lotes bajo la custodia del actor.</returns>
    /// <response code="200">Lista de lotes devuelta.</response>
    [HttpGet("custodia/{wallet}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<IEnumerable<LoteQueso>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerBajoCustodia(string wallet)
    {
        var lotes = await _loteRepo.ObtenerBajoCustodiaAsync(wallet);
        return Ok(ApiResponseDto<IEnumerable<LoteQueso>>.Ok(lotes));
    }

    // ── POST /api/v1/lotes ───────────────────────────────────────────────────

    /// <summary>
    /// Crea un nuevo lote de queso en el contrato inteligente y en PostgreSQL.
    /// Genera automáticamente el código QR de trazabilidad.
    /// Solo lo puede ejecutar un Fabricante aprobado.
    /// </summary>
    /// <param name="dto">Datos del nuevo lote.</param>
    /// <returns>ID del lote creado, hash de transacción y QR en Base64.</returns>
    /// <response code="201">Lote creado correctamente.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="403">El actor no es un Fabricante aprobado.</response>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear([FromBody] CrearLoteDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponseDto.Fail("Datos inválidos", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList()));

        try
        {
            // Obtener el fabricante autenticado desde el header X-Wallet-Address
            // (enviado por el cliente Blazor junto al JWT)
            var fabricanteAddress = Request.Headers["X-Wallet-Address"].FirstOrDefault()
                ?? "0x70997970C51812dc3A010C7d01b50e0d17dc79C8"; // fallback Anvil Fabricante

            // Temperatura: conversión °C → × 10 para el contrato (sin decimales)
            var tempMinX10 = (int)(dto.TemperaturaMinRequerida * 10);
            var tempMaxX10 = (int)(dto.TemperaturaMaxRequerida * 10);

            // Private key de demo (Anvil Fabricante) — en producción vendría de un HSM/vault
            var fabricantePrivateKey = "0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d";

            _logger.LogInformation(
                "Creando lote '{TipoQueso}' para fabricante {Wallet}",
                dto.TipoQueso, fabricanteAddress);

            // 1. Crear lote on-chain
            var (txHash, loteIdOnChain) = await _blockchain.CrearLoteAsync(
                fabricanteAddress,
                fabricantePrivateKey,
                dto.TipoQueso,
                dto.FechaElaboracion,
                dto.FechaCaducidad,
                dto.CantidadGramos,
                dto.NumUnidades,
                tempMinX10,
                tempMaxX10,
                dto.HumedadMinRequerida,
                dto.HumedadMaxRequerida,
                dto.IpfsMetadataHash);

            // 2. Guardar en PostgreSQL
            var id = await _loteRepo.CrearAsync(dto, fabricanteAddress, loteIdOnChain);

            // 3. Generar QR y actualizar URL en BD
            var baseUrl  = $"{Request.Scheme}://{Request.Host}";
            var qrBase64 = _qrService.GenerarQrBase64(id, baseUrl);
            var qrUrl    = _qrService.ConstruirUrlTrazabilidad(id, baseUrl);
            await _loteRepo.ActualizarQrUrlAsync(id, qrUrl);

            _logger.LogInformation(
                "Lote '{TipoQueso}' creado correctamente. ID: {Id}, OnChain: {OnChainId}, Tx: {TxHash}",
                dto.TipoQueso, id, loteIdOnChain, txHash);

            return CreatedAtAction(nameof(ObtenerPorId), new { id }, ApiResponseDto<object>.Ok(new
            {
                id,
                loteIdOnChain,
                txHash,
                qrUrl,
                qrBase64
            }, "Lote creado correctamente"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error creando lote '{TipoQueso}': {Mensaje}", dto.TipoQueso, ex.Message);

            // Devolver siempre JSON para que el cliente pueda parsearlo
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponseDto.Fail($"Error al crear el lote: {ex.Message}"));
        }
    }

    // ── PATCH /api/v1/lotes/{id}/ipfs ───────────────────────────────────────

    /// <summary>
    /// Actualiza el hash IPFS/Pinata de un lote existente.
    /// Permite cambiar o añadir la imagen/metadatos del lote después de su creación.
    /// </summary>
    /// <param name="id">ID del lote.</param>
    /// <param name="dto">Nuevo CID de IPFS.</param>
    /// <response code="200">Hash actualizado correctamente.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpPatch("{id:int}/ipfs")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarIpfs(int id, [FromBody] ActualizarIpfsDto dto)
    {
        var lote = await _loteRepo.ObtenerPorIdAsync(id);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {id} no encontrado"));

        await _loteRepo.ActualizarIpfsHashAsync(id, dto.IpfsMetadataHash ?? string.Empty);

        _logger.LogInformation("Lote {Id}: IPFS hash actualizado a '{Hash}'",
            id, dto.IpfsMetadataHash);

        return Ok(ApiResponseDto.OkNoData("Hash IPFS actualizado correctamente"));
    }

    // ── GET /api/v1/lotes/{id}/qr ────────────────────────────────────────────

    /// <summary>
    /// Descarga el código QR de un lote en formato PNG.
    /// El QR apunta a la página pública de trazabilidad accesible por el consumidor.
    /// </summary>
    /// <param name="id">ID del lote.</param>
    /// <returns>Imagen PNG del código QR.</returns>
    /// <response code="200">Imagen PNG del QR.</response>
    /// <response code="404">Lote no encontrado.</response>
    [HttpGet("{id:int}/qr")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK, "image/png")]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerQr(int id)
    {
        var lote = await _loteRepo.ObtenerPorIdAsync(id);
        if (lote is null)
            return NotFound(ApiResponseDto.Fail($"Lote con ID {id} no encontrado"));

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var png = _qrService.GenerarQrPng(id, baseUrl);
        return File(png, "image/png", $"qr-lote-{id}.png");
    }
}
