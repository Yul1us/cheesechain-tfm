using System.Diagnostics;
using System.Text;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Models;

namespace CheeseChain.Server.Middleware;

/// <summary>
/// Middleware de auditoría de CheeseChain.
/// Intercepta TODOS los requests HTTP antes de que lleguen a los controllers
/// y TODAS las respuestas antes de ser enviadas al cliente.
/// <para>
/// Captura y persiste en PostgreSQL:
/// método HTTP, ruta, query string, IP, wallet del actor,
/// body JSON del request, status y body JSON de la respuesta, duración en ms.
/// </para>
/// <para>
/// Rutas excluidas (ruido sin valor de auditoría):
/// /openapi, /scalar, /favicon, /health.
/// </para>
/// <para>
/// Headers sensibles nunca se registran: Authorization, X-Api-Key.
/// Bodies grandes se truncan a <see cref="MaxBodyBytes"/> para no inflar la BD.
/// El log se escribe de forma asíncrona después de enviar la respuesta,
/// sin afectar el tiempo de respuesta al cliente.
/// </para>
/// </summary>
public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditMiddleware> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>Tamaño máximo de body capturado: 8 KB.</summary>
    private const int MaxBodyBytes = 8 * 1024;

    /// <summary>
    /// Prefijos de ruta que NO se auditan (ruido sin valor de negocio).
    /// </summary>
    private static readonly string[] RutasExcluidas =
    [
        "/openapi",
        "/scalar",
        "/favicon",
        "/_framework",
        "/_blazor"
    ];

    /// <summary>
    /// Constructor: recibe el siguiente delegado y el factory de scopes DI.
    /// Se usa <see cref="IServiceScopeFactory"/> porque el middleware tiene vida Singleton
    /// pero <see cref="IAuditRepository"/> es Scoped.
    /// </summary>
    public AuditMiddleware(
        RequestDelegate next,
        ILogger<AuditMiddleware> logger,
        IServiceScopeFactory scopeFactory)
    {
        _next         = next;
        _logger       = logger;
        _scopeFactory = scopeFactory;
    }

    /// <summary>
    /// Punto de entrada del middleware en el pipeline HTTP.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        // Saltar rutas de infraestructura que no aportan valor de auditoría
        if (EsRutaExcluida(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var cronometro = Stopwatch.StartNew();
        var log        = new AuditLog
        {
            TimestampUtc = DateTime.UtcNow,
            MetodoHttp   = context.Request.Method,
            Ruta         = context.Request.Path.Value ?? string.Empty,
            QueryString  = context.Request.QueryString.Value ?? string.Empty,
            ContentType  = context.Request.ContentType ?? string.Empty,
            IpOrigen     = ObtenerIp(context),
            ActorWallet  = context.Request.Headers["X-Wallet-Address"].FirstOrDefault() ?? string.Empty,
            UserAgent    = context.Request.Headers["User-Agent"].FirstOrDefault() ?? string.Empty
        };

        // ── 1. Capturar el BODY DEL REQUEST ──────────────────────────────────
        // El stream del body es de solo lectura por defecto.
        // EnableBuffering() lo hace rebobinar para que el controller también lo lea.
        context.Request.EnableBuffering();
        log.RequestBody      = await LeerBodyAsync(context.Request.Body, log.MetodoHttp);
        log.RequestBodyBytes = (int)(context.Request.Body.Length);

        // Rebobinar para que el controller reciba el body completo
        context.Request.Body.Position = 0;

        // ── 2. Interceptar el STREAM DE RESPUESTA ────────────────────────────
        // Sustituimos el stream original por uno de memoria para poder leer
        // la respuesta antes de que llegue al cliente.
        var streamOriginal   = context.Response.Body;
        using var streamCaptura = new MemoryStream();
        context.Response.Body = streamCaptura;

        try
        {
            // ── 3. Ejecutar el resto del pipeline (controllers) ───────────────
            await _next(context);
        }
        catch (Exception ex)
        {
            // Capturar excepciones no controladas para registrarlas en el log
            log.TieneError    = true;
            log.MensajeError  = $"{ex.GetType().Name}: {ex.Message}";
            _logger.LogError(ex,
                "Excepción no controlada en {Metodo} {Ruta}", log.MetodoHttp, log.Ruta);
            throw;   // Propagar para que el manejador de errores de ASP.NET actúe
        }
        finally
        {
            cronometro.Stop();

            // ── 4. Capturar la RESPUESTA ─────────────────────────────────────
            log.RespuestaStatus = context.Response.StatusCode;
            log.DuracionMs      = (int)cronometro.ElapsedMilliseconds;

            // Leer el body de la respuesta desde el stream de captura
            streamCaptura.Position = 0;
            log.RespuestaBody      = await LeerStreamAsync(streamCaptura);
            log.RespuestaBytes     = (int)streamCaptura.Length;

            // ── 5. Copiar la respuesta al stream original del cliente ─────────
            streamCaptura.Position = 0;
            await streamCaptura.CopyToAsync(streamOriginal);
            context.Response.Body = streamOriginal;

            // ── 6. Persistir el log de forma asíncrona ───────────────────────
            // Se ejecuta en un scope nuevo para no depender del contexto del request.
            // Fire-and-forget controlado: los errores se registran pero no se propagan.
            _ = GuardarLogAsync(log);
        }
    }

    // ── Métodos privados ──────────────────────────────────────────────────────

    /// <summary>
    /// Guarda el log en PostgreSQL usando un scope DI nuevo.
    /// Se ejecuta como fire-and-forget para no bloquear la respuesta al cliente.
    /// </summary>
    private async Task GuardarLogAsync(AuditLog log)
    {
        try
        {
            // Crear un scope nuevo porque el del request ya se destruyó
            await using var scope     = _scopeFactory.CreateAsyncScope();
            var             auditRepo = scope.ServiceProvider.GetRequiredService<IAuditRepository>();
            await auditRepo.RegistrarAsync(log);

            // Log de consola con nivel apropiado según el status de respuesta
            var nivel = log.RespuestaStatus >= 500 ? LogLevel.Error
                      : log.RespuestaStatus >= 400 ? LogLevel.Warning
                      : LogLevel.Debug;

            _logger.Log(nivel,
                "AUDIT [{Status}] {Metodo} {Ruta} | {DuracionMs}ms | IP:{Ip} | Wallet:{Wallet}",
                log.RespuestaStatus, log.MetodoHttp, log.Ruta,
                log.DuracionMs, log.IpOrigen, log.ActorWallet);
        }
        catch (Exception ex)
        {
            // Nunca propagar un fallo del sistema de auditoría a la aplicación
            _logger.LogError(ex, "Error persistiendo log de auditoría para {Ruta}", log.Ruta);
        }
    }

    /// <summary>
    /// Lee el body de un request HTTP como string.
    /// Algunos métodos HTTP no tienen body (GET, DELETE) — los saltamos.
    /// </summary>
    private static async Task<string> LeerBodyAsync(Stream body, string metodo)
    {
        // GET y DELETE normalmente no tienen body
        if (metodo.Equals("GET", StringComparison.OrdinalIgnoreCase) ||
            metodo.Equals("DELETE", StringComparison.OrdinalIgnoreCase))
            return string.Empty;

        return await LeerStreamAsync(body);
    }

    /// <summary>
    /// Lee un stream como UTF-8 y lo trunca a <see cref="MaxBodyBytes"/> si es necesario.
    /// </summary>
    private static async Task<string> LeerStreamAsync(Stream stream)
    {
        if (stream is null || !stream.CanRead || stream.Length == 0)
            return string.Empty;

        stream.Position = 0;

        // Leer hasta MaxBodyBytes para no almacenar payloads enormes
        var buffer = new byte[Math.Min(stream.Length, MaxBodyBytes)];
        var leidos  = await stream.ReadAsync(buffer);

        var texto = Encoding.UTF8.GetString(buffer, 0, leidos);

        // Si el stream era más grande, indicarlo con un marcador
        if (stream.Length > MaxBodyBytes)
            texto += $"\n[... truncado — tamaño real: {stream.Length} bytes]";

        return texto;
    }

    /// <summary>Determina si la ruta está en la lista de exclusiones.</summary>
    private static bool EsRutaExcluida(PathString path)
    {
        var pathStr = path.Value ?? string.Empty;
        return RutasExcluidas.Any(prefijo =>
            pathStr.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Obtiene la IP real del cliente, considerando proxies inversos
    /// (header X-Forwarded-For) y conexiones directas.
    /// </summary>
    private static string ObtenerIp(HttpContext context)
    {
        // X-Forwarded-For: puede contener lista de IPs separadas por coma
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();

        return context.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
    }
}
