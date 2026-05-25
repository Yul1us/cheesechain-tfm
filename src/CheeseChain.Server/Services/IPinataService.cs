namespace CheeseChain.Server.Services;

/// <summary>
/// Servicio de almacenamiento IPFS a través de la API de Pinata.
/// Permite subir y recuperar metadatos de los lotes de queso
/// (fotos del producto, certificados DOP, análisis de laboratorio).
/// </summary>
public interface IPinataService
{
    /// <summary>
    /// Sube un archivo a IPFS a través de Pinata.
    /// </summary>
    /// <param name="contenido">Contenido del archivo como bytes.</param>
    /// <param name="nombreArchivo">Nombre del archivo en Pinata.</param>
    /// <param name="metadatos">Metadatos opcionales para etiquetar el pin en Pinata.</param>
    /// <returns>CID (Content Identifier) del archivo en IPFS.</returns>
    Task<string> SubirArchivoAsync(
        byte[] contenido,
        string nombreArchivo,
        Dictionary<string, string>? metadatos = null);

    /// <summary>
    /// Sube un objeto JSON como metadatos de un lote a IPFS.
    /// </summary>
    /// <param name="datos">Objeto que se serializará como JSON.</param>
    /// <param name="nombreArchivo">Nombre descriptivo del archivo JSON.</param>
    /// <returns>CID del JSON subido a IPFS.</returns>
    Task<string> SubirJsonAsync(object datos, string nombreArchivo);

    /// <summary>
    /// Construye la URL pública de gateway para un CID de IPFS.
    /// </summary>
    string ObtenerUrlGateway(string cid);
}
