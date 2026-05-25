using System.Data;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Dapper;

namespace CheeseChain.Server.Data.PostgreSQL;

/// <summary>
/// Implementación del repositorio de lotes de queso usando Dapper + PostgreSQL.
/// Gestiona tanto la información on-chain (sincronizada) como la off-chain (IPFS, QR).
/// </summary>
public class LoteRepository : ILoteRepository
{
    private readonly IDbConnection _db;

    /// <summary>Constructor: recibe la conexión PostgreSQL inyectada por DI.</summary>
    public LoteRepository(IDbConnection db) => _db = db;

    /// <inheritdoc/>
    public async Task<IEnumerable<LoteQueso>> ObtenerTodosAsync()
    {
        const string sql = """
            SELECT
                id                       AS Id,
                fabricante_address       AS FabricanteAddress,
                tipo_queso               AS TipoQueso,
                denominacion_origen      AS DenominacionOrigen,
                fecha_elaboracion        AS FechaElaboracion,
                fecha_inicio_maduracion  AS FechaInicioMaduracion,
                fecha_caducidad          AS FechaCaducidad,
                cantidad_gramos          AS CantidadGramos,
                num_unidades             AS NumUnidades,
                temp_min_requerida       AS TemperaturaMinRequerida,
                temp_max_requerida       AS TemperaturaMaxRequerida,
                humedad_min_requerida    AS HumedadMinRequerida,
                humedad_max_requerida    AS HumedadMaxRequerida,
                ipfs_metadata_hash       AS IpfsMetadataHash,
                qr_url                   AS QrUrl,
                estado                   AS Status,
                fecha_creacion           AS FechaCreacion,
                unidades_vendidas        AS UnidadesVendidas
            FROM lotes
            ORDER BY fecha_creacion DESC
            """;

        var lotes = (await _db.QueryAsync<LoteQueso>(sql)).ToList();
        await CargarCheckpointsAsync(lotes);
        return lotes;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<LoteQueso>> ObtenerPorFabricanteAsync(string walletAddress)
    {
        const string sql = """
            SELECT
                id                       AS Id,
                fabricante_address       AS FabricanteAddress,
                tipo_queso               AS TipoQueso,
                denominacion_origen      AS DenominacionOrigen,
                fecha_elaboracion        AS FechaElaboracion,
                fecha_inicio_maduracion  AS FechaInicioMaduracion,
                fecha_caducidad          AS FechaCaducidad,
                cantidad_gramos          AS CantidadGramos,
                num_unidades             AS NumUnidades,
                temp_min_requerida       AS TemperaturaMinRequerida,
                temp_max_requerida       AS TemperaturaMaxRequerida,
                humedad_min_requerida    AS HumedadMinRequerida,
                humedad_max_requerida    AS HumedadMaxRequerida,
                ipfs_metadata_hash       AS IpfsMetadataHash,
                qr_url                   AS QrUrl,
                estado                   AS Status,
                fecha_creacion           AS FechaCreacion,
                unidades_vendidas        AS UnidadesVendidas
            FROM lotes
            WHERE LOWER(fabricante_address) = LOWER(@walletAddress)
            ORDER BY fecha_creacion DESC
            """;

        var lotes = (await _db.QueryAsync<LoteQueso>(sql, new { walletAddress })).ToList();
        await CargarCheckpointsAsync(lotes);
        return lotes;
    }

    /// <inheritdoc/>
    public async Task<LoteQueso?> ObtenerPorIdAsync(int id)
    {
        const string sql = """
            SELECT
                id                       AS Id,
                fabricante_address       AS FabricanteAddress,
                tipo_queso               AS TipoQueso,
                denominacion_origen      AS DenominacionOrigen,
                fecha_elaboracion        AS FechaElaboracion,
                fecha_inicio_maduracion  AS FechaInicioMaduracion,
                fecha_caducidad          AS FechaCaducidad,
                cantidad_gramos          AS CantidadGramos,
                num_unidades             AS NumUnidades,
                temp_min_requerida       AS TemperaturaMinRequerida,
                temp_max_requerida       AS TemperaturaMaxRequerida,
                humedad_min_requerida    AS HumedadMinRequerida,
                humedad_max_requerida    AS HumedadMaxRequerida,
                ipfs_metadata_hash       AS IpfsMetadataHash,
                qr_url                   AS QrUrl,
                estado                   AS Status,
                fecha_creacion           AS FechaCreacion,
                unidades_vendidas        AS UnidadesVendidas
            FROM lotes
            WHERE id = @id
            """;

        return await _db.QueryFirstOrDefaultAsync<LoteQueso>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<LoteQueso?> ObtenerConCheckpointsAsync(int id)
    {
        // Consulta multi-resultado: primero el lote, luego sus checkpoints
        const string sql = """
            SELECT
                l.id                       AS Id,
                l.fabricante_address       AS FabricanteAddress,
                l.tipo_queso               AS TipoQueso,
                l.denominacion_origen      AS DenominacionOrigen,
                l.fecha_elaboracion        AS FechaElaboracion,
                l.fecha_inicio_maduracion  AS FechaInicioMaduracion,
                l.fecha_caducidad          AS FechaCaducidad,
                l.cantidad_gramos          AS CantidadGramos,
                l.num_unidades             AS NumUnidades,
                l.temp_min_requerida       AS TemperaturaMinRequerida,
                l.temp_max_requerida       AS TemperaturaMaxRequerida,
                l.humedad_min_requerida    AS HumedadMinRequerida,
                l.humedad_max_requerida    AS HumedadMaxRequerida,
                l.ipfs_metadata_hash       AS IpfsMetadataHash,
                l.qr_url                   AS QrUrl,
                l.estado                   AS Status,
                l.fecha_creacion           AS FechaCreacion,
                l.unidades_vendidas        AS UnidadesVendidas
            FROM lotes l
            WHERE l.id = @id;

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
            WHERE c.lote_id = @id
            ORDER BY c.timestamp_evento ASC
            """;

        using var multi = await _db.QueryMultipleAsync(sql, new { id });

        var lote = await multi.ReadFirstOrDefaultAsync<LoteQueso>();
        if (lote is null) return null;

        lote.Checkpoints = (await multi.ReadAsync<Checkpoint>()).ToList();
        return lote;
    }

    /// <inheritdoc/>
    public async Task<int> CrearAsync(CrearLoteDto dto, string fabricanteAddress, int loteIdOnChain)
    {
        const string sql = """
            INSERT INTO lotes (
                lote_id_on_chain,
                fabricante_address,
                tipo_queso,
                denominacion_origen,
                fecha_elaboracion,
                fecha_inicio_maduracion,
                fecha_caducidad,
                cantidad_gramos,
                num_unidades,
                temp_min_requerida,
                temp_max_requerida,
                humedad_min_requerida,
                humedad_max_requerida,
                ipfs_metadata_hash,
                estado
            ) VALUES (
                @loteIdOnChain,
                @fabricanteAddress,
                @TipoQueso,
                @DenominacionOrigen,
                @FechaElaboracion,
                @FechaInicioMaduracion,
                @FechaCaducidad,
                @CantidadGramos,
                @NumUnidades,
                @TemperaturaMinRequerida,
                @TemperaturaMaxRequerida,
                @HumedadMinRequerida,
                @HumedadMaxRequerida,
                @IpfsMetadataHash,
                0
            )
            RETURNING id
            """;

        // Npgsql exige DateTimeKind.Utc para columnas timestamptz.
        // <InputDate> de Blazor entrega Kind=Local o Unspecified → normalizamos aquí.
        static DateTime Utc(DateTime d) =>
            d.Kind == DateTimeKind.Utc ? d : DateTime.SpecifyKind(d, DateTimeKind.Utc);

        return await _db.ExecuteScalarAsync<int>(sql, new
        {
            loteIdOnChain,
            fabricanteAddress,
            dto.TipoQueso,
            dto.DenominacionOrigen,
            FechaElaboracion       = Utc(dto.FechaElaboracion),
            FechaInicioMaduracion  = Utc(dto.FechaInicioMaduracion),
            FechaCaducidad         = Utc(dto.FechaCaducidad),
            dto.CantidadGramos,
            dto.NumUnidades,
            dto.TemperaturaMinRequerida,
            dto.TemperaturaMaxRequerida,
            dto.HumedadMinRequerida,
            dto.HumedadMaxRequerida,
            dto.IpfsMetadataHash
        });
    }

    /// <inheritdoc/>
    public async Task ActualizarEstadoAsync(int id, int nuevoEstado)
    {
        const string sql = "UPDATE lotes SET estado = @nuevoEstado WHERE id = @id";
        await _db.ExecuteAsync(sql, new { id, nuevoEstado });
    }

    /// <inheritdoc/>
    public async Task ActualizarIpfsHashAsync(int id, string ipfsHash)
    {
        const string sql = "UPDATE lotes SET ipfs_metadata_hash = @ipfsHash WHERE id = @id";
        await _db.ExecuteAsync(sql, new { id, ipfsHash });
    }

    /// <inheritdoc/>
    public async Task ActualizarQrUrlAsync(int id, string qrUrl)
    {
        const string sql = "UPDATE lotes SET qr_url = @qrUrl WHERE id = @id";
        await _db.ExecuteAsync(sql, new { id, qrUrl });
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<LoteQueso>> ObtenerBajoCustodiaAsync(string walletAddress)
    {
        // Retorna los lotes que tienen al menos una transferencia aceptada (estado=1)
        // cuyo receptor es la wallet indicada. Así Hub y Comercio ven "sus" lotes.
        const string sql = """
            SELECT
                l.id                       AS Id,
                l.fabricante_address       AS FabricanteAddress,
                l.tipo_queso               AS TipoQueso,
                l.denominacion_origen      AS DenominacionOrigen,
                l.fecha_elaboracion        AS FechaElaboracion,
                l.fecha_inicio_maduracion  AS FechaInicioMaduracion,
                l.fecha_caducidad          AS FechaCaducidad,
                l.cantidad_gramos          AS CantidadGramos,
                l.num_unidades             AS NumUnidades,
                l.temp_min_requerida       AS TemperaturaMinRequerida,
                l.temp_max_requerida       AS TemperaturaMaxRequerida,
                l.humedad_min_requerida    AS HumedadMinRequerida,
                l.humedad_max_requerida    AS HumedadMaxRequerida,
                l.ipfs_metadata_hash       AS IpfsMetadataHash,
                l.qr_url                   AS QrUrl,
                l.estado                   AS Status,
                l.fecha_creacion           AS FechaCreacion,
                l.unidades_vendidas        AS UnidadesVendidas
            FROM lotes l
            WHERE l.id IN (
                SELECT DISTINCT t.lote_id
                FROM transferencias t
                WHERE LOWER(t.to_address) = LOWER(@walletAddress)
                  AND t.estado = 1
            )
            ORDER BY l.fecha_creacion DESC
            """;

        var lotes = (await _db.QueryAsync<LoteQueso>(sql, new { walletAddress })).ToList();
        await CargarCheckpointsAsync(lotes);
        return lotes;
    }

    // ── Helper privado ────────────────────────────────────────────────────────

    /// <summary>
    /// Carga los checkpoints de una lista de lotes en un único query adicional.
    /// Evita el problema de N+1 queries y garantiza que lote.Checkpoints
    /// siempre esté poblado en todos los métodos de listado.
    /// </summary>
    private async Task CargarCheckpointsAsync(IEnumerable<LoteQueso> lotes)
    {
        var ids = lotes.Select(l => l.Id).ToArray();
        if (ids.Length == 0) return;

        const string sql = """
            SELECT
                c.id                 AS Id,
                c.lote_id            AS LoteId,
                c.actor_address      AS ActorAddress,
                c.actor_nombre       AS ActorNombre,
                c.tipo_checkpoint    AS TipoCheckpoint,
                c.timestamp_evento   AS Timestamp,
                c.latitud            AS Latitud,
                c.longitud           AS Longitud,
                c.ubicacion_nombre   AS UbicacionNombre,
                c.temperatura        AS Temperatura,
                c.humedad            AS Humedad,
                c.alerta_cadena_frio AS AlertaCadenaFrio,
                c.notas              AS Notas
            FROM checkpoints c
            WHERE c.lote_id = ANY(@ids)
            ORDER BY c.lote_id, c.timestamp_evento ASC
            """;

        var checkpoints = await _db.QueryAsync<Checkpoint>(sql, new { ids });

        var porLote = checkpoints
            .GroupBy(c => c.LoteId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var lote in lotes)
            lote.Checkpoints = porLote.TryGetValue(lote.Id, out var cp) ? cp : new List<Checkpoint>();
    }

    /// <inheritdoc/>
    public async Task<int> VenderUnidadesAsync(int loteId, int cantidad)
    {
        // Obtener disponibles actuales (num_unidades - unidades_vendidas)
        const string selectSql = """
            SELECT num_unidades - unidades_vendidas AS disponibles
            FROM lotes WHERE id = @loteId
            """;

        var disponibles = await _db.ExecuteScalarAsync<int>(selectSql, new { loteId });
        if (disponibles < cantidad) return -1;  // stock insuficiente

        const string updateSql = """
            UPDATE lotes
            SET unidades_vendidas = unidades_vendidas + @cantidad
            WHERE id = @loteId
              AND (num_unidades - unidades_vendidas) >= @cantidad
            """;

        var rows = await _db.ExecuteAsync(updateSql, new { loteId, cantidad });
        if (rows == 0) return -1;  // race condition: otro compró antes

        return disponibles - cantidad;
    }
}
