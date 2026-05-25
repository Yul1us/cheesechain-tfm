using CheeseChain.Shared.Models;
using CheeseChain.Shared.DTOs;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de transferencias de custodia en PostgreSQL.
/// Las transferencias reflejan los cambios de propietario on-chain
/// entre Fabricante → Hub Logístico → Comercio Detallista.
/// </summary>
public interface ITransferenciaRepository
{
    /// <summary>Obtiene todas las transferencias de un lote.</summary>
    Task<IEnumerable<Transferencia>> ObtenerPorLoteAsync(int loteId);

    /// <summary>Obtiene las transferencias pendientes para un actor receptor.</summary>
    Task<IEnumerable<Transferencia>> ObtenerPendientesPorReceptorAsync(string walletAddress);

    /// <summary>Obtiene una transferencia por su ID.</summary>
    Task<Transferencia?> ObtenerPorIdAsync(int id);

    /// <summary>
    /// Comprueba si un lote ya tiene una transferencia en estado Pendiente (0) o Aceptada (1).
    /// Evita crear transferencias duplicadas sobre el mismo lote mientras hay una activa.
    /// </summary>
    Task<Transferencia?> ObtenerActivaPorLoteAsync(int loteId);

    /// <summary>
    /// Devuelve todas las transferencias activas (Pendiente o Aceptada) del sistema.
    /// Usado por el dashboard para mostrar el estado de cada lote.
    /// </summary>
    Task<IEnumerable<Transferencia>> ObtenerTodasActivasAsync();

    /// <summary>
    /// Registra una nueva solicitud de transferencia en la base de datos.
    /// Se llama después de que la transacción on-chain haya sido confirmada.
    /// </summary>
    /// <param name="dto">Datos de la transferencia.</param>
    /// <param name="fromAddress">Dirección del actor cedente.</param>
    /// <returns>ID de la transferencia creada.</returns>
    Task<int> CrearAsync(CrearTransferenciaDto dto, string fromAddress);

    /// <summary>
    /// Actualiza el estado de una transferencia (Pendiente → Aceptada o Rechazada).
    /// Se llama tras confirmar la respuesta on-chain del receptor.
    /// </summary>
    Task ActualizarEstadoAsync(int transferenciaId, int nuevoEstado);
}
