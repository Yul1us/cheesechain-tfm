using System.Data;
using System.Text;            // StringBuilder para WHERE dinámico
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Server.Models;
using Dapper;

namespace CheeseChain.Server.Data.PostgreSQL;

/// <summary>
/// Implementación del repositorio de auditoría usando Dapper + PostgreSQL.
/// Diseñado para ser llamado de forma asíncrona después de cada request HTTP.
/// Usa una conexión propia (no la Scoped de DI) para evitar conflictos
/// con el ciclo de vida del request ya finalizado cuando se escribe el log.
/// </summary>
public class AuditRepository : IAuditRepository
{
    private readonly IDbConnection _db;
    private readonly ILogger<AuditRepository> _logger;

    /// <summary>Constructor: recibe la conexión PostgreSQL inyectada por DI.</summary>
    public AuditRepository(IDbConnection db, ILogger<AuditRepository> logger)
    {
        _db     = db;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task RegistrarAsync(AuditLog log)
    {
        const string sql = """
            INSERT INTO audit_logs (
                timestamp_utc,
                metodo_http,
                ruta,
                query_string,
                content_type,
                ip_origen,
                actor_wallet,
                user_agent,
                request_body,
                request_body_bytes,
                respuesta_status,
                respuesta_body,
                respuesta_bytes,
                duracion_ms,
                tiene_error,
                mensaje_error
            ) VALUES (
                @TimestampUtc,
                @MetodoHttp,
                @Ruta,
                @QueryString,
                @ContentType,
                @IpOrigen,
                @ActorWallet,
                @UserAgent,
                @RequestBody,
                @RequestBodyBytes,
                @RespuestaStatus,
                @RespuestaBody,
                @RespuestaBytes,
                @DuracionMs,
                @TieneError,
                @MensajeError
            )
            """;

        try
        {
            await _db.ExecuteAsync(sql, log);
        }
        catch (Exception ex)
        {
            // Si falla el log de auditoría no debe derribar la aplicación.
            // Se registra en el logger del sistema operativo pero no se propaga.
            _logger.LogError(ex,
                "Error al guardar log de auditoría para {Metodo} {Ruta}",
                log.MetodoHttp, log.Ruta);
        }
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<AuditLog> Items, long Total)> ConsultarAsync(AuditFiltroDto filtro)
    {
        // Construir la cláusula WHERE dinámicamente según los filtros activos
        var where  = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();

        if (filtro.Desde.HasValue)
        {
            where.Append(" AND timestamp_utc >= @Desde");
            p.Add("Desde", filtro.Desde.Value);
        }
        if (filtro.Hasta.HasValue)
        {
            where.Append(" AND timestamp_utc <= @Hasta");
            p.Add("Hasta", filtro.Hasta.Value);
        }
        if (!string.IsNullOrWhiteSpace(filtro.MetodoHttp))
        {
            where.Append(" AND UPPER(metodo_http) = UPPER(@MetodoHttp)");
            p.Add("MetodoHttp", filtro.MetodoHttp);
        }
        if (!string.IsNullOrWhiteSpace(filtro.RutaContiene))
        {
            where.Append(" AND ruta ILIKE @RutaContiene");
            p.Add("RutaContiene", $"%{filtro.RutaContiene}%");
        }
        if (filtro.Status.HasValue)
        {
            where.Append(" AND respuesta_status = @Status");
            p.Add("Status", filtro.Status.Value);
        }
        if (filtro.SoloErrores == true)
        {
            where.Append(" AND (tiene_error = TRUE OR respuesta_status >= 400)");
        }
        if (!string.IsNullOrWhiteSpace(filtro.Wallet))
        {
            where.Append(" AND LOWER(actor_wallet) = LOWER(@Wallet)");
            p.Add("Wallet", filtro.Wallet);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Ip))
        {
            where.Append(" AND ip_origen = @Ip");
            p.Add("Ip", filtro.Ip);
        }

        // Tamaño de página: mínimo 1, máximo 200
        var pagina  = Math.Max(1, filtro.Pagina);
        var tamano  = Math.Clamp(filtro.TamanoPagina, 1, 200);
        var offset  = (pagina - 1) * tamano;

        p.Add("Limit",  tamano);
        p.Add("Offset", offset);

        var selectSql = $"""
            SELECT
                id                  AS Id,
                timestamp_utc       AS TimestampUtc,
                metodo_http         AS MetodoHttp,
                ruta                AS Ruta,
                query_string        AS QueryString,
                content_type        AS ContentType,
                ip_origen           AS IpOrigen,
                actor_wallet        AS ActorWallet,
                user_agent          AS UserAgent,
                request_body        AS RequestBody,
                request_body_bytes  AS RequestBodyBytes,
                respuesta_status    AS RespuestaStatus,
                respuesta_body      AS RespuestaBody,
                respuesta_bytes     AS RespuestaBytes,
                duracion_ms         AS DuracionMs,
                tiene_error         AS TieneError,
                mensaje_error       AS MensajeError
            FROM audit_logs
            {where}
            ORDER BY timestamp_utc DESC
            LIMIT @Limit OFFSET @Offset
            """;

        var countSql = $"SELECT COUNT(*) FROM audit_logs {where}";

        using var multi = await _db.QueryMultipleAsync(
            $"{selectSql}; {countSql}", p);

        var items = await multi.ReadAsync<AuditLog>();
        var total = await multi.ReadFirstAsync<long>();

        return (items, total);
    }

    /// <inheritdoc/>
    public async Task<AuditLog?> ObtenerPorIdAsync(long id)
    {
        const string sql = """
            SELECT
                id                  AS Id,
                timestamp_utc       AS TimestampUtc,
                metodo_http         AS MetodoHttp,
                ruta                AS Ruta,
                query_string        AS QueryString,
                content_type        AS ContentType,
                ip_origen           AS IpOrigen,
                actor_wallet        AS ActorWallet,
                user_agent          AS UserAgent,
                request_body        AS RequestBody,
                request_body_bytes  AS RequestBodyBytes,
                respuesta_status    AS RespuestaStatus,
                respuesta_body      AS RespuestaBody,
                respuesta_bytes     AS RespuestaBytes,
                duracion_ms         AS DuracionMs,
                tiene_error         AS TieneError,
                mensaje_error       AS MensajeError
            FROM audit_logs
            WHERE id = @id
            """;

        return await _db.QueryFirstOrDefaultAsync<AuditLog>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<AuditEstadisticasDto> ObtenerEstadisticasAsync(DateTime desde, DateTime hasta)
    {
        const string sql = """
            SELECT
                COUNT(*)                                AS total_requests,
                COUNT(*) FILTER (WHERE tiene_error OR respuesta_status >= 400)
                                                        AS total_errores,
                AVG(duracion_ms)                        AS duracion_promedio_ms,
                MAX(duracion_ms)                        AS duracion_max_ms
            FROM audit_logs
            WHERE timestamp_utc BETWEEN @desde AND @hasta;

            SELECT metodo_http AS metodo, COUNT(*) AS cantidad
            FROM audit_logs
            WHERE timestamp_utc BETWEEN @desde AND @hasta
            GROUP BY metodo_http
            ORDER BY cantidad DESC;

            SELECT respuesta_status AS status, COUNT(*) AS cantidad
            FROM audit_logs
            WHERE timestamp_utc BETWEEN @desde AND @hasta
            GROUP BY respuesta_status
            ORDER BY cantidad DESC;

            SELECT ruta, metodo_http AS metodo, COUNT(*) AS llamadas
            FROM audit_logs
            WHERE timestamp_utc BETWEEN @desde AND @hasta
            GROUP BY ruta, metodo_http
            ORDER BY llamadas DESC
            LIMIT 10;

            SELECT ruta, metodo_http AS metodo, AVG(duracion_ms) AS promedio_ms
            FROM audit_logs
            WHERE timestamp_utc BETWEEN @desde AND @hasta
            GROUP BY ruta, metodo_http
            HAVING COUNT(*) >= 3
            ORDER BY promedio_ms DESC
            LIMIT 5;
            """;

        using var multi = await _db.QueryMultipleAsync(sql, new { desde, hasta });

        // Totales generales
        var totales = await multi.ReadFirstAsync<dynamic>();

        // Por método HTTP
        var porMetodo = (await multi.ReadAsync<dynamic>())
            .ToDictionary(
                (dynamic r) => (string)r.metodo,
                (dynamic r) => (long)r.cantidad);

        // Por status code
        var porStatus = (await multi.ReadAsync<dynamic>())
            .ToDictionary(
                (dynamic r) => (int)r.status,
                (dynamic r) => (long)r.cantidad);

        // Endpoints más usados
        var masUsados = (await multi.ReadAsync<dynamic>())
            .Select(r => new EndpointPopularDto
            {
                Ruta     = (string)r.ruta,
                Metodo   = (string)r.metodo,
                Llamadas = (long)r.llamadas
            }).ToList();

        // Endpoints más lentos
        var masLentos = (await multi.ReadAsync<dynamic>())
            .Select(r => new EndpointLentoDto
            {
                Ruta       = (string)r.ruta,
                Metodo     = (string)r.metodo,
                PromedioMs = (double)r.promedio_ms
            }).ToList();

        return new AuditEstadisticasDto
        {
            TotalRequests        = (long)totales.total_requests,
            TotalErrores         = (long)totales.total_errores,
            DuracionPromedioMs   = (double)(totales.duracion_promedio_ms ?? 0),
            DuracionMaxMs        = (int)(totales.duracion_max_ms ?? 0),
            PorMetodo            = porMetodo,
            PorStatus            = porStatus,
            EndpointsMasUsados   = masUsados,
            EndpointsMasLentos   = masLentos
        };
    }

    /// <inheritdoc/>
    public async Task<int> PurgarAnterioresAAsync(DateTime fecha)
    {
        const string sql = "DELETE FROM audit_logs WHERE timestamp_utc < @fecha";
        var eliminados = await _db.ExecuteAsync(sql, new { fecha });
        _logger.LogInformation(
            "Purga de audit_logs: {Count} registros anteriores a {Fecha} eliminados",
            eliminados, fecha);
        return eliminados;
    }
}
