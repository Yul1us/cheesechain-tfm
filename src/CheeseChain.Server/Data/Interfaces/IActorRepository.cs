using CheeseChain.Shared.Models;
using CheeseChain.Shared.DTOs;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de actores en PostgreSQL.
/// Gestiona el CRUD de los participantes del ecosistema CheeseChain
/// (Fabricantes, Hubs Logísticos y Comercios Detallistas).
/// </summary>
public interface IActorRepository
{
    /// <summary>Obtiene todos los actores registrados.</summary>
    Task<IEnumerable<Actor>> ObtenerTodosAsync();

    /// <summary>Obtiene un actor por su ID interno de PostgreSQL.</summary>
    Task<Actor?> ObtenerPorIdAsync(int id);

    /// <summary>Obtiene un actor por su dirección Ethereum (wallet).</summary>
    Task<Actor?> ObtenerPorWalletAsync(string walletAddress);

    /// <summary>
    /// Registra un nuevo actor en la base de datos.
    /// Nota: el actor también debe ser registrado en el contrato antes de llamar este método.
    /// </summary>
    /// <returns>ID del actor recién creado.</returns>
    Task<int> CrearAsync(CrearActorDto dto);

    /// <summary>
    /// Actualiza el estado del actor (Pendiente → Aprobado o Suspendido).
    /// Refleja el estado on-chain en la base de datos local.
    /// </summary>
    Task ActualizarEstadoAsync(int id, int nuevoEstado);

    /// <summary>Verifica si ya existe un actor con esa dirección wallet.</summary>
    Task<bool> ExistePorWalletAsync(string walletAddress);
}
