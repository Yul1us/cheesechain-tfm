namespace CheeseChain.Server.Services;

/// <summary>
/// Servicio de generación de códigos QR para los lotes de queso.
/// Los códigos QR apuntan a la URL pública de trazabilidad (/trazabilidad/{loteId})
/// que el consumidor puede acceder sin wallet ni autenticación.
/// </summary>
public interface IQrCodeService
{
    /// <summary>
    /// Genera un código QR en formato PNG como array de bytes.
    /// </summary>
    /// <param name="loteId">ID del lote para construir la URL.</param>
    /// <param name="baseUrl">URL base de la aplicación (ej: https://cheesechain.local).</param>
    /// <returns>Imagen PNG del código QR como bytes.</returns>
    byte[] GenerarQrPng(int loteId, string baseUrl);

    /// <summary>
    /// Genera un código QR en formato Base64 (útil para incrustar en HTML/JSON).
    /// </summary>
    string GenerarQrBase64(int loteId, string baseUrl);

    /// <summary>
    /// Construye la URL de trazabilidad pública para un lote.
    /// </summary>
    string ConstruirUrlTrazabilidad(int loteId, string baseUrl);
}
