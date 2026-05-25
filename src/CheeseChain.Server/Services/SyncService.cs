using System.Data;
using System.Diagnostics;
using System.Numerics;
using CheeseChain.Server.Configuration;
using Dapper;
using Microsoft.Extensions.Options;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Web3;

namespace CheeseChain.Server.Services;

/// <summary>
/// Sincroniza el estado del contrato inteligente CheeseChain con PostgreSQL.
///
/// Flujo:
///   1. Lee eventos on-chain (ActorRegistrado, LoteCreado, CheckpointRegistrado, Transferencias)
///   2. Para cada entidad usa los GETTERS AUTOMÁTICOS de las variables públicas del contrato
///      (actors/lotes/checkpoints/transferencias) — NO las funciones getActor/getLote/etc.
///      Razón: los getters automáticos retornan campos individuales (no un struct/tuple),
///      que Nethereum decodifica correctamente con atributos [Parameter].
///      Las funciones view que retornan struct añaden un puntero de 32 bytes al inicio
///      del encoding (tuple offset), que desalinea toda la decodificación → OverflowException.
///   3. Hace upsert / insert en PostgreSQL.
///
/// Registrado como Scoped en DI (usa IDbConnection que también es Scoped).
/// </summary>
public class SyncService : ISyncService
{
    private readonly BlockchainOptions    _opts;
    private readonly IDbConnection        _db;
    private readonly ILogger<SyncService> _logger;

    // =========================================================
    //  ABI JSON — getters de variables públicas del contrato.
    //  Retornan campos individuales (NO tuple), lo que Nethereum
    //  decodifica correctamente con [Parameter] en el DTO.
    // =========================================================

    // addressToActorId(address) → uint256
    private const string ABI_ADDRESS_TO_ACTOR_ID = """
        [{"inputs":[{"name":"","type":"address"}],
          "name":"addressToActorId",
          "outputs":[{"name":"","type":"uint256"}],
          "stateMutability":"view","type":"function"}]
        """;

    // actors(uint256) → (id, actorAddress, role, status, nombre, ubicacion, latitud, longitud)
    private const string ABI_ACTORS = """
        [{"inputs":[{"name":"","type":"uint256"}],
          "name":"actors",
          "outputs":[
            {"name":"id",          "type":"uint256"},
            {"name":"actorAddress","type":"address"},
            {"name":"role",        "type":"uint8"},
            {"name":"status",      "type":"uint8"},
            {"name":"nombre",      "type":"string"},
            {"name":"ubicacion",   "type":"string"},
            {"name":"latitud",     "type":"int256"},
            {"name":"longitud",    "type":"int256"}
          ],
          "stateMutability":"view","type":"function"}]
        """;

    // lotes(uint256) → 16 campos individuales (sin checkpointIds — array no expuesto)
    private const string ABI_LOTES = """
        [{"inputs":[{"name":"","type":"uint256"}],
          "name":"lotes",
          "outputs":[
            {"name":"id",                   "type":"uint256"},
            {"name":"fabricante",           "type":"address"},
            {"name":"tipoQueso",            "type":"string"},
            {"name":"denominacionOrigen",   "type":"string"},
            {"name":"fechaElaboracion",     "type":"uint256"},
            {"name":"fechaInicioMaduracion","type":"uint256"},
            {"name":"fechaCaducidad",       "type":"uint256"},
            {"name":"cantidadGramos",       "type":"uint256"},
            {"name":"numUnidades",          "type":"uint256"},
            {"name":"temperaturaMinReq",    "type":"int256"},
            {"name":"temperaturaMaxReq",    "type":"int256"},
            {"name":"humedadMinReq",        "type":"uint256"},
            {"name":"humedadMaxReq",        "type":"uint256"},
            {"name":"ipfsMetadataHash",     "type":"string"},
            {"name":"qrUrl",                "type":"string"},
            {"name":"status",               "type":"uint8"}
          ],
          "stateMutability":"view","type":"function"}]
        """;

    // checkpoints(uint256) → 12 campos individuales
    private const string ABI_CHECKPOINTS = """
        [{"inputs":[{"name":"","type":"uint256"}],
          "name":"checkpoints",
          "outputs":[
            {"name":"id",              "type":"uint256"},
            {"name":"loteId",          "type":"uint256"},
            {"name":"actor",           "type":"address"},
            {"name":"tipoCheckpoint",  "type":"string"},
            {"name":"timestamp",       "type":"uint256"},
            {"name":"latitud",         "type":"int256"},
            {"name":"longitud",        "type":"int256"},
            {"name":"ubicacionNombre", "type":"string"},
            {"name":"temperatura",     "type":"int256"},
            {"name":"humedad",         "type":"uint256"},
            {"name":"alertaCadenaFrio","type":"bool"},
            {"name":"notas",           "type":"string"}
          ],
          "stateMutability":"view","type":"function"}]
        """;

    // transferencias(uint256) → 6 campos individuales
    private const string ABI_TRANSFERENCIAS = """
        [{"inputs":[{"name":"","type":"uint256"}],
          "name":"transferencias",
          "outputs":[
            {"name":"id",            "type":"uint256"},
            {"name":"from",          "type":"address"},
            {"name":"to",            "type":"address"},
            {"name":"loteId",        "type":"uint256"},
            {"name":"fechaSolicitud","type":"uint256"},
            {"name":"status",        "type":"uint8"}
          ],
          "stateMutability":"view","type":"function"}]
        """;

    // =========================================================
    //  EVENT DTOs  (Nethereum lee estos desde los logs EVM)
    // =========================================================

    [Event("ActorRegistrado")]
    private class ActorRegistradoEvent : IEventDTO
    {
        [Parameter("address", "actorAddress", 1, true)]
        public string ActorAddress { get; set; } = string.Empty;

        [Parameter("uint8", "role", 2, false)]
        public byte Role { get; set; }

        [Parameter("string", "nombre", 3, false)]
        public string Nombre { get; set; } = string.Empty;
    }

    [Event("ActorAprobado")]
    private class ActorAprobadoEvent : IEventDTO
    {
        [Parameter("address", "actorAddress", 1, true)]
        public string ActorAddress { get; set; } = string.Empty;

        [Parameter("uint8", "role", 2, false)]
        public byte Role { get; set; }
    }

    [Event("LoteCreado")]
    private class LoteCreadoEvent : IEventDTO
    {
        [Parameter("uint256", "loteId",     1, true)]  public BigInteger LoteId    { get; set; }
        [Parameter("address", "fabricante", 2, true)]  public string     Fabricante { get; set; } = string.Empty;
        [Parameter("string",  "tipoQueso",  3, false)] public string     TipoQueso  { get; set; } = string.Empty;
        [Parameter("string",  "ipfsHash",   4, false)] public string     IpfsHash   { get; set; } = string.Empty;
    }

    [Event("CheckpointRegistrado")]
    private class CheckpointRegistradoEvent : IEventDTO
    {
        [Parameter("uint256", "checkpointId",    1, true)]  public BigInteger CheckpointId    { get; set; }
        [Parameter("uint256", "loteId",          2, true)]  public BigInteger LoteId          { get; set; }
        [Parameter("string",  "tipo",            3, false)] public string     Tipo             { get; set; } = string.Empty;
        [Parameter("bool",    "alertaCadenaFrio", 4, false)] public bool       AlertaCadenaFrio { get; set; }
    }

    [Event("TransferenciaCreada")]
    private class TransferenciaCreadaEvent : IEventDTO
    {
        [Parameter("uint256", "transId", 1, true)]  public BigInteger TransId { get; set; }
        [Parameter("address", "from",    2, true)]  public string     From    { get; set; } = string.Empty;
        [Parameter("address", "to",      3, true)]  public string     To      { get; set; } = string.Empty;
        [Parameter("uint256", "loteId",  4, false)] public BigInteger LoteId  { get; set; }
    }

    [Event("TransferenciaAceptada")]
    private class TransferenciaAceptadaEvent : IEventDTO
    {
        [Parameter("uint256", "transId", 1, true)]  public BigInteger TransId { get; set; }
        [Parameter("uint256", "loteId",  2, false)] public BigInteger LoteId  { get; set; }
    }

    // =========================================================
    //  OUTPUT DTOs  — mapean los campos individuales de los getters.
    //  Los índices [Parameter(..., N)] deben coincidir con el orden
    //  de "outputs" en el ABI JSON correspondiente.
    // =========================================================

    [FunctionOutput]
    private class ActorOutput : IFunctionOutputDTO
    {
        [Parameter("uint256", "id",           1)] public BigInteger Id          { get; set; }
        [Parameter("address", "actorAddress", 2)] public string     ActorAddress { get; set; } = string.Empty;
        [Parameter("uint8",   "role",         3)] public int        Role         { get; set; }
        [Parameter("uint8",   "status",       4)] public int        Status       { get; set; }
        [Parameter("string",  "nombre",       5)] public string     Nombre       { get; set; } = string.Empty;
        [Parameter("string",  "ubicacion",    6)] public string     Ubicacion    { get; set; } = string.Empty;
        [Parameter("int256",  "latitud",      7)] public BigInteger Latitud      { get; set; }
        [Parameter("int256",  "longitud",     8)] public BigInteger Longitud     { get; set; }
    }

    [FunctionOutput]
    private class LoteOutput : IFunctionOutputDTO
    {
        [Parameter("uint256", "id",                    1)]  public BigInteger Id                   { get; set; }
        [Parameter("address", "fabricante",            2)]  public string     Fabricante            { get; set; } = string.Empty;
        [Parameter("string",  "tipoQueso",             3)]  public string     TipoQueso             { get; set; } = string.Empty;
        [Parameter("string",  "denominacionOrigen",    4)]  public string     DenominacionOrigen    { get; set; } = string.Empty;
        [Parameter("uint256", "fechaElaboracion",      5)]  public BigInteger FechaElaboracion      { get; set; }
        [Parameter("uint256", "fechaInicioMaduracion", 6)]  public BigInteger FechaInicioMaduracion { get; set; }
        [Parameter("uint256", "fechaCaducidad",        7)]  public BigInteger FechaCaducidad        { get; set; }
        [Parameter("uint256", "cantidadGramos",        8)]  public BigInteger CantidadGramos        { get; set; }
        [Parameter("uint256", "numUnidades",           9)]  public BigInteger NumUnidades           { get; set; }
        [Parameter("int256",  "temperaturaMinReq",    10)]  public BigInteger TemperaturaMinReq     { get; set; }
        [Parameter("int256",  "temperaturaMaxReq",    11)]  public BigInteger TemperaturaMaxReq     { get; set; }
        [Parameter("uint256", "humedadMinReq",        12)]  public BigInteger HumedadMinReq         { get; set; }
        [Parameter("uint256", "humedadMaxReq",        13)]  public BigInteger HumedadMaxReq         { get; set; }
        [Parameter("string",  "ipfsMetadataHash",     14)]  public string     IpfsMetadataHash      { get; set; } = string.Empty;
        [Parameter("string",  "qrUrl",                15)]  public string     QrUrl                 { get; set; } = string.Empty;
        [Parameter("uint8",   "status",               16)]  public int        Status                { get; set; }
        // checkpointIds (uint256[]) no es expuesto por el getter automático de Solidity
    }

    [FunctionOutput]
    private class CheckpointOutput : IFunctionOutputDTO
    {
        [Parameter("uint256", "id",               1)]  public BigInteger Id              { get; set; }
        [Parameter("uint256", "loteId",           2)]  public BigInteger LoteId          { get; set; }
        [Parameter("address", "actor",            3)]  public string     Actor            { get; set; } = string.Empty;
        [Parameter("string",  "tipoCheckpoint",   4)]  public string     TipoCheckpoint   { get; set; } = string.Empty;
        [Parameter("uint256", "timestamp",        5)]  public BigInteger Timestamp        { get; set; }
        [Parameter("int256",  "latitud",          6)]  public BigInteger Latitud          { get; set; }
        [Parameter("int256",  "longitud",         7)]  public BigInteger Longitud         { get; set; }
        [Parameter("string",  "ubicacionNombre",  8)]  public string     UbicacionNombre  { get; set; } = string.Empty;
        [Parameter("int256",  "temperatura",      9)]  public BigInteger Temperatura      { get; set; }
        [Parameter("uint256", "humedad",         10)]  public BigInteger Humedad          { get; set; }
        [Parameter("bool",    "alertaCadenaFrio", 11)] public bool       AlertaCadenaFrio { get; set; }
        [Parameter("string",  "notas",           12)]  public string     Notas            { get; set; } = string.Empty;
    }

    [FunctionOutput]
    private class TransferenciaOutput : IFunctionOutputDTO
    {
        [Parameter("uint256", "id",             1)] public BigInteger Id             { get; set; }
        [Parameter("address", "from",           2)] public string     From           { get; set; } = string.Empty;
        [Parameter("address", "to",             3)] public string     To             { get; set; } = string.Empty;
        [Parameter("uint256", "loteId",         4)] public BigInteger LoteId         { get; set; }
        [Parameter("uint256", "fechaSolicitud", 5)] public BigInteger FechaSolicitud { get; set; }
        [Parameter("uint8",   "status",         6)] public int        Status         { get; set; }
    }

    // =========================================================
    //  CONSTRUCTOR
    // =========================================================

    public SyncService(
        IOptions<BlockchainOptions>   options,
        IDbConnection                 db,
        ILogger<SyncService>          logger)
    {
        _opts   = options.Value;
        _db     = db;
        _logger = logger;
    }

    // =========================================================
    //  ISyncService
    // =========================================================

    public async Task<SyncResultDto> SincronizarAsync(bool reset = false)
    {
        var sw     = Stopwatch.StartNew();
        var result = new SyncResultDto { Reset = reset };
        var web3   = new Web3(_opts.AnvilRpcUrl);
        var addr   = _opts.ContractAddress;

        _logger.LogInformation("=== SyncService iniciando (reset={Reset}) ===", reset);

        if (reset)
        {
            await _db.ExecuteAsync("""
                TRUNCATE TABLE pagos_stripe, transferencias, checkpoints, lotes, actores
                RESTART IDENTITY
                """);
            _logger.LogInformation("TRUNCATE completado");
        }

        result.ActoresSincronizados       = await SincronizarActoresAsync(web3, addr, result);
        var loteMap                        = await SincronizarLotesAsync(web3, addr, result);
        result.CheckpointsSincronizados    = await SincronizarCheckpointsAsync(web3, addr, loteMap, result);
        result.TransferenciasSincronizadas = await SincronizarTransferenciasAsync(web3, addr, loteMap, result);

        sw.Stop();
        result.Duracion = sw.Elapsed;

        _logger.LogInformation(
            "=== Sync completado en {Ms}ms — A={A} L={L} C={C} T={T} Warn={W} ===",
            sw.ElapsedMilliseconds,
            result.ActoresSincronizados, result.LotesSincronizados,
            result.CheckpointsSincronizados, result.TransferenciasSincronizadas,
            result.Advertencias.Count);

        return result;
    }

    // =========================================================
    //  ACTORES
    //  Paso 1: addressToActorId(address) → uint256 actorId
    //  Paso 2: actors(uint256 actorId)   → 8 campos individuales
    // =========================================================

    private async Task<int> SincronizarActoresAsync(Web3 web3, string addr, SyncResultDto result)
    {
        var count      = 0;
        var evHandler  = web3.Eth.GetEvent<ActorRegistradoEvent>(addr);
        var filter     = evHandler.CreateFilterInput(
            BlockParameter.CreateEarliest(), BlockParameter.CreateLatest());
        var events     = await evHandler.GetAllChangesAsync(filter);

        // Funciones del contrato — getters de variables públicas (campos individuales, sin tuple)
        var addressToIdFn = web3.Eth.GetContract(ABI_ADDRESS_TO_ACTOR_ID, addr)
                                    .GetFunction("addressToActorId");
        var actorsFn      = web3.Eth.GetContract(ABI_ACTORS, addr)
                                    .GetFunction("actors");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var ev in events)
        {
            var wallet = ev.Event.ActorAddress;
            if (!seen.Add(wallet)) continue;

            try
            {
                // Paso 1: obtener el actor ID numérico desde la dirección
                var actorId = await addressToIdFn.CallAsync<BigInteger>(wallet);
                if (actorId == BigInteger.Zero)
                {
                    result.Advertencias.Add($"Actor {wallet}: no encontrado en el contrato (id=0)");
                    continue;
                }

                // Paso 2: leer los campos del actor por su ID
                var actor = await actorsFn.CallDeserializingToObjectAsync<ActorOutput>(actorId);

                if (actor.Id == BigInteger.Zero)
                {
                    result.Advertencias.Add($"Actor {wallet}: id=0 desde getter, omitido");
                    continue;
                }

                var latitud  = (double)actor.Latitud  / 1_000_000.0;
                var longitud = (double)actor.Longitud / 1_000_000.0;

                await _db.ExecuteAsync("""
                    INSERT INTO actores
                        (direccion_wallet, nombre, rol, estado, ubicacion, latitud, longitud)
                    VALUES
                        (@wallet, @nombre, @rol, @estado, @ubicacion, @latitud, @longitud)
                    ON CONFLICT (LOWER(direccion_wallet)) DO UPDATE
                        SET nombre      = EXCLUDED.nombre,
                            rol         = EXCLUDED.rol,
                            estado      = EXCLUDED.estado,
                            ubicacion   = EXCLUDED.ubicacion,
                            latitud     = EXCLUDED.latitud,
                            longitud    = EXCLUDED.longitud,
                            fecha_modif = NOW()
                    """,
                    new
                    {
                        wallet,
                        nombre    = actor.Nombre,
                        rol       = actor.Role,
                        estado    = actor.Status,
                        ubicacion = actor.Ubicacion,
                        latitud,
                        longitud
                    });

                count++;
                _logger.LogDebug("Actor ✓ {W} ({N})", wallet[..8], actor.Nombre);
            }
            catch (Exception ex)
            {
                result.Advertencias.Add(
                    $"Error actor {wallet}: {ex.Message[..Math.Min(ex.Message.Length, 120)]}");
                _logger.LogWarning(ex, "Error sincronizando actor {Wallet}", wallet);
            }
        }

        // Asegurar estado Aprobado desde eventos ActorAprobado
        var aprobadoHandler = web3.Eth.GetEvent<ActorAprobadoEvent>(addr);
        var aprobadoFilter  = aprobadoHandler.CreateFilterInput(
            BlockParameter.CreateEarliest(), BlockParameter.CreateLatest());
        var aprobados = await aprobadoHandler.GetAllChangesAsync(aprobadoFilter);

        foreach (var ev in aprobados)
        {
            await _db.ExecuteAsync("""
                UPDATE actores SET estado = 1, fecha_modif = NOW()
                WHERE LOWER(direccion_wallet) = LOWER(@wallet)
                """,
                new { wallet = ev.Event.ActorAddress });
        }

        _logger.LogInformation("Actores: {N} sincronizados, {A} aprobados", count, aprobados.Count);
        return count;
    }

    // =========================================================
    //  LOTES
    //  lotes(uint256 loteId) → 16 campos individuales
    // =========================================================

    private async Task<Dictionary<long, int>> SincronizarLotesAsync(
        Web3 web3, string addr, SyncResultDto result)
    {
        var loteMap   = new Dictionary<long, int>();
        var evHandler = web3.Eth.GetEvent<LoteCreadoEvent>(addr);
        var filter    = evHandler.CreateFilterInput(
            BlockParameter.CreateEarliest(), BlockParameter.CreateLatest());
        var events    = await evHandler.GetAllChangesAsync(filter);

        var lotesFn = web3.Eth.GetContract(ABI_LOTES, addr).GetFunction("lotes");

        foreach (var ev in events)
        {
            var onChainId = (long)ev.Event.LoteId;

            try
            {
                var lote = await lotesFn.CallDeserializingToObjectAsync<LoteOutput>(ev.Event.LoteId);

                var fechaElab       = DateTimeOffset.FromUnixTimeSeconds((long)lote.FechaElaboracion).UtcDateTime;
                var fechaMaduracion = DateTimeOffset.FromUnixTimeSeconds((long)lote.FechaInicioMaduracion).UtcDateTime;
                var fechaCaduc      = DateTimeOffset.FromUnixTimeSeconds((long)lote.FechaCaducidad).UtcDateTime;
                var tempMin         = (double)lote.TemperaturaMinReq / 10.0;
                var tempMax         = (double)lote.TemperaturaMaxReq / 10.0;

                var pgId = await _db.ExecuteScalarAsync<int>("""
                    INSERT INTO lotes (
                        lote_id_on_chain, fabricante_address, tipo_queso, denominacion_origen,
                        fecha_elaboracion, fecha_inicio_maduracion, fecha_caducidad,
                        cantidad_gramos, num_unidades,
                        temp_min_requerida, temp_max_requerida,
                        humedad_min_requerida, humedad_max_requerida,
                        ipfs_metadata_hash, qr_url, estado
                    ) VALUES (
                        @onChainId, @fabricante, @tipoQueso, @denominacion,
                        @fechaElab, @fechaMaduracion, @fechaCaduc,
                        @cantidad, @numUnidades,
                        @tempMin, @tempMax,
                        @humedadMin, @humedadMax,
                        @ipfsHash, @qrUrl, @estado
                    )
                    ON CONFLICT (lote_id_on_chain) DO UPDATE
                        SET fabricante_address       = EXCLUDED.fabricante_address,
                            tipo_queso               = EXCLUDED.tipo_queso,
                            denominacion_origen      = EXCLUDED.denominacion_origen,
                            fecha_elaboracion        = EXCLUDED.fecha_elaboracion,
                            fecha_inicio_maduracion  = EXCLUDED.fecha_inicio_maduracion,
                            fecha_caducidad          = EXCLUDED.fecha_caducidad,
                            cantidad_gramos          = EXCLUDED.cantidad_gramos,
                            num_unidades             = EXCLUDED.num_unidades,
                            temp_min_requerida       = EXCLUDED.temp_min_requerida,
                            temp_max_requerida       = EXCLUDED.temp_max_requerida,
                            humedad_min_requerida    = EXCLUDED.humedad_min_requerida,
                            humedad_max_requerida    = EXCLUDED.humedad_max_requerida,
                            ipfs_metadata_hash       = EXCLUDED.ipfs_metadata_hash,
                            qr_url                   = EXCLUDED.qr_url,
                            estado                   = EXCLUDED.estado
                    RETURNING id
                    """,
                    new
                    {
                        onChainId,
                        fabricante   = lote.Fabricante,
                        tipoQueso    = lote.TipoQueso,
                        denominacion = lote.DenominacionOrigen,
                        fechaElab, fechaMaduracion, fechaCaduc,
                        cantidad     = (long)lote.CantidadGramos,
                        numUnidades  = (long)lote.NumUnidades,
                        tempMin, tempMax,
                        humedadMin   = (long)lote.HumedadMinReq,
                        humedadMax   = (long)lote.HumedadMaxReq,
                        ipfsHash     = lote.IpfsMetadataHash,
                        qrUrl        = lote.QrUrl,
                        estado       = lote.Status
                    });

                loteMap[onChainId] = pgId;
                result.LotesSincronizados++;
                _logger.LogDebug("Lote ✓ onChain={Id} → pg={Pg} ({Tipo})", onChainId, pgId, lote.TipoQueso);
            }
            catch (Exception ex)
            {
                result.Advertencias.Add(
                    $"Error lote {onChainId}: {ex.Message[..Math.Min(ex.Message.Length, 120)]}");
                _logger.LogWarning(ex, "Error sincronizando lote {OnChainId}", onChainId);
            }
        }

        _logger.LogInformation("Lotes: {N} sincronizados", result.LotesSincronizados);
        return loteMap;
    }

    // =========================================================
    //  CHECKPOINTS
    //  checkpoints(uint256 checkpointId) → 12 campos individuales
    // =========================================================

    private async Task<int> SincronizarCheckpointsAsync(
        Web3 web3, string addr,
        Dictionary<long, int> loteMap,
        SyncResultDto result)
    {
        var count     = 0;
        var evHandler = web3.Eth.GetEvent<CheckpointRegistradoEvent>(addr);
        var filter    = evHandler.CreateFilterInput(
            BlockParameter.CreateEarliest(), BlockParameter.CreateLatest());
        var events    = await evHandler.GetAllChangesAsync(filter);
        var cpFn      = web3.Eth.GetContract(ABI_CHECKPOINTS, addr).GetFunction("checkpoints");

        // Limpiar checkpoints de lotes afectados (idempotencia en sync incremental)
        var pgLotes = events
            .Select(e => (long)e.Event.LoteId)
            .Where(id => loteMap.ContainsKey(id))
            .Select(id => loteMap[id])
            .Distinct().ToArray();

        if (pgLotes.Length > 0)
            await _db.ExecuteAsync("DELETE FROM checkpoints WHERE lote_id = ANY(@ids)", new { ids = pgLotes });

        foreach (var ev in events)
        {
            var cpId        = (long)ev.Event.CheckpointId;
            var onChainLote = (long)ev.Event.LoteId;

            if (!loteMap.TryGetValue(onChainLote, out var pgLoteId))
            {
                result.Advertencias.Add($"Checkpoint {cpId}: lote on-chain {onChainLote} no está en PG, omitido");
                continue;
            }

            try
            {
                var cp = await cpFn.CallDeserializingToObjectAsync<CheckpointOutput>(ev.Event.CheckpointId);

                var timestamp   = DateTimeOffset.FromUnixTimeSeconds((long)cp.Timestamp).UtcDateTime;
                var latitud     = (double)cp.Latitud    / 1_000_000.0;
                var longitud    = (double)cp.Longitud   / 1_000_000.0;
                var temperatura = (double)cp.Temperatura / 10.0;

                var actorNombre = await _db.ExecuteScalarAsync<string?>("""
                    SELECT nombre FROM actores WHERE LOWER(direccion_wallet) = LOWER(@address)
                    """, new { address = cp.Actor }) ?? cp.Actor;

                await _db.ExecuteAsync("""
                    INSERT INTO checkpoints (
                        lote_id, actor_address, actor_nombre,
                        tipo_checkpoint, timestamp_evento,
                        latitud, longitud, ubicacion_nombre,
                        temperatura, humedad, alerta_cadena_frio, notas
                    ) VALUES (
                        @loteId, @actor, @actorNombre,
                        @tipo, @timestamp,
                        @latitud, @longitud, @ubicacion,
                        @temperatura, @humedad, @alerta, @notas
                    )
                    """,
                    new
                    {
                        loteId      = pgLoteId,
                        actor       = cp.Actor,
                        actorNombre,
                        tipo        = cp.TipoCheckpoint,
                        timestamp,
                        latitud, longitud,
                        ubicacion   = cp.UbicacionNombre,
                        temperatura,
                        humedad     = (long)cp.Humedad,
                        alerta      = cp.AlertaCadenaFrio,
                        notas       = cp.Notas
                    });

                count++;
                _logger.LogDebug("Checkpoint ✓ {Id} → lote pg={Pg} ({Tipo})", cpId, pgLoteId, cp.TipoCheckpoint);
            }
            catch (Exception ex)
            {
                result.Advertencias.Add(
                    $"Error checkpoint {cpId}: {ex.Message[..Math.Min(ex.Message.Length, 120)]}");
                _logger.LogWarning(ex, "Error sincronizando checkpoint {CpId}", cpId);
            }
        }

        _logger.LogInformation("Checkpoints: {N} sincronizados", count);
        return count;
    }

    // =========================================================
    //  TRANSFERENCIAS
    //  transferencias(uint256 transId) → 6 campos individuales
    // =========================================================

    private async Task<int> SincronizarTransferenciasAsync(
        Web3 web3, string addr,
        Dictionary<long, int> loteMap,
        SyncResultDto result)
    {
        var count    = 0;
        var evHandler = web3.Eth.GetEvent<TransferenciaCreadaEvent>(addr);
        var filter   = evHandler.CreateFilterInput(
            BlockParameter.CreateEarliest(), BlockParameter.CreateLatest());
        var events   = await evHandler.GetAllChangesAsync(filter);
        var transFn  = web3.Eth.GetContract(ABI_TRANSFERENCIAS, addr).GetFunction("transferencias");

        // Limpiar transferencias de lotes afectados (idempotencia)
        var pgLotes = events
            .Select(e => (long)e.Event.LoteId)
            .Where(id => loteMap.ContainsKey(id))
            .Select(id => loteMap[id])
            .Distinct().ToArray();

        if (pgLotes.Length > 0)
            await _db.ExecuteAsync("DELETE FROM transferencias WHERE lote_id = ANY(@ids)", new { ids = pgLotes });

        foreach (var ev in events)
        {
            var transId     = (long)ev.Event.TransId;
            var onChainLote = (long)ev.Event.LoteId;

            if (!loteMap.TryGetValue(onChainLote, out var pgLoteId))
            {
                result.Advertencias.Add($"Transferencia {transId}: lote on-chain {onChainLote} no está en PG, omitida");
                continue;
            }

            try
            {
                var trans = await transFn.CallDeserializingToObjectAsync<TransferenciaOutput>(ev.Event.TransId);

                var fechaSolicitud = DateTimeOffset.FromUnixTimeSeconds((long)trans.FechaSolicitud).UtcDateTime;

                await _db.ExecuteAsync("""
                    INSERT INTO transferencias
                        (lote_id, from_address, to_address, fecha_solicitud, estado)
                    VALUES
                        (@loteId, @from, @to, @fecha, @estado)
                    """,
                    new
                    {
                        loteId = pgLoteId,
                        from   = trans.From,
                        to     = trans.To,
                        fecha  = fechaSolicitud,
                        estado = trans.Status
                    });

                count++;
                _logger.LogDebug("Transferencia ✓ onChain={Id} → lote pg={Pg}", transId, pgLoteId);
            }
            catch (Exception ex)
            {
                result.Advertencias.Add(
                    $"Error transferencia {transId}: {ex.Message[..Math.Min(ex.Message.Length, 120)]}");
                _logger.LogWarning(ex, "Error sincronizando transferencia {TransId}", transId);
            }
        }

        _logger.LogInformation("Transferencias: {N} sincronizadas", count);
        return count;
    }
}
