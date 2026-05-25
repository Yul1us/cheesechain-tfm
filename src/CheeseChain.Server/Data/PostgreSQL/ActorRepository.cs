using System.Data;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using CheeseChain.Shared.Models;
using Dapper;

namespace CheeseChain.Server.Data.PostgreSQL;

/// <summary>
/// Implementación del repositorio de actores usando Dapper + PostgreSQL.
/// Todas las consultas usan SQL parametrizado para prevenir inyecciones.
/// </summary>
public class ActorRepository : IActorRepository
{
    private readonly IDbConnection _db;

    /// <summary>
    /// Constructor: recibe la conexión PostgreSQL inyectada por DI (Npgsql).
    /// </summary>
    public ActorRepository(IDbConnection db) => _db = db;

    /// <inheritdoc/>
    public async Task<IEnumerable<Actor>> ObtenerTodosAsync()
    {
        const string sql = """
            SELECT
                id          AS Id,
                direccion_wallet AS Address,
                nombre      AS Nombre,
                rol         AS Role,
                estado      AS Status,
                ubicacion   AS Ubicacion,
                latitud     AS Latitud,
                longitud    AS Longitud,
                fecha_alta  AS FechaRegistro
            FROM actores
            ORDER BY fecha_alta DESC
            """;

        return await _db.QueryAsync<Actor>(sql);
    }

    /// <inheritdoc/>
    public async Task<Actor?> ObtenerPorIdAsync(int id)
    {
        const string sql = """
            SELECT
                id          AS Id,
                direccion_wallet AS Address,
                nombre      AS Nombre,
                rol         AS Role,
                estado      AS Status,
                ubicacion   AS Ubicacion,
                latitud     AS Latitud,
                longitud    AS Longitud,
                fecha_alta  AS FechaRegistro
            FROM actores
            WHERE id = @id
            """;

        return await _db.QueryFirstOrDefaultAsync<Actor>(sql, new { id });
    }

    /// <inheritdoc/>
    public async Task<Actor?> ObtenerPorWalletAsync(string walletAddress)
    {
        const string sql = """
            SELECT
                id          AS Id,
                direccion_wallet AS Address,
                nombre      AS Nombre,
                rol         AS Role,
                estado      AS Status,
                ubicacion   AS Ubicacion,
                latitud     AS Latitud,
                longitud    AS Longitud,
                fecha_alta  AS FechaRegistro
            FROM actores
            WHERE LOWER(direccion_wallet) = LOWER(@walletAddress)
            """;

        return await _db.QueryFirstOrDefaultAsync<Actor>(sql, new { walletAddress });
    }

    /// <inheritdoc/>
    public async Task<int> CrearAsync(CrearActorDto dto)
    {
        const string sql = """
            INSERT INTO actores
                (direccion_wallet, nombre, rol, estado, ubicacion, latitud, longitud)
            VALUES
                (@DireccionWallet, @Nombre, @Rol, 0, @Ubicacion, @Latitud, @Longitud)
            RETURNING id
            """;

        return await _db.ExecuteScalarAsync<int>(sql, new
        {
            dto.DireccionWallet,
            dto.Nombre,
            Rol         = (int)dto.Rol,
            dto.Ubicacion,
            dto.Latitud,
            dto.Longitud
        });
    }

    /// <inheritdoc/>
    public async Task ActualizarEstadoAsync(int id, int nuevoEstado)
    {
        const string sql = """
            UPDATE actores
            SET estado = @nuevoEstado
            WHERE id = @id
            """;

        await _db.ExecuteAsync(sql, new { id, nuevoEstado });
    }

    /// <inheritdoc/>
    public async Task<bool> ExistePorWalletAsync(string walletAddress)
    {
        const string sql = """
            SELECT COUNT(1) FROM actores
            WHERE LOWER(direccion_wallet) = LOWER(@walletAddress)
            """;

        var count = await _db.ExecuteScalarAsync<int>(sql, new { walletAddress });
        return count > 0;
    }
}
