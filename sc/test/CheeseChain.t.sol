// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import {Test, console} from "forge-std/Test.sol";
import {CheeseChain} from "../src/CheeseChain.sol";

contract CheeseChainTest is Test {

    CheeseChain public cc;

    // Cuentas del proyecto (mismas que Anvil)
    address admin     = address(0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266);
    address fabricante = address(0x70997970C51812dc3A010C7d01b50e0d17dc79C8);
    address hub       = address(0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC);
    address retail    = address(0x90F79bf6EB2c4f870365E785982E1f101E93b906);
    // consumer: no tiene address — accede por QR público

    // Datos de prueba para un Manchego Curado DOP
    string constant TIPO_QUESO  = "Manchego Curado DOP";
    string constant DOP         = "La Mancha";
    int256 constant TEMP_MIN    = 80;  // 8.0 °C × 10
    int256 constant TEMP_MAX    = 120; // 12.0 °C × 10
    uint256 constant HUM_MIN    = 80;
    uint256 constant HUM_MAX    = 85;
    string constant IPFS_HASH   = "QmTest1234567890abcdef";

    function setUp() public {
        vm.prank(admin);
        cc = new CheeseChain();

        // Registrar actores
        vm.prank(fabricante);
        cc.registrarActor("Queseria El Pastor", CheeseChain.ActorRole.Fabricante,
                          "Ciudad Real", 38916775, -3704790);

        vm.prank(hub);
        cc.registrarActor("Mercasa Madrid", CheeseChain.ActorRole.HubLogistico,
                          "Madrid", 40416775, -3703790);

        vm.prank(retail);
        cc.registrarActor("Quesos Premium SL", CheeseChain.ActorRole.ComercioDetallista,
                          "Madrid Centro", 40416000, -3700000);

        // Admin aprueba todos
        vm.startPrank(admin);
        cc.aprobarActor(fabricante);
        cc.aprobarActor(hub);
        cc.aprobarActor(retail);
        vm.stopPrank();
    }

    // =========================================================
    //  TESTS DE ACTORES
    // =========================================================

    function testRegistrarFabricante() public view {
        CheeseChain.Actor memory actor = cc.getActor(fabricante);
        assertEq(actor.nombre, "Queseria El Pastor");
        assertEq(uint(actor.role), uint(CheeseChain.ActorRole.Fabricante));
        assertEq(uint(actor.status), uint(CheeseChain.ActorStatus.Approved));
    }

    function testRegistrarHubLogistico() public view {
        CheeseChain.Actor memory actor = cc.getActor(hub);
        assertEq(uint(actor.role), uint(CheeseChain.ActorRole.HubLogistico));
    }

    function testRegistrarComercioDetallista() public view {
        CheeseChain.Actor memory actor = cc.getActor(retail);
        assertEq(uint(actor.role), uint(CheeseChain.ActorRole.ComercioDetallista));
    }

    function testActorNoAprobadoNoPuedeCrearLote() public {
        address nuevoFab = makeAddr("nuevoFabricante");
        vm.prank(nuevoFab);
        cc.registrarActor("Queseria Nueva", CheeseChain.ActorRole.Fabricante,
                          "Toledo", 39860000, -4020000);
        // Sin aprobar — debe revertir
        vm.prank(nuevoFab);
        vm.expectRevert("Actor no aprobado");
        cc.crearLote(TIPO_QUESO, DOP, block.timestamp, block.timestamp,
                     block.timestamp + 180 days, 50000, 20,
                     TEMP_MIN, TEMP_MAX, HUM_MIN, HUM_MAX, IPFS_HASH);
    }

    function testSoloAdminPuedeAprobar() public {
        address intruso = makeAddr("intruso");
        vm.prank(intruso);
        vm.expectRevert("Solo el admin puede ejecutar esto");
        cc.aprobarActor(fabricante);
    }

    // =========================================================
    //  TESTS DE LOTES
    // =========================================================

    function _crearLote() internal returns (uint256) {
        vm.prank(fabricante);
        return cc.crearLote(
            TIPO_QUESO, DOP,
            block.timestamp,
            block.timestamp,
            block.timestamp + 180 days,
            50000, 20,
            TEMP_MIN, TEMP_MAX, HUM_MIN, HUM_MAX,
            IPFS_HASH
        );
    }

    function testCrearLoteManchego() public {
        uint256 id = _crearLote();
        CheeseChain.LoteQueso memory lote = cc.getLote(id);
        assertEq(lote.tipoQueso, TIPO_QUESO);
        assertEq(lote.denominacionOrigen, DOP);
        assertEq(lote.ipfsMetadataHash, IPFS_HASH);
        assertEq(uint(lote.status), uint(CheeseChain.LoteStatus.Fabricado));
    }

    function testSoloFabricanteCrearLote() public {
        vm.prank(hub);
        vm.expectRevert("Solo el Fabricante puede crear lotes");
        cc.crearLote(TIPO_QUESO, DOP, block.timestamp, block.timestamp,
                     block.timestamp + 180 days, 50000, 20,
                     TEMP_MIN, TEMP_MAX, HUM_MIN, HUM_MAX, IPFS_HASH);
    }

    function testQrUrlGenerado() public {
        uint256 id = _crearLote();
        CheeseChain.LoteQueso memory lote = cc.getLote(id);
        assertEq(lote.qrUrl, "/trazabilidad/1");
    }

    // =========================================================
    //  TESTS DE CHECKPOINTS Y CADENA DE FRIO
    // =========================================================

    function testCheckpointDentroDeLimites() public {
        uint256 loteId = _crearLote();
        vm.prank(fabricante);
        uint256 cpId = cc.registrarCheckpoint(
            loteId, "Fabricacion",
            38916775, -3704790, "Ciudad Real",
            100, 82,  // 10.0 °C, 82% — dentro del rango
            "Inicio de maduracion"
        );
        CheeseChain.Checkpoint memory cp = cc.getCheckpoint(cpId);
        assertFalse(cp.alertaCadenaFrio);
    }

    function testAlertaCadenaFrioTemperaturaAlta() public {
        uint256 loteId = _crearLote();
        vm.prank(hub);
        // Temperatura 15.0 °C (150 × 10) — mayor que el máximo de 12.0 °C (120)
        vm.expectEmit(false, false, false, false);
        emit CheeseChain.AlertaCadenaFrio(loteId, 0, 150, 82);
        cc.registrarCheckpoint(
            loteId, "LlegadaHub",
            40416775, -3703790, "Mercasa Madrid",
            150, 82, "ALERTA: temperatura elevada"
        );
    }

    function testAlertaCadenaFrioTemperaturaBaja() public {
        uint256 loteId = _crearLote();
        vm.prank(hub);
        uint256 cpId = cc.registrarCheckpoint(
            loteId, "LlegadaHub",
            40416775, -3703790, "Mercasa Madrid",
            20, 82, // 2.0 °C — menor que el mínimo de 8.0 °C
            "Temperatura baja detectada"
        );
        CheeseChain.Checkpoint memory cp = cc.getCheckpoint(cpId);
        assertTrue(cp.alertaCadenaFrio);
    }

    function testAlertaHumedadFueraDeRango() public {
        uint256 loteId = _crearLote();
        vm.prank(hub);
        uint256 cpId = cc.registrarCheckpoint(
            loteId, "LlegadaHub",
            40416775, -3703790, "Mercasa Madrid",
            100, 70, // humedad 70% — menor que min 80%
            "Humedad baja"
        );
        CheeseChain.Checkpoint memory cp = cc.getCheckpoint(cpId);
        assertTrue(cp.alertaCadenaFrio);
    }

    // =========================================================
    //  TESTS DE TRANSFERENCIAS
    // =========================================================

    function testTransferenciaFabricanteAHub() public {
        uint256 loteId = _crearLote();
        vm.prank(fabricante);
        cc.crearTransferencia(hub, loteId);

        uint256[] memory trans = cc.getTransferenciasPorActor(fabricante);
        assertEq(trans.length, 1);

        vm.prank(hub);
        cc.aceptarTransferencia(trans[0]);

        CheeseChain.LoteQueso memory lote = cc.getLote(loteId);
        assertEq(uint(lote.status), uint(CheeseChain.LoteStatus.EnHub));
    }

    function testTransferenciaHubAComercio() public {
        uint256 loteId = _crearLote();

        vm.prank(fabricante);
        cc.crearTransferencia(hub, loteId);
        vm.prank(hub);
        cc.aceptarTransferencia(1);

        vm.prank(hub);
        cc.crearTransferencia(retail, loteId);
        vm.prank(retail);
        cc.aceptarTransferencia(2);

        CheeseChain.LoteQueso memory lote = cc.getLote(loteId);
        assertEq(uint(lote.status), uint(CheeseChain.LoteStatus.EnComercio));
    }

    function testFabricanteNoPuedeIrDirectoAComercio() public {
        uint256 loteId = _crearLote();
        vm.prank(fabricante);
        vm.expectRevert("Transferencia invalida: solo Fabricante->Hub o Hub->Comercio");
        cc.crearTransferencia(retail, loteId);
    }

    function testRechazarTransferencia() public {
        uint256 loteId = _crearLote();
        vm.prank(fabricante);
        cc.crearTransferencia(hub, loteId);

        vm.prank(hub);
        cc.rechazarTransferencia(1);

        CheeseChain.Transferencia memory t = cc.getTransferencia(1);
        assertEq(uint(t.status), uint(CheeseChain.TransferStatus.Rejected));
    }

    // =========================================================
    //  TEST DE FLUJO COMPLETO
    // =========================================================

    function testFlujoCadenaQueseraCompleto() public {
        // 1. Fabricante crea lote
        uint256 loteId = _crearLote();

        // 2. Checkpoint fabricación
        vm.prank(fabricante);
        cc.registrarCheckpoint(loteId, "Fabricacion", 38916775, -3704790,
                               "Ciudad Real", 100, 82, "Inicio");

        // 3. Fabricante transfiere a Hub
        vm.prank(fabricante);
        cc.crearTransferencia(hub, loteId);
        vm.prank(hub);
        cc.aceptarTransferencia(1);

        // 4. Checkpoint llegada hub
        vm.prank(hub);
        cc.registrarCheckpoint(loteId, "LlegadaHub", 40416775, -3703790,
                               "Mercasa Madrid", 95, 83, "Recepcion correcta");

        // 5. Hub transfiere a Comercio
        vm.prank(hub);
        cc.crearTransferencia(retail, loteId);
        vm.prank(retail);
        cc.aceptarTransferencia(2);

        // 6. Checkpoint llegada comercio
        vm.prank(retail);
        cc.registrarCheckpoint(loteId, "LlegadaComercio", 40416000, -3700000,
                               "Quesos Premium SL - Madrid", 90, 81, "QR generado");

        // Verificar estado final
        CheeseChain.LoteQueso memory lote = cc.getLote(loteId);
        assertEq(uint(lote.status), uint(CheeseChain.LoteStatus.EnComercio));
        assertEq(lote.checkpointIds.length, 3);

        console.log("Flujo completo OK - loteId:", loteId);
        console.log("QR URL:", lote.qrUrl);
    }
}
