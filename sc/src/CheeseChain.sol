// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

/// @title CheeseChain
/// @notice Trazabilidad de Quesos Madurados en Blockchain
/// @dev TFM 2 - Máster en Blockchain con IA
///      Flujo: Fabricante → Hub Logístico → Comercio Detallista → Consumidor (QR público)
contract CheeseChain {

    // =========================================================
    //  ENUMS
    // =========================================================

    enum ActorStatus   { Pending, Approved, Rejected, Canceled }
    enum LoteStatus    { Fabricado, EnTransito, EnHub, SalidaHub, EnComercio, Retirado }
    enum TransferStatus { Pending, Accepted, Rejected }
    enum ActorRole     { None, Fabricante, HubLogistico, ComercioDetallista }

    // =========================================================
    //  STRUCTS
    // =========================================================

    struct Actor {
        uint256 id;
        address actorAddress;
        ActorRole role;
        ActorStatus status;
        string nombre;
        string ubicacion;
        int256 latitud;     // GPS × 1e6  (ej: 40416775 = 40.416775°)
        int256 longitud;    // GPS × 1e6
    }

    struct LoteQueso {
        uint256 id;
        address fabricante;
        string tipoQueso;               // "Manchego Curado", "Gouda", "Parmesano"...
        string denominacionOrigen;
        uint256 fechaElaboracion;       // timestamp Unix
        uint256 fechaInicioMaduracion;
        uint256 fechaCaducidad;
        uint256 cantidadGramos;         // Peso total en gramos (sin decimales)
        uint256 numUnidades;
        int256 temperaturaMinReq;       // °C × 10  (ej: 80 = 8.0 °C)
        int256 temperaturaMaxReq;       // °C × 10
        uint256 humedadMinReq;          // % relativa
        uint256 humedadMaxReq;
        string ipfsMetadataHash;        // CID de Pinata: foto + certificados
        string qrUrl;                   // /trazabilidad/{id}
        LoteStatus status;
        uint256[] checkpointIds;
    }

    struct Checkpoint {
        uint256 id;
        uint256 loteId;
        address actor;
        string tipoCheckpoint;  // "Fabricacion" | "SalidaFabrica" | "LlegadaHub" |
                                //  "SalidaHub"  | "LlegadaComercio" | "EnVenta"
        uint256 timestamp;
        int256 latitud;         // GPS × 1e6
        int256 longitud;        // GPS × 1e6
        string ubicacionNombre;
        int256 temperatura;     // °C × 10
        uint256 humedad;        // %
        bool alertaCadenaFrio;
        string notas;
    }

    struct Transferencia {
        uint256 id;
        address from;
        address to;
        uint256 loteId;
        uint256 fechaSolicitud;
        TransferStatus status;
    }

    // =========================================================
    //  ESTADO
    // =========================================================

    address public admin;

    uint256 public nextActorId          = 1;
    uint256 public nextLoteId           = 1;
    uint256 public nextCheckpointId     = 1;
    uint256 public nextTransferenciaId  = 1;

    mapping(uint256 => Actor)           public actors;
    mapping(address => uint256)         public addressToActorId;
    mapping(uint256 => LoteQueso)       public lotes;
    mapping(uint256 => Checkpoint)      public checkpoints;
    mapping(uint256 => Transferencia)   public transferencias;
    mapping(address => uint256[])       public lotesPorActor;
    mapping(address => uint256[])       public transferenciasPorActor;

    // =========================================================
    //  EVENTOS
    // =========================================================

    event ActorRegistrado(address indexed actorAddress, ActorRole role, string nombre);
    event ActorAprobado(address indexed actorAddress, ActorRole role);
    event ActorRechazado(address indexed actorAddress);
    event LoteCreado(uint256 indexed loteId, address indexed fabricante,
                     string tipoQueso, string ipfsHash);
    event CheckpointRegistrado(uint256 indexed checkpointId, uint256 indexed loteId,
                               string tipo, bool alertaCadenaFrio);
    event AlertaCadenaFrio(uint256 indexed loteId, uint256 indexed checkpointId,
                           int256 temperatura, uint256 humedad);
    event TransferenciaCreada(uint256 indexed transId, address indexed from,
                              address indexed to, uint256 loteId);
    event TransferenciaAceptada(uint256 indexed transId, uint256 loteId);
    event TransferenciaRechazada(uint256 indexed transId);

    // =========================================================
    //  MODIFICADORES
    // =========================================================

    modifier soloAdmin() {
        _soloAdmin();
        _;
    }

    modifier soloAprobado() {
        _soloAprobado();
        _;
    }

    function _soloAdmin() internal view {
        require(msg.sender == admin, "Solo el admin puede ejecutar esto");
    }

    function _soloAprobado() internal view {
        uint256 actorId = addressToActorId[msg.sender];
        require(actorId != 0, "Actor no registrado");
        require(actors[actorId].status == ActorStatus.Approved, "Actor no aprobado");
    }

    // =========================================================
    //  CONSTRUCTOR
    // =========================================================

    constructor() {
        admin = msg.sender;
    }

    // =========================================================
    //  GESTIÓN DE ACTORES
    // =========================================================

    /// @notice Registrar como actor (Fabricante, HubLogistico o ComercioDetallista)
    function registrarActor(
        string memory nombre,
        ActorRole role,
        string memory ubicacion,
        int256 latitud,
        int256 longitud
    ) external {
        require(role != ActorRole.None, "Rol invalido");
        require(addressToActorId[msg.sender] == 0, "Ya estas registrado");

        uint256 id = nextActorId++;
        actors[id] = Actor({
            id: id,
            actorAddress: msg.sender,
            role: role,
            status: ActorStatus.Pending,
            nombre: nombre,
            ubicacion: ubicacion,
            latitud: latitud,
            longitud: longitud
        });
        addressToActorId[msg.sender] = id;

        emit ActorRegistrado(msg.sender, role, nombre);
    }

    function aprobarActor(address actorAddress) external soloAdmin {
        uint256 id = addressToActorId[actorAddress];
        require(id != 0, "Actor no encontrado");
        actors[id].status = ActorStatus.Approved;
        emit ActorAprobado(actorAddress, actors[id].role);
    }

    function rechazarActor(address actorAddress) external soloAdmin {
        uint256 id = addressToActorId[actorAddress];
        require(id != 0, "Actor no encontrado");
        actors[id].status = ActorStatus.Rejected;
        emit ActorRechazado(actorAddress);
    }

    function getActor(address actorAddress) external view returns (Actor memory) {
        return actors[addressToActorId[actorAddress]];
    }

    function esAdmin(address addr) external view returns (bool) {
        return addr == admin;
    }

    // =========================================================
    //  GESTIÓN DE LOTES
    // =========================================================

    /// @notice Solo el Fabricante aprobado puede crear lotes
    function crearLote(
        string memory tipoQueso,
        string memory denominacionOrigen,
        uint256 fechaElaboracion,
        uint256 fechaInicioMaduracion,
        uint256 fechaCaducidad,
        uint256 cantidadGramos,
        uint256 numUnidades,
        int256 tempMinReq,
        int256 tempMaxReq,
        uint256 humedadMinReq,
        uint256 humedadMaxReq,
        string memory ipfsMetadataHash
    ) external soloAprobado returns (uint256) {
        uint256 actorId = addressToActorId[msg.sender];
        require(actors[actorId].role == ActorRole.Fabricante, "Solo el Fabricante puede crear lotes");

        uint256 id = nextLoteId++;
        LoteQueso storage lote = lotes[id];
        lote.id = id;
        lote.fabricante = msg.sender;
        lote.tipoQueso = tipoQueso;
        lote.denominacionOrigen = denominacionOrigen;
        lote.fechaElaboracion = fechaElaboracion;
        lote.fechaInicioMaduracion = fechaInicioMaduracion;
        lote.fechaCaducidad = fechaCaducidad;
        lote.cantidadGramos = cantidadGramos;
        lote.numUnidades = numUnidades;
        lote.temperaturaMinReq = tempMinReq;
        lote.temperaturaMaxReq = tempMaxReq;
        lote.humedadMinReq = humedadMinReq;
        lote.humedadMaxReq = humedadMaxReq;
        lote.ipfsMetadataHash = ipfsMetadataHash;
        lote.qrUrl = string(abi.encodePacked("/trazabilidad/", _uint2str(id)));
        lote.status = LoteStatus.Fabricado;

        lotesPorActor[msg.sender].push(id);

        emit LoteCreado(id, msg.sender, tipoQueso, ipfsMetadataHash);
        return id;
    }

    function getLote(uint256 loteId) external view returns (LoteQueso memory) {
        return lotes[loteId];
    }

    function getLotesPorActor(address actorAddress) external view returns (uint256[] memory) {
        return lotesPorActor[actorAddress];
    }

    // =========================================================
    //  GESTIÓN DE CHECKPOINTS
    // =========================================================

    function registrarCheckpoint(
        uint256 loteId,
        string memory tipoCheckpoint,
        int256 latitud,
        int256 longitud,
        string memory ubicacionNombre,
        int256 temperatura,
        uint256 humedad,
        string memory notas
    ) external soloAprobado returns (uint256) {
        LoteQueso storage lote = lotes[loteId];
        require(lote.id != 0, "Lote no existe");

        bool alerta = (temperatura < lote.temperaturaMinReq ||
                       temperatura > lote.temperaturaMaxReq ||
                       humedad < lote.humedadMinReq ||
                       humedad > lote.humedadMaxReq);

        uint256 id = nextCheckpointId++;
        checkpoints[id] = Checkpoint({
            id: id,
            loteId: loteId,
            actor: msg.sender,
            tipoCheckpoint: tipoCheckpoint,
            timestamp: block.timestamp,
            latitud: latitud,
            longitud: longitud,
            ubicacionNombre: ubicacionNombre,
            temperatura: temperatura,
            humedad: humedad,
            alertaCadenaFrio: alerta,
            notas: notas
        });
        lotes[loteId].checkpointIds.push(id);

        emit CheckpointRegistrado(id, loteId, tipoCheckpoint, alerta);
        if (alerta) {
            emit AlertaCadenaFrio(loteId, id, temperatura, humedad);
        }
        return id;
    }

    function getCheckpoint(uint256 checkpointId) external view returns (Checkpoint memory) {
        return checkpoints[checkpointId];
    }

    function getCheckpointsDeLote(uint256 loteId) external view returns (uint256[] memory) {
        return lotes[loteId].checkpointIds;
    }

    // =========================================================
    //  GESTIÓN DE TRANSFERENCIAS
    // =========================================================

    function crearTransferencia(address to, uint256 loteId) external soloAprobado {
        LoteQueso storage lote = lotes[loteId];
        require(lote.id != 0, "Lote no existe");
        require(lote.fabricante == msg.sender || _esPropietarioActual(loteId, msg.sender),
                "No eres propietario del lote");

        uint256 actorFromId = addressToActorId[msg.sender];
        uint256 actorToId   = addressToActorId[to];
        require(actorToId != 0, "Destinatario no registrado");
        require(actors[actorToId].status == ActorStatus.Approved, "Destinatario no aprobado");

        // Validar flujo: Fabricante→Hub, Hub→Comercio únicamente
        ActorRole roleFrom = actors[actorFromId].role;
        ActorRole roleTo   = actors[actorToId].role;
        require(
            (roleFrom == ActorRole.Fabricante       && roleTo == ActorRole.HubLogistico) ||
            (roleFrom == ActorRole.HubLogistico     && roleTo == ActorRole.ComercioDetallista),
            "Transferencia invalida: solo Fabricante->Hub o Hub->Comercio"
        );

        uint256 id = nextTransferenciaId++;
        transferencias[id] = Transferencia({
            id: id,
            from: msg.sender,
            to: to,
            loteId: loteId,
            fechaSolicitud: block.timestamp,
            status: TransferStatus.Pending
        });
        transferenciasPorActor[msg.sender].push(id);
        transferenciasPorActor[to].push(id);

        emit TransferenciaCreada(id, msg.sender, to, loteId);
    }

    function aceptarTransferencia(uint256 transId) external soloAprobado {
        Transferencia storage t = transferencias[transId];
        require(t.id != 0, "Transferencia no existe");
        require(t.to == msg.sender, "No eres el destinatario");
        require(t.status == TransferStatus.Pending, "Transferencia no pendiente");

        t.status = TransferStatus.Accepted;

        // Actualizar estado del lote
        uint256 actorToId = addressToActorId[msg.sender];
        ActorRole roleTo  = actors[actorToId].role;
        if (roleTo == ActorRole.HubLogistico) {
            lotes[t.loteId].status = LoteStatus.EnHub;
        } else if (roleTo == ActorRole.ComercioDetallista) {
            lotes[t.loteId].status = LoteStatus.EnComercio;
        }

        lotesPorActor[msg.sender].push(t.loteId);

        emit TransferenciaAceptada(transId, t.loteId);
    }

    function rechazarTransferencia(uint256 transId) external soloAprobado {
        Transferencia storage t = transferencias[transId];
        require(t.id != 0, "Transferencia no existe");
        require(t.to == msg.sender, "No eres el destinatario");
        require(t.status == TransferStatus.Pending, "Transferencia no pendiente");

        t.status = TransferStatus.Rejected;
        emit TransferenciaRechazada(transId);
    }

    function getTransferencia(uint256 transId) external view returns (Transferencia memory) {
        return transferencias[transId];
    }

    function getTransferenciasPorActor(address actorAddress) external view returns (uint256[] memory) {
        return transferenciasPorActor[actorAddress];
    }

    // =========================================================
    //  HELPERS INTERNOS
    // =========================================================

    function _esPropietarioActual(uint256 loteId, address addr) internal view returns (bool) {
        uint256[] memory ids = lotesPorActor[addr];
        for (uint256 i = 0; i < ids.length; i++) {
            if (ids[i] == loteId) return true;
        }
        return false;
    }

    function _uint2str(uint256 _i) internal pure returns (string memory) {
        if (_i == 0) return "0";
        uint256 j = _i;
        uint256 len;
        while (j != 0) { len++; j /= 10; }
        bytes memory bstr = new bytes(len);
        uint256 k = len;
        // forge-lint: disable-next-line(unsafe-typecast)
        // casting a uint8 is safe: 48 + (_i % 10) is always in [48,57]
        while (_i != 0) { k--; bstr[k] = bytes1(uint8(48 + _i % 10)); _i /= 10; }
        return string(bstr);
    }
}
