namespace CheeseChain.Server.Models;

/// <summary>
/// Registro de auditoría de un request HTTP a la API de CheeseChain.
/// Cada entrada captura exactamente qué llegó (método, ruta, JSON del body),
/// qué respondió la API (status, JSON de respuesta) y cuánto tardó.
/// Persistido en la tabla <c>audit_logs</c> de PostgreSQL.
/// </summary>
public class AuditLog
{
    /// <summary>ID autoincremental de la entrada de auditoría.</summary>
    public long Id { get; set; }

    // ── Identificación del request ────────────────────────────────────────────

    /// <summary>Marca de tiempo UTC en que llegó el request.</summary>
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Método HTTP: GET, POST, PATCH, DELETE, etc.</summary>
    public string MetodoHttp { get; set; } = string.Empty;

    /// <summary>Ruta del endpoint llamado (ej: /api/v1/lotes).</summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>Query string del request (ej: ?page=1&amp;size=20).</summary>
    public string QueryString { get; set; } = string.Empty;

    /// <summary>Content-Type del request (ej: application/json).</summary>
    public string ContentType { get; set; } = string.Empty;

    // ── Origen del request ────────────────────────────────────────────────────

    /// <summary>IP del cliente que realizó el request.</summary>
    public string IpOrigen { get; set; } = string.Empty;

    /// <summary>
    /// Dirección wallet del actor autenticado (del header X-Wallet-Address).
    /// Vacío si el endpoint es público (ej: /trazabilidad/{id}).
    /// </summary>
    public string ActorWallet { get; set; } = string.Empty;

    /// <summary>User-Agent del cliente HTTP (navegador, Postman, curl, etc.).</summary>
    public string UserAgent { get; set; } = string.Empty;

    // ── Cuerpo del request ────────────────────────────────────────────────────

    /// <summary>
    /// Cuerpo JSON del request, truncado a 8 KB.
    /// Permite ver exactamente qué datos llegaron al endpoint.
    /// </summary>
    public string RequestBody { get; set; } = string.Empty;

    /// <summary>Tamaño real del cuerpo del request en bytes (antes de truncar).</summary>
    public int RequestBodyBytes { get; set; }

    // ── Respuesta de la API ───────────────────────────────────────────────────

    /// <summary>Código de estado HTTP de la respuesta (200, 201, 400, 500...).</summary>
    public int RespuestaStatus { get; set; }

    /// <summary>
    /// Cuerpo JSON de la respuesta, truncado a 8 KB.
    /// Permite ver exactamente qué devolvió la API.
    /// </summary>
    public string RespuestaBody { get; set; } = string.Empty;

    /// <summary>Tamaño real del cuerpo de la respuesta en bytes.</summary>
    public int RespuestaBytes { get; set; }

    // ── Métricas ──────────────────────────────────────────────────────────────

    /// <summary>Duración total del request en milisegundos.</summary>
    public int DuracionMs { get; set; }

    // ── Errores ───────────────────────────────────────────────────────────────

    /// <summary>Indica si el request resultó en una excepción no controlada.</summary>
    public bool TieneError { get; set; }

    /// <summary>Mensaje del error o excepción (si aplica).</summary>
    public string MensajeError { get; set; } = string.Empty;
}

/// <summary>
/// Filtros para consultar el log de auditoría en el AuditController.
/// Todos los campos son opcionales — solo se aplican los que se proporcionen.
/// </summary>
public class AuditFiltroDto
{
    /// <summary>Filtrar desde esta fecha (UTC).</summary>
    public DateTime? Desde { get; set; }

    /// <summary>Filtrar hasta esta fecha (UTC).</summary>
    public DateTime? Hasta { get; set; }

    /// <summary>Filtrar por método HTTP exacto (GET, POST...).</summary>
    public string? MetodoHttp { get; set; }

    /// <summary>Filtrar rutas que contengan este texto (búsqueda parcial).</summary>
    public string? RutaContiene { get; set; }

    /// <summary>Filtrar por código de estado HTTP exacto (200, 400...).</summary>
    public int? Status { get; set; }

    /// <summary>Mostrar solo requests con errores (status >= 400 o excepción).</summary>
    public bool? SoloErrores { get; set; }

    /// <summary>Filtrar por wallet exacta del actor.</summary>
    public string? Wallet { get; set; }

    /// <summary>Filtrar por IP de origen.</summary>
    public string? Ip { get; set; }

    /// <summary>Número de página (base 1). Por defecto: 1.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Registros por página. Máximo 200. Por defecto: 50.</summary>
    public int TamanoPagina { get; set; } = 50;
}

/// <summary>
/// Estadísticas agregadas del log de auditoría para un período de tiempo.
/// </summary>
public class AuditEstadisticasDto
{
    /// <summary>Total de requests en el período.</summary>
    public long TotalRequests { get; set; }

    /// <summary>Total de requests con errores (status >= 400).</summary>
    public long TotalErrores { get; set; }

    /// <summary>Duración promedio de los requests en milisegundos.</summary>
    public double DuracionPromedioMs { get; set; }

    /// <summary>Duración máxima registrada en milisegundos.</summary>
    public int DuracionMaxMs { get; set; }

    /// <summary>Distribución de requests por método HTTP.</summary>
    public Dictionary<string, long> PorMetodo { get; set; } = new();

    /// <summary>Distribución de requests por código de estado HTTP.</summary>
    public Dictionary<int, long> PorStatus { get; set; } = new();

    /// <summary>Los 10 endpoints más llamados (ruta → cantidad).</summary>
    public List<EndpointPopularDto> EndpointsMasUsados { get; set; } = new();

    /// <summary>Los 5 endpoints más lentos en promedio (ruta → ms).</summary>
    public List<EndpointLentoDto> EndpointsMasLentos { get; set; } = new();
}

/// <summary>Endpoint con su conteo de llamadas.</summary>
public class EndpointPopularDto
{
    /// <summary>Ruta del endpoint.</summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>Método HTTP.</summary>
    public string Metodo { get; set; } = string.Empty;

    /// <summary>Número de veces que fue llamado.</summary>
    public long Llamadas { get; set; }
}

/// <summary>Endpoint con su tiempo promedio de respuesta.</summary>
public class EndpointLentoDto
{
    /// <summary>Ruta del endpoint.</summary>
    public string Ruta { get; set; } = string.Empty;

    /// <summary>Método HTTP.</summary>
    public string Metodo { get; set; } = string.Empty;

    /// <summary>Duración promedio en milisegundos.</summary>
    public double PromedioMs { get; set; }
}
