using System.Text.Json;
using CheeseChain.Server.Data.Interfaces;
using CheeseChain.Shared.DTOs;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CheeseChain.Server.Data.Sqlite;

/// <summary>
/// Implementación del caché de trazabilidad usando SQLite + Dapper.
/// Almacena el JSON completo del DTO público de cada lote para servir
/// rápidamente las peticiones del consumidor que escanea el QR,
/// sin necesidad de consultar PostgreSQL ni la blockchain en cada request.
/// </summary>
public class TrazabilidadCacheRepository : ITrazabilidadCacheRepository
{
    private readonly string _connectionString;

    /// <summary>
    /// Constructor: recibe el connection string de SQLite desde la configuración.
    /// </summary>
    public TrazabilidadCacheRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Sqlite")
            ?? "Data Source=Data/cheesechain-cache.db";
    }

    /// <summary>Crea una nueva conexión SQLite para cada operación.</summary>
    private SqliteConnection CrearConexion() => new(_connectionString);

    /// <inheritdoc/>
    public async Task InicializarAsync()
    {
        // Crear el directorio Data/ si no existe (para la BD SQLite)
        var dir = Path.GetDirectoryName(_connectionString.Replace("Data Source=", ""));
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        const string sql = """
            CREATE TABLE IF NOT EXISTS trazabilidad_cache (
                lote_id         INTEGER PRIMARY KEY,
                json_data       TEXT    NOT NULL,
                fecha_cache     TEXT    NOT NULL DEFAULT (datetime('now')),
                fecha_expira    TEXT    NOT NULL
            );
            """;

        using var conn = CrearConexion();
        await conn.ExecuteAsync(sql);
    }

    /// <inheritdoc/>
    public async Task<TrazabilidadPublicaDto?> ObtenerAsync(int loteId)
    {
        const string sql = """
            SELECT json_data
            FROM trazabilidad_cache
            WHERE lote_id = @loteId
              AND fecha_expira > datetime('now')
            """;

        using var conn = CrearConexion();
        var json = await conn.QueryFirstOrDefaultAsync<string>(sql, new { loteId });

        if (json is null) return null;

        return JsonSerializer.Deserialize<TrazabilidadPublicaDto>(json);
    }

    /// <inheritdoc/>
    public async Task GuardarAsync(TrazabilidadPublicaDto dto)
    {
        // La caché expira en 30 minutos por defecto
        var json        = JsonSerializer.Serialize(dto);
        var fechaExpira = DateTime.UtcNow.AddMinutes(30).ToString("o");

        const string sql = """
            INSERT INTO trazabilidad_cache (lote_id, json_data, fecha_cache, fecha_expira)
            VALUES (@LoteId, @json, datetime('now'), @fechaExpira)
            ON CONFLICT(lote_id) DO UPDATE SET
                json_data    = excluded.json_data,
                fecha_cache  = excluded.fecha_cache,
                fecha_expira = excluded.fecha_expira
            """;

        using var conn = CrearConexion();
        await conn.ExecuteAsync(sql, new
        {
            dto.LoteId,
            json,
            fechaExpira
        });
    }

    /// <inheritdoc/>
    public async Task InvalidarAsync(int loteId)
    {
        const string sql = "DELETE FROM trazabilidad_cache WHERE lote_id = @loteId";
        using var conn = CrearConexion();
        await conn.ExecuteAsync(sql, new { loteId });
    }
}
