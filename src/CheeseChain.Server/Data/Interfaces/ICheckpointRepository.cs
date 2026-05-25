using CheeseChain.Shared.Models;
using CheeseChain.Shared.DTOs;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de checkpoints de trazabilidad en PostgreSQL.
/// Cada checkpoint representa un evento en la cadena logística del lote
/// (fabricación, salida de fábrica, llegada al hub, etc.).
/// </summary>
public interface ICheckpointRepository
{
    /// <summary>Obtiene todos los checkpoints de un lote específico, ordenados cronológicamente.</summary>
    Task<IEnumerable<Checkpoint>> ObtenerPorLoteAsync(int loteId);

    /// <summary>Obtiene un checkpoint concreto por su ID.</summary>
    Task<Checkpoint?> ObtenerPorIdAsync(int id);

    /// <summary>
    /// Obtiene los checkpoints que tienen alerta de cadena de frío activa.
    /// Útil para el dashboard de administración.
    /// </summary>
    Task<IEnumerable<Checkpoint>> ObtenerConAlertasAsync();

    /// <summary>
    /// Registra un nuevo checkpoint tras la transacción on-chain.
    /// Calcula automáticamente si hay alerta de cadena de frío comparando
    /// la temperatura registrada contra los límites del lote.
    /// </summary>
    /// <param name="dto">Datos del checkpoint.</param>
    /// <param name="actorAddress">Dirección wallet del actor que registra.</param>
    /// <param name="actorNombre">Nombre del actor para desnormalización.</param>
    /// <param name="alertaCadenaFrio">Indica si la temperatura está fuera de rango.</param>
    /// <returns>ID del checkpoint creado.</returns>
    Task<int> CrearAsync(
        CrearCheckpointDto dto,
        string actorAddress,
        string actorNombre,
        bool alertaCadenaFrio);
}
