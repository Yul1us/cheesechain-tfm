using CheeseChain.Shared.Models;
using CheeseChain.Shared.DTOs;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de lotes de queso en PostgreSQL.
/// Gestiona la información on-chain (reflejada localmente) y off-chain de cada lote.
/// </summary>
public interface ILoteRepository
{
    /// <summary>Obtiene todos los lotes registrados.</summary>
    Task<IEnumerable<LoteQueso>> ObtenerTodosAsync();

    /// <summary>Obtiene los lotes de un fabricante específico.</summary>
    Task<IEnumerable<LoteQueso>> ObtenerPorFabricanteAsync(string walletAddress);

    /// <summary>Obtiene un lote por su ID interno de PostgreSQL.</summary>
    Task<LoteQueso?> ObtenerPorIdAsync(int id);

    /// <summary>
    /// Obtiene un lote incluyendo todos sus checkpoints y transferencias.
    /// Usado para la página de trazabilidad pública.
    /// </summary>
    Task<LoteQueso?> ObtenerConCheckpointsAsync(int id);

    /// <summary>
    /// Crea un nuevo lote tras el registro on-chain en el contrato.
    /// </summary>
    /// <param name="dto">Datos del lote.</param>
    /// <param name="fabricanteAddress">Dirección wallet del fabricante.</param>
    /// <param name="loteIdOnChain">ID asignado por el contrato inteligente.</param>
    /// <returns>ID de PostgreSQL del lote creado.</returns>
    Task<int> CrearAsync(CrearLoteDto dto, string fabricanteAddress, int loteIdOnChain);

    /// <summary>Actualiza el estado del lote (ej: En Tránsito, En Comercio, Vendido).</summary>
    Task ActualizarEstadoAsync(int id, int nuevoEstado);

    /// <summary>Actualiza el hash IPFS de metadatos del lote.</summary>
    Task ActualizarIpfsHashAsync(int id, string ipfsHash);

    /// <summary>Actualiza la URL del código QR generado para el lote.</summary>
    Task ActualizarQrUrlAsync(int id, string qrUrl);

    /// <summary>
    /// Obtiene los lotes que están bajo la custodia de un actor determinado
    /// (Hub Logístico o Comercio), es decir, lotes con al menos una transferencia
    /// aceptada cuyo receptor es la wallet indicada.
    /// </summary>
    Task<IEnumerable<LoteQueso>> ObtenerBajoCustodiaAsync(string walletAddress);

    /// <summary>
    /// Registra la venta de unidades del lote vía Stripe.
    /// Incrementa unidades_vendidas si hay stock suficiente.
    /// </summary>
    /// <param name="loteId">ID del lote.</param>
    /// <param name="cantidad">Unidades compradas.</param>
    /// <returns>Unidades disponibles restantes, o -1 si no hay stock suficiente.</returns>
    Task<int> VenderUnidadesAsync(int loteId, int cantidad);
}
