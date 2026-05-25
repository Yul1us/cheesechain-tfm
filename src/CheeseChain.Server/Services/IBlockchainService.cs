namespace CheeseChain.Server.Services;

/// <summary>
/// Servicio de interacción con el contrato inteligente CheeseChain en Ethereum.
/// Proporciona una capa de abstracción sobre Nethereum.Web3 para que los
/// controllers no dependan directamente de la librería Web3.
/// </summary>
public interface IBlockchainService
{
    /// <summary>
    /// Registra un actor en el contrato inteligente.
    /// Debe llamarse antes de guardar el actor en PostgreSQL.
    /// </summary>
    /// <param name="walletAddress">Dirección Ethereum del actor.</param>
    /// <param name="rol">Rol numérico (1=Fabricante, 2=Hub, 3=Comercio).</param>
    /// <param name="nombre">Nombre del actor.</param>
    /// <returns>Hash de la transacción on-chain.</returns>
    Task<string> RegistrarActorAsync(string walletAddress, int rol, string nombre);

    /// <summary>
    /// Aprueba un actor previamente registrado en el contrato.
    /// Solo puede ejecutarlo el admin.
    /// </summary>
    Task<string> AprobarActorAsync(string walletAddress);

    /// <summary>
    /// Crea un lote de queso en el contrato inteligente.
    /// </summary>
    /// <returns>Tupla con (txHash, loteIdOnChain).</returns>
    Task<(string TxHash, int LoteId)> CrearLoteAsync(
        string fabricanteAddress,
        string fabricantePrivateKey,
        string tipoQueso,
        DateTime fechaElaboracion,
        DateTime fechaCaducidad,
        int cantidadGramos,
        int numUnidades,
        int tempMinX10,
        int tempMaxX10,
        int humedadMin,
        int humedadMax,
        string ipfsHash);

    /// <summary>
    /// Registra un checkpoint de trazabilidad en el contrato.
    /// GPS en formato entero × 1e6 (ej: 40416775 = 40.416775°).
    /// Temperatura en formato entero × 10 (ej: 120 = 12.0°C).
    /// </summary>
    Task<string> RegistrarCheckpointAsync(
        string actorAddress,
        string actorPrivateKey,
        int loteIdOnChain,
        string tipoCheckpoint,
        int latitudX1e6,
        int longitudX1e6,
        int temperaturaX10,
        int humedad);

    /// <summary>
    /// Inicia una transferencia de custodia en el contrato.
    /// </summary>
    Task<string> CrearTransferenciaAsync(
        string fromAddress,
        string fromPrivateKey,
        string toAddress,
        int loteIdOnChain);

    /// <summary>
    /// Verifica si la conexión con el nodo Ethereum está activa.
    /// </summary>
    Task<bool> VerificarConexionAsync();

    /// <summary>
    /// Obtiene el número de bloque actual del nodo Ethereum.
    /// Útil para diagnósticos y health check.
    /// </summary>
    Task<long> ObtenerBloqueActualAsync();
}
