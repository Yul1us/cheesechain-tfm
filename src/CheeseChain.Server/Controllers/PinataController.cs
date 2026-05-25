using CheeseChain.Server.Services;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Endpoint para subir archivos a IPFS via Pinata desde el frontend.
/// El JWT del actor autenticado es obligatorio — nunca se expone la API Key de Pinata al cliente.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class PinataController : ControllerBase
{
    private readonly IPinataService _pinata;
    private readonly ILogger<PinataController> _logger;

    /// <summary>Constructor.</summary>
    public PinataController(IPinataService pinata, ILogger<PinataController> logger)
    {
        _pinata = pinata;
        _logger = logger;
    }

    // ── POST /api/v1/pinata/upload ───────────────────────────────────────────

    /// <summary>
    /// Recibe un archivo de imagen (multipart/form-data), lo sube a Pinata/IPFS
    /// y devuelve el CID resultante para asignarlo al lote.
    /// Tamaño máximo: 10 MB.
    /// </summary>
    /// <returns>CID del archivo en IPFS.</returns>
    /// <response code="200">Archivo subido. Devuelve el CID.</response>
    /// <response code="400">No se envió ningún archivo o el tipo no es imagen.</response>
    /// <response code="502">Error al comunicarse con Pinata.</response>
    [HttpPost("upload")]
    [RequestSizeLimit(10 * 1024 * 1024)]   // 10 MB
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Upload(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponseDto.Fail("No se recibió ningún archivo."));

        // Validar que sea imagen
        var allowed = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
        if (!allowed.Contains(file.ContentType.ToLowerInvariant()))
            return BadRequest(ApiResponseDto.Fail(
                $"Tipo de archivo no permitido: {file.ContentType}. Solo se aceptan JPG, PNG, WEBP o GIF."));

        try
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var bytes = ms.ToArray();

            var cid = await _pinata.SubirArchivoAsync(
                bytes,
                file.FileName,
                new Dictionary<string, string>
                {
                    ["source"]    = "CheeseChain",
                    ["uploadedBy"] = User.Identity?.Name ?? "unknown"
                });

            _logger.LogInformation(
                "Imagen '{FileName}' subida a Pinata. CID: {Cid}", file.FileName, cid);

            return Ok(ApiResponseDto<object>.Ok(new { cid }, "Imagen subida correctamente a IPFS."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subiendo imagen a Pinata: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status502BadGateway,
                ApiResponseDto.Fail($"Error al subir a Pinata: {ex.Message}"));
        }
    }
}
