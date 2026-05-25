namespace CheeseChain.Server.Services;

/// <summary>
/// Resultado de una operación de sincronización blockchain → PostgreSQL.
/// </summary>
public class SyncResultDto
{
    public bool     Reset                     { get; set; }
    public int      ActoresSincronizados      { get; set; }
    public int      LotesSincronizados        { get; set; }
    public int      CheckpointsSincronizados  { get; set; }
    public int      TransferenciasSincronizadas { get; set; }
    public TimeSpan Duracion                  { get; set; }
    public List<string> Advertencias          { get; set; } = new();
}

/// <summary>
/// Lee eventos on-chain del contrato CheeseChain y sincroniza PostgreSQL.
/// Uso principal: tras ejecutar el script Foundry Seed.s.sol, llamar a
/// POST /api/v1/seed/sync para que la base de datos refleje el estado blockchain.
/// </summary>
public interface ISyncService
{
    /// <summary>
    /// Sincroniza todos los eventos blockchain → PostgreSQL.
    /// </summary>
    /// <param name="reset">
    /// <c>true</c> → TRUNCATE pagos_stripe, transferencias, checkpoints, lotes, actores
    /// antes de insertar (reseed completo). <c>false</c> → upsert incremental.
    /// </param>
    Task<SyncResultDto> SincronizarAsync(bool reset = false);
}
