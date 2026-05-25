using CheeseChain.Server.Models;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de auditoría para persistir y consultar los logs de requests HTTP.
/// Los logs se guardan en la tabla <c>audit_logs</c> de PostgreSQL.
/// </summary>
public interface IAuditRepository
{
    /// <summary>
    /// Persiste un nuevo registro de auditoría en la base de datos.
    /// Se llama de forma asíncrona desde el AuditMiddleware
    /// después de que la respuesta ya fue enviada al cliente.
    /// </summary>
    Task RegistrarAsync(AuditLog log);

    /// <summary>
    /// Consulta los logs de auditoría con filtros opcionales.
    /// Devuelve una página de resultados ordenados del más reciente al más antiguo.
    /// </summary>
    Task<(IEnumerable<AuditLog> Items, long Total)> ConsultarAsync(AuditFiltroDto filtro);

    /// <summary>
    /// Obtiene un registro de auditoría específico por su ID.
    /// Útil para ver el JSON completo de un request/response concreto.
    /// </summary>
    Task<AuditLog?> ObtenerPorIdAsync(long id);

    /// <summary>
    /// Calcula estadísticas agregadas sobre el tráfico de la API
    /// en el período de tiempo indicado.
    /// </summary>
    Task<AuditEstadisticasDto> ObtenerEstadisticasAsync(DateTime desde, DateTime hasta);

    /// <summary>
    /// Elimina logs anteriores a la fecha indicada para controlar el crecimiento de la tabla.
    /// Se recomienda ejecutar periódicamente (ej: logs con más de 30 días).
    /// </summary>
    /// <returns>Número de registros eliminados.</returns>
    Task<int> PurgarAnterioresAAsync(DateTime fecha);
}
