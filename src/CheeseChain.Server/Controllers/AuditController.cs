using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Models;
using CheeseChain.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheeseChain.Server.Controllers;

/// <summary>
/// Panel de auditoría de la API CheeseChain.
/// Permite consultar, filtrar y analizar todos los requests que han llegado
/// a cualquier endpoint, incluyendo los bodies JSON de entrada y salida.
/// Solo accesible por el administrador del sistema.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[Authorize]
public class AuditController : ControllerBase
{
    private readonly IAuditRepository _auditRepo;
    private readonly ILogger<AuditController> _logger;

    /// <summary>Constructor: inyecta el repositorio de auditoría y el logger.</summary>
    public AuditController(IAuditRepository auditRepo, ILogger<AuditController> logger)
    {
        _auditRepo = auditRepo;
        _logger    = logger;
    }

    // ── GET /api/v1/audit ────────────────────────────────────────────────────

    /// <summary>
    /// Consulta el log de auditoría con filtros opcionales y paginación.
    /// Devuelve los registros del más reciente al más antiguo.
    /// Incluye el JSON completo del request y la respuesta para cada entrada.
    /// </summary>
    /// <param name="desde">Filtrar desde esta fecha UTC (ej: 2026-05-18T00:00:00).</param>
    /// <param name="hasta">Filtrar hasta esta fecha UTC.</param>
    /// <param name="metodo">Filtrar por método HTTP: GET, POST, PATCH, DELETE.</param>
    /// <param name="ruta">Filtrar rutas que contengan este texto (parcial, case-insensitive).</param>
    /// <param name="status">Filtrar por código de status HTTP exacto (200, 400, 500...).</param>
    /// <param name="soloErrores">Si es true, solo muestra requests con errores (status >= 400).</param>
    /// <param name="wallet">Filtrar por dirección wallet exacta del actor.</param>
    /// <param name="ip">Filtrar por IP de origen.</param>
    /// <param name="pagina">Página de resultados (base 1). Por defecto: 1.</param>
    /// <param name="tamano">Registros por página. Máximo 200. Por defecto: 50.</param>
    /// <returns>Lista paginada de registros de auditoría con totales.</returns>
    /// <response code="200">Registros de auditoría devueltos correctamente.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] string?   metodo,
        [FromQuery] string?   ruta,
        [FromQuery] int?      status,
        [FromQuery] bool?     soloErrores,
        [FromQuery] string?   wallet,
        [FromQuery] string?   ip,
        [FromQuery] int       pagina = 1,
        [FromQuery] int       tamano = 50)
    {
        var filtro = new AuditFiltroDto
        {
            Desde          = desde,
            Hasta          = hasta,
            MetodoHttp     = metodo,
            RutaContiene   = ruta,
            Status         = status,
            SoloErrores    = soloErrores,
            Wallet         = wallet,
            Ip             = ip,
            Pagina         = pagina,
            TamanoPagina   = tamano
        };

        var (items, total) = await _auditRepo.ConsultarAsync(filtro);

        return Ok(ApiResponseDto<object>.Ok(new
        {
            total,
            pagina,
            tamano,
            paginas  = (int)Math.Ceiling((double)total / tamano),
            registros = items
        }));
    }

    // ── GET /api/v1/audit/{id} ────────────────────────────────────────────────

    /// <summary>
    /// Obtiene un registro de auditoría completo por su ID.
    /// Muestra el JSON exacto que llegó en el request y el JSON que respondió la API,
    /// junto con todos los metadatos (IP, wallet, duración, status).
    /// </summary>
    /// <param name="id">ID del registro de auditoría.</param>
    /// <returns>Registro de auditoría completo con bodies JSON sin truncar (hasta 8 KB).</returns>
    /// <response code="200">Registro encontrado.</response>
    /// <response code="404">Registro no encontrado.</response>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponseDto<AuditLog>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponseDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(long id)
    {
        var registro = await _auditRepo.ObtenerPorIdAsync(id);
        if (registro is null)
            return NotFound(ApiResponseDto.Fail($"Registro de auditoría #{id} no encontrado"));

        return Ok(ApiResponseDto<AuditLog>.Ok(registro));
    }

    // ── GET /api/v1/audit/estadisticas ────────────────────────────────────────

    /// <summary>
    /// Calcula estadísticas agregadas del tráfico de la API en un período de tiempo.
    /// Incluye: total de requests, tasa de errores, tiempos de respuesta,
    /// distribución por método HTTP y status, endpoints más usados y más lentos.
    /// </summary>
    /// <param name="desde">Inicio del período (UTC). Por defecto: últimas 24 horas.</param>
    /// <param name="hasta">Fin del período (UTC). Por defecto: ahora.</param>
    /// <returns>Estadísticas agregadas del período seleccionado.</returns>
    /// <response code="200">Estadísticas calculadas correctamente.</response>
    [HttpGet("estadisticas")]
    [ProducesResponseType(typeof(ApiResponseDto<AuditEstadisticasDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerEstadisticas(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta)
    {
        var desdeUtc = desde ?? DateTime.UtcNow.AddHours(-24);
        var hastaUtc = hasta ?? DateTime.UtcNow;

        var estadisticas = await _auditRepo.ObtenerEstadisticasAsync(desdeUtc, hastaUtc);
        return Ok(ApiResponseDto<AuditEstadisticasDto>.Ok(estadisticas,
            $"Estadísticas del período {desdeUtc:dd/MM/yyyy HH:mm} → {hastaUtc:dd/MM/yyyy HH:mm} UTC"));
    }

    // ── GET /api/v1/audit/errores/recientes ───────────────────────────────────

    /// <summary>
    /// Devuelve los últimos 20 requests con error (status >= 400 o excepción no controlada).
    /// Útil para monitoreo rápido de la salud de la API sin configurar alertas externas.
    /// </summary>
    /// <returns>Lista de los 20 errores más recientes con su contexto completo.</returns>
    /// <response code="200">Lista de errores recientes devuelta.</response>
    [HttpGet("errores/recientes")]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ErroresRecientes()
    {
        var filtro = new AuditFiltroDto
        {
            SoloErrores  = true,
            TamanoPagina = 20,
            Pagina       = 1
        };

        var (items, total) = await _auditRepo.ConsultarAsync(filtro);

        return Ok(ApiResponseDto<object>.Ok(new
        {
            total_errores = total,
            ultimos_20    = items
        }, "Últimos errores registrados"));
    }

    // ── DELETE /api/v1/audit/purgar ───────────────────────────────────────────

    /// <summary>
    /// Elimina logs de auditoría anteriores a la fecha indicada.
    /// Útil para controlar el crecimiento de la tabla y cumplir con políticas de retención.
    /// </summary>
    /// <param name="anteriorA">
    /// Fecha UTC límite. Se eliminarán todos los registros con timestamp anterior a esta fecha.
    /// Por defecto: logs de más de 30 días.
    /// </param>
    /// <returns>Número de registros eliminados.</returns>
    /// <response code="200">Purga completada.</response>
    [HttpDelete("purgar")]
    [ProducesResponseType(typeof(ApiResponseDto<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Purgar([FromQuery] DateTime? anteriorA)
    {
        var fechaLimite = anteriorA ?? DateTime.UtcNow.AddDays(-30);
        var eliminados  = await _auditRepo.PurgarAnterioresAAsync(fechaLimite);

        _logger.LogInformation(
            "Purga de audit_logs completada: {Count} registros eliminados (anteriores a {Fecha})",
            eliminados, fechaLimite);

        return Ok(ApiResponseDto<object>.Ok(
            new { eliminados, fecha_limite = fechaLimite },
            $"{eliminados} registros eliminados"));
    }
}
