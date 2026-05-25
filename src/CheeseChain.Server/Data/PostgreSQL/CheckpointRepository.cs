using System.Data;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Dapper;

namespace CheeseChain.Server.Data.PostgreSQL;

/// <summary>
/// Implementación del repositorio de checkpoints usando Dapper + PostgreSQL.
/// Los checkpoints son los eventos que registran el estado del lote
/// a lo largo de toda la cadena logística.
/// </summary>
public class CheckpointRepository : ICheckpointRepository
{
    private readonly IDbConnection _db;

    /// <summary>Constructor: recibe la conexión PostgreSQL inyectada por DI.</summary>
    public CheckpointRepository(IDbConnection db) => _db = db;

    /// <inheritdoc/>
    public async Task<IEnumerable<Checkpoint>> ObtenerPorLoteAsync(int loteId)
    {
        const string sql = """
            SELECT
                id                AS Id,
                lote_id           AS LoteId,
                actor_address     AS ActorAddress,
                actor_nombre      AS ActorNombre,
                tipo_checkpoint   AS TipoCheckpoint,
                timestamp_evento  AS Timestamp,
                latitud           AS Latitud,
                longitud          AS Longitud,
                ubicacion_nombre  AS UbicacionNombre,
                temperatura       AS Temperatura,
                humedad           AS Humedad,
                alerta_cadena_frio AS AlertaCadenaFrio,
                notas             AS Notas
            FROM checkpoints
            WHERE lote_id = @loteId
            ORDER BY timestamp_evento ASC
            """;

        return await _db.QueryAsync<Checkpoint>(sql, new { loteId });
    }

    /// <inheritdoc/>
    public async Task<Checkpoint?> ObtenerPorIdAsync(int id)
    {
        const string sql = """
            SELECT
                id                AS Id,
                lote_id           AS LoteId,
                actor_address     AS ActorAddress,
                actor_nombre      AS ActorNombre,
                tipo_checkpoint   AS TipoCheckpoint,
                timestamp_evento  AS Timestamp,
                latitud           AS Latitud,
                longitud          AS Longitud,
                ubicacion_nombre  AS UbicacionNombre,
                temperatura       AS Temperatura,
                humedad           AS Humedad,
                alerta_cadena_frio AS AlertaCadenaFrio,
                notas             AS Notas
            FROM checkpoints
            WHERE id = @id
            """;

        return await _db.QueryFirstOrDefaultAsync<Checkpoint>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Checkpoint>> ObtenerConAlertasAsync()
    {
        const string sql = """
            SELECT
                c.id                AS Id,
                c.lote_id           AS LoteId,
                c.actor_address     AS ActorAddress,
                c.actor_nombre      AS ActorNombre,
                c.tipo_checkpoint   AS TipoCheckpoint,
                c.timestamp_evento  AS Timestamp,
                c.latitud           AS Latitud,
                c.longitud          AS Longitud,
                c.ubicacion_nombre  AS UbicacionNombre,
                c.temperatura       AS Temperatura,
                c.humedad           AS Humedad,
                c.alerta_cadena_frio AS AlertaCadenaFrio,
                c.notas             AS Notas
            FROM checkpoints c
            WHERE c.alerta_cadena_frio = TRUE
            ORDER BY c.timestamp_evento DESC
            """;

        return await _db.QueryAsync<Checkpoint>(sql);
    }

    /// <inheritdoc/>
    public async Task<int> CrearAsync(
        CrearCheckpointDto dto,
        string actorAddress,
        string actorNombre,
        bool alertaCadenaFrio)
    {
        // Si el actor proporciona una fecha explícita, la respetamos.
        // Si no, usamos NOW() — comportamiento anterior.
        var timestampEvento = dto.FechaEvento?.ToUniversalTime() ?? DateTime.UtcNow;

        const string sql = """
            INSERT INTO checkpoints (
                lote_id,
                actor_address,
                actor_nombre,
                tipo_checkpoint,
                timestamp_evento,
                latitud,
                longitud,
                ubicacion_nombre,
                temperatura,
                humedad,
                alerta_cadena_frio,
                notas
            ) VALUES (
                @LoteId,
                @actorAddress,
                @actorNombre,
                @TipoCheckpoint,
                @timestampEvento,
                @Latitud,
                @Longitud,
                @UbicacionNombre,
                @Temperatura,
                @Humedad,
                @alertaCadenaFrio,
                @Notas
            )
            RETURNING id
            """;

        return await _db.ExecuteScalarAsync<int>(sql, new
        {
            dto.LoteId,
            actorAddress,
            actorNombre,
            dto.TipoCheckpoint,
            timestampEvento,
            dto.Latitud,
            dto.Longitud,
            dto.UbicacionNombre,
            dto.Temperatura,
            dto.Humedad,
            alertaCadenaFrio,
            dto.Notas
        });
    }
}
