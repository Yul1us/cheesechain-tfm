using CheeseChain.Server.Configuration;
using Microsoft.Extensions.Options;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

namespace CheeseChain.Server.Services;

/// <summary>
/// Implementación del servicio blockchain usando Nethereum.
/// Todas las operaciones de escritura requieren la private key del actor
/// para firmar la transacción localmente antes de enviarla al nodo.
/// Registrado como Singleton en DI (una sola instancia del cliente Web3).
/// </summary>
public class BlockchainService : IBlockchainService
{
    private readonly BlockchainOptions _options;
    private readonly ILogger<BlockchainService> _logger;

    // ── ABI Function bindings (deben coincidir EXACTAMENTE con CheeseChain.sol) ──
    //
    //  ⚠️  IMPORTANTE:  registrarActor usa msg.sender — el actor firma SU PROPIA tx.
    //                   El servidor NO puede registrar actores en nombre de otros.
    //                   Este método solo se usa en flujos donde el actor proporciona
    //                   su private key (desarrollo local / Anvil).

    /// <summary>
    /// registrarActor(string nombre, ActorRole role, string ubicacion, int256 latitud, int256 longitud)
    /// El contrato registra msg.sender — quien firma la tx es el actor.
    /// </summary>
    [Function("registrarActor")]
    private class RegistrarActorFunction : FunctionMessage
    {
        [Parameter("string", "nombre",   1)] public string Nombre   { get; set; } = string.Empty;
        [Parameter("uint8",  "role",     2)] public int    Role     { get; set; }
        [Parameter("string", "ubicacion",3)] public string Ubicacion { get; set; } = string.Empty;
        [Parameter("int256", "latitud",  4)] public long   Latitud  { get; set; }
        [Parameter("int256", "longitud", 5)] public long   Longitud { get; set; }
    }

    /// <summary>aprobarActor(address actorAddress) — solo el admin puede llamarlo.</summary>
    [Function("aprobarActor")]
    private class AprobarActorFunction : FunctionMessage
    {
        [Parameter("address", "actorAddress", 1)] public string Wallet { get; set; } = string.Empty;
    }

    /// <summary>
    /// crearLote(string tipoQueso, string denominacionOrigen,
    ///           uint256 fechaElaboracion, uint256 fechaInicioMaduracion, uint256 fechaCaducidad,
    ///           uint256 cantidadGramos, uint256 numUnidades,
    ///           int256 tempMinReq, int256 tempMaxReq,
    ///           uint256 humedadMinReq, uint256 humedadMaxReq,
    ///           string ipfsMetadataHash) returns uint256
    /// </summary>
    [Function("crearLote", "uint256")]
    private class CrearLoteFunction : FunctionMessage
    {
        [Parameter("string",  "tipoQueso",            1)]  public string TipoQueso            { get; set; } = string.Empty;
        [Parameter("string",  "denominacionOrigen",   2)]  public string DenominacionOrigen   { get; set; } = string.Empty;
        [Parameter("uint256", "fechaElaboracion",     3)]  public long   FechaElaboracion     { get; set; }
        [Parameter("uint256", "fechaInicioMaduracion",4)]  public long   FechaInicioMaduracion{ get; set; }
        [Parameter("uint256", "fechaCaducidad",       5)]  public long   FechaCaducidad       { get; set; }
        [Parameter("uint256", "cantidadGramos",       6)]  public long   CantidadGramos       { get; set; }
        [Parameter("uint256", "numUnidades",          7)]  public long   NumUnidades          { get; set; }
        [Parameter("int256",  "tempMinReq",           8)]  public long   TempMinReq           { get; set; }
        [Parameter("int256",  "tempMaxReq",           9)]  public long   TempMaxReq           { get; set; }
        [Parameter("uint256", "humedadMinReq",        10)] public long   HumedadMinReq        { get; set; }
        [Parameter("uint256", "humedadMaxReq",        11)] public long   HumedadMaxReq        { get; set; }
        [Parameter("string",  "ipfsMetadataHash",    12)] public string IpfsMetadataHash     { get; set; } = string.Empty;
    }

    /// <summary>
    /// registrarCheckpoint(uint256 loteId, string tipoCheckpoint,
    ///                     int256 latitud, int256 longitud, string ubicacionNombre,
    ///                     int256 temperatura, uint256 humedad, string notas) returns uint256
    /// </summary>
    [Function("registrarCheckpoint", "uint256")]
    private class RegistrarCheckpointFunction : FunctionMessage
    {
        [Parameter("uint256", "loteId",         1)] public long   LoteId         { get; set; }
        [Parameter("string",  "tipoCheckpoint", 2)] public string TipoCheckpoint { get; set; } = string.Empty;
        [Parameter("int256",  "latitud",        3)] public long   Latitud        { get; set; }
        [Parameter("int256",  "longitud",       4)] public long   Longitud       { get; set; }
        [Parameter("string",  "ubicacionNombre",5)] public string UbicacionNombre{ get; set; } = string.Empty;
        [Parameter("int256",  "temperatura",    6)] public long   Temperatura    { get; set; }
        [Parameter("uint256", "humedad",        7)] public long   Humedad        { get; set; }
        [Parameter("string",  "notas",          8)] public string Notas          { get; set; } = string.Empty;
    }

    /// <summary>crearTransferencia(address to, uint256 loteId)</summary>
    [Function("crearTransferencia")]
    private class CrearTransferenciaFunction : FunctionMessage
    {
        [Parameter("address", "to",     1)] public string To     { get; set; } = string.Empty;
        [Parameter("uint256", "loteId", 2)] public long   LoteId { get; set; }
    }

    /// <summary>
    /// Constructor: recibe las opciones de blockchain desde DI.
    /// </summary>
    public BlockchainService(
        IOptions<BlockchainOptions> options,
        ILogger<BlockchainService> logger)
    {
        _options = options.Value;
        _logger  = logger;
    }

    /// <summary>
    /// Crea un cliente Web3 firmado para el actor especificado.
    /// Cada transacción requiere su propia instancia con la clave correcta.
    /// </summary>
    private Web3 CrearWeb3Firmado(string privateKey)
    {
        var account = new Account(privateKey, _options.ChainId);
        return new Web3(account, _options.AnvilRpcUrl);
    }

    /// <summary>Cliente Web3 de solo lectura (sin firma) para consultas.</summary>
    private Web3 CrearWeb3Lectura() => new(_options.AnvilRpcUrl);

    /// <inheritdoc/>
    public async Task<string> RegistrarActorAsync(string walletAddress, int rol, string nombre)
    {
        // ⚠️ registrarActor usa msg.sender en el contrato — el actor firma su PROPIA transacción.
        //    Este método NO puede usarse para registrar actores desde el backend sin su private key.
        //    En el TFM, el registro se hace via Foundry (Seed.s.sol) o directamente por el actor
        //    desde MetaMask. Aquí lanzamos excepción para que el controller lo maneje correctamente.
        throw new NotSupportedException(
            "registrarActor() requiere que el propio actor firme la transacción con su wallet. " +
            "Usa el script Foundry (Seed.s.sol) para sembrar la blockchain, luego POST /api/v1/seed/sync.");
    }

    /// <inheritdoc/>
    public async Task<string> AprobarActorAsync(string walletAddress)
    {
        _logger.LogInformation("Aprobando actor {Wallet} en blockchain", walletAddress);

        var adminPrivateKey = "0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80";
        var web3 = CrearWeb3Firmado(adminPrivateKey);

        var handler = web3.Eth.GetContractTransactionHandler<AprobarActorFunction>();
        var fn = new AprobarActorFunction { Wallet = walletAddress };

        var receipt = await handler.SendRequestAndWaitForReceiptAsync(_options.ContractAddress, fn);
        _logger.LogInformation("Actor aprobado. TxHash: {TxHash}", receipt.TransactionHash);
        return receipt.TransactionHash;
    }

    /// <inheritdoc/>
    public async Task<(string TxHash, int LoteId)> CrearLoteAsync(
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
        string ipfsHash)
    {
        _logger.LogInformation(
            "Creando lote '{TipoQueso}' para fabricante {Address}", tipoQueso, fabricanteAddress);

        var web3    = CrearWeb3Firmado(fabricantePrivateKey);
        var handler = web3.Eth.GetContractTransactionHandler<CrearLoteFunction>();

        // DateTimeOffset con offset Zero exige Kind=Utc o Kind=Unspecified.
        // Blazor <InputDate> envía Kind=Local → lo normalizamos antes de convertir a Unix.
        static long ToUnix(DateTime d) =>
            new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Utc)).ToUnixTimeSeconds();

        var fn = new CrearLoteFunction
        {
            TipoQueso             = tipoQueso,
            DenominacionOrigen    = string.Empty,
            FechaElaboracion      = ToUnix(fechaElaboracion),
            FechaInicioMaduracion = ToUnix(fechaElaboracion),
            FechaCaducidad        = ToUnix(fechaCaducidad),
            CantidadGramos        = cantidadGramos,
            NumUnidades           = numUnidades,
            TempMinReq            = tempMinX10,   // ya vienen en formato ×10
            TempMaxReq            = tempMaxX10,
            HumedadMinReq         = humedadMin,
            HumedadMaxReq         = humedadMax,
            IpfsMetadataHash      = ipfsHash
        };

        var receipt = await handler.SendRequestAndWaitForReceiptAsync(_options.ContractAddress, fn);

        // Leer el total de lotes para obtener el ID recién asignado
        var queryHandler = web3.Eth.GetContractQueryHandler<GetTotalLotesFunction>();
        var totalLotes   = await queryHandler.QueryAsync<int>(_options.ContractAddress, new GetTotalLotesFunction());

        // nextLoteId empieza en 1 y se incrementa DESPUÉS de asignar el ID.
        // El ID real del lote recién creado es nextLoteId - 1.
        var loteIdReal = totalLotes - 1;
        _logger.LogInformation("Lote creado. TxHash: {TxHash}, LoteId: {LoteId}", receipt.TransactionHash, loteIdReal);
        return (receipt.TransactionHash, loteIdReal);
    }

    /// <inheritdoc/>
    public async Task<string> RegistrarCheckpointAsync(
        string actorAddress,
        string actorPrivateKey,
        int loteIdOnChain,
        string tipoCheckpoint,
        int latitudX1e6,
        int longitudX1e6,
        int temperaturaX10,
        int humedad)
    {
        _logger.LogInformation(
            "Registrando checkpoint '{Tipo}' para lote {LoteId}", tipoCheckpoint, loteIdOnChain);

        var web3    = CrearWeb3Firmado(actorPrivateKey);
        var handler = web3.Eth.GetContractTransactionHandler<RegistrarCheckpointFunction>();
        var fn = new RegistrarCheckpointFunction
        {
            LoteId          = loteIdOnChain,
            TipoCheckpoint  = tipoCheckpoint,
            Latitud         = latitudX1e6,
            Longitud        = longitudX1e6,
            UbicacionNombre = string.Empty,
            Temperatura     = temperaturaX10,
            Humedad         = humedad,
            Notas           = string.Empty
        };

        var receipt = await handler.SendRequestAndWaitForReceiptAsync(_options.ContractAddress, fn);
        _logger.LogInformation("Checkpoint registrado. TxHash: {TxHash}", receipt.TransactionHash);
        return receipt.TransactionHash;
    }

    /// <inheritdoc/>
    public async Task<string> CrearTransferenciaAsync(
        string fromAddress,
        string fromPrivateKey,
        string toAddress,
        int loteIdOnChain)
    {
        _logger.LogInformation(
            "Iniciando transferencia del lote {LoteId} de {From} a {To}",
            loteIdOnChain, fromAddress, toAddress);

        var web3    = CrearWeb3Firmado(fromPrivateKey);
        var handler = web3.Eth.GetContractTransactionHandler<CrearTransferenciaFunction>();

        // crearTransferencia(address to, uint256 loteId) — orden correcto del contrato
        var fn = new CrearTransferenciaFunction
        {
            To     = toAddress,
            LoteId = loteIdOnChain
        };

        var receipt = await handler.SendRequestAndWaitForReceiptAsync(_options.ContractAddress, fn);
        _logger.LogInformation("Transferencia creada. TxHash: {TxHash}", receipt.TransactionHash);
        return receipt.TransactionHash;
    }

    /// <inheritdoc/>
    public async Task<bool> VerificarConexionAsync()
    {
        try
        {
            var web3 = CrearWeb3Lectura();
            var bloque = await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
            return bloque is not null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar conexión con la blockchain");
            return false;
        }
    }

    /// <inheritdoc/>
    public async Task<long> ObtenerBloqueActualAsync()
    {
        var web3  = CrearWeb3Lectura();
        var bloque = await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
        return (long)bloque.Value;
    }

    // ── Función auxiliar de lectura ────────────────────────────────────────────

    /// <summary>
    /// nextLoteId() returns uint256 — contador público del contrato.
    /// El ID del último lote creado es nextLoteId - 1.
    /// </summary>
    [Function("nextLoteId", "uint256")]
    private class GetTotalLotesFunction : FunctionMessage { }
}
