using CheeseChain.Shared.DTOs;

namespace CheeseChain.Server.Data.Interfaces;

/// <summary>
/// Repositorio de caché SQLite para la página pública de trazabilidad.
/// Almacena el resultado completo de trazabilidad para responder rápidamente
/// a los consumidores que escanean el código QR, sin necesidad de consultar
/// PostgreSQL ni la blockchain en cada petición.
/// </summary>
public interface ITrazabilidadCacheRepository
{
    /// <summary>
    /// Crea las tablas SQLite si no existen.
    /// Se llama al inicio de la aplicación en Program.cs.
    /// </summary>
    Task InicializarAsync();

    /// <summary>
    /// Obtiene la trazabilidad de un lote desde la caché SQLite.
    /// </summary>
    /// <param name="loteId">ID del lote.</param>
    /// <returns>DTO con toda la información pública, o null si no está en caché.</returns>
    Task<TrazabilidadPublicaDto?> ObtenerAsync(int loteId);

    /// <summary>
    /// Guarda o actualiza la trazabilidad de un lote en la caché.
    /// Se llama cuando hay nuevos checkpoints o cambios de estado.
    /// </summary>
    Task GuardarAsync(TrazabilidadPublicaDto dto);

    /// <summary>
    /// Invalida la caché de un lote (la elimina para forzar regeneración).
    /// Se llama cuando se registra un nuevo checkpoint o transferencia.
    /// </summary>
    Task InvalidarAsync(int loteId);
}
