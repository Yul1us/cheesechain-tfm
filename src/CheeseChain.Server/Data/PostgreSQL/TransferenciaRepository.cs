using System.Data;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Dapper;

namespace CheeseChain.Server.Data.PostgreSQL;

/// <summary>
/// Implementación del repositorio de transferencias usando Dapper + PostgreSQL.
/// Las transferencias registran los cambios de custodia entre actores on-chain.
/// Flujo: Fabricante → Hub Logístico → Comercio Detallista.
/// Los queries enriquecen la transferencia con el nombre y rol de cada actor
/// mediante LEFT JOIN a la tabla actores, para que el frontend pueda mostrar
/// "Quesería La Mancha (Fabricante) → Hub Norte (Hub Logístico)" en lugar de
/// wallets crudas.
/// </summary>
public class TransferenciaRepository : ITransferenciaRepository
{
    private readonly IDbConnection _db;

    /// <summary>Constructor: recibe la conexión PostgreSQL inyectada por DI.</summary>
    public TransferenciaRepository(IDbConnection db) => _db = db;

    // ── SQL base reutilizable ─────────────────────────────────────────────────
    // JOIN con actores para resolver nombre y rol de from y to.
    // LEFT JOIN porque puede haber wallets no registradas en la BD.
    // Nota: columna wallet = "direccion_wallet", rol es SMALLINT (1=Fabricante,
    //       2=HubLogistico, 3=ComercioDetallista) → convertido a texto con CASE.
    private const string SelectEnriquecido = """
        SELECT
            t.id               AS Id,
            t.from_address     AS FromAddress,
            t.to_address       AS ToAddress,
            t.lote_id          AS LoteId,
            t.fecha_solicitud  AS FechaSolicitud,
            t.estado           AS Status,
            af.nombre          AS FromNombre,
            CASE af.rol
                WHEN 1 THEN 'Fabricante'
                WHEN 2 THEN 'HubLogistico'
                WHEN 3 THEN 'ComercioDetallista'
                ELSE        'Actor'
            END                AS FromRol,
            at2.nombre         AS ToNombre,
            CASE at2.rol
                WHEN 1 THEN 'Fabricante'
                WHEN 2 THEN 'HubLogistico'
                WHEN 3 THEN 'ComercioDetallista'
                ELSE        'Actor'
            END                AS ToRol
        FROM transferencias t
        LEFT JOIN actores af  ON LOWER(af.direccion_wallet) = LOWER(t.from_address)
        LEFT JOIN actores at2 ON LOWER(at2.direccion_wallet) = LOWER(t.to_address)
        """;

    /// <inheritdoc/>
    public async Task<IEnumerable<Transferencia>> ObtenerPorLoteAsync(int loteId)
    {
        var sql = SelectEnriquecido + """

            WHERE t.lote_id = @loteId
            ORDER BY t.fecha_solicitud ASC
            """;

        return await _db.QueryAsync<Transferencia>(sql, new { loteId });
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Transferencia>> ObtenerPendientesPorReceptorAsync(string walletAddress)
    {
        var sql = SelectEnriquecido + """

            WHERE LOWER(t.to_address) = LOWER(@walletAddress)
              AND t.estado = 0
            ORDER BY t.fecha_solicitud ASC
            """;

        return await _db.QueryAsync<Transferencia>(sql, new { walletAddress });
    }

    /// <inheritdoc/>
    public async Task<Transferencia?> ObtenerPorIdAsync(int id)
    {
        var sql = SelectEnriquecido + """

            WHERE t.id = @id
            """;

        return await _db.QueryFirstOrDefaultAsync<Transferencia>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<int> CrearAsync(CrearTransferenciaDto dto, string fromAddress)
    {
        const string sql = """
            INSERT INTO transferencias (
                lote_id,
                from_address,
                to_address,
                fecha_solicitud,
                estado
            ) VALUES (
                @LoteId,
                @fromAddress,
                @ToAddress,
                NOW(),
                0
            )
            RETURNING id
            """;

        return await _db.ExecuteScalarAsync<int>(sql, new
        {
            dto.LoteId,
            fromAddress,
            dto.ToAddress
        });
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Transferencia>> ObtenerTodasActivasAsync()
    {
        // Solo retorna transferencias PENDIENTES (estado=0).
        const string sql = """
            SELECT DISTINCT ON (t.lote_id)
                t.id               AS Id,
                t.from_address     AS FromAddress,
                t.to_address       AS ToAddress,
                t.lote_id          AS LoteId,
                t.fecha_solicitud  AS FechaSolicitud,
                t.estado           AS Status,
                af.nombre          AS FromNombre,
                af.rol             AS FromRol,
                at2.nombre         AS ToNombre,
                at2.rol            AS ToRol
            FROM transferencias t
            LEFT JOIN actores af  ON LOWER(af.address)  = LOWER(t.from_address)
            LEFT JOIN actores at2 ON LOWER(at2.address) = LOWER(t.to_address)
            WHERE t.estado = 0
            ORDER BY t.lote_id, t.fecha_solicitud DESC
            """;

        return await _db.QueryAsync<Transferencia>(sql);
    }

    /// <inheritdoc/>
    public async Task<Transferencia?> ObtenerActivaPorLoteAsync(int loteId)
    {
        const string sql = """
            SELECT
                t.id               AS Id,
                t.from_address     AS FromAddress,
                t.to_address       AS ToAddress,
                t.lote_id          AS LoteId,
                t.fecha_solicitud  AS FechaSolicitud,
                t.estado           AS Status
            FROM transferencias t
            WHERE t.lote_id = @loteId
              AND t.estado = 0
            ORDER BY t.fecha_solicitud DESC
            LIMIT 1
            """;

        return await _db.QueryFirstOrDefaultAsync<Transferencia>(sql, new { loteId });
    }

    /// <inheritdoc/>
    public async Task ActualizarEstadoAsync(int transferenciaId, int nuevoEstado)
    {
        const string sql = """
            UPDATE transferencias
            SET estado = @nuevoEstado
            WHERE id = @transferenciaId
            """;

        await _db.ExecuteAsync(sql, new { transferenciaId, nuevoEstado });
    }
}
