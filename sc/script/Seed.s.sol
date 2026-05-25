// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import {Script, console} from "forge-std/Script.sol";
import {CheeseChain} from "../src/CheeseChain.sol";

/// @title Seed Script — CheeseChain
/// @notice Siembra el contrato con actores, lotes, checkpoints y transferencias de prueba.
///         Ejecutar DESPUÉS de Deploy.s.sol con el contrato ya desplegado en Anvil.
///
/// @dev Uso:
///      forge script script/Seed.s.sol --rpc-url http://localhost:8545 --broadcast
///
///      Esto registra y aprueba 3 actores (Fabricante, Hub, Comercio),
///      crea 2 lotes de queso con checkpoints y una transferencia Fabricante→Hub.
contract SeedScript is Script {

    // ── Dirección del contrato desplegado ─────────────────────────────────────
    // Determinística: keccak256(rlp(admin_address, nonce=0))
    address constant CONTRACT = 0x5FbDB2315678afecb367f032d93F642f64180aa3;

    // ── Cuentas Anvil (hardcoded para desarrollo local) ───────────────────────
    // Account #0 — Admin / Deployer
    uint256 constant PK_ADMIN      = 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80;
    address constant ADMIN         = 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266;

    // Account #1 — Fabricante: Quesería Valles del Narcea S.L.
    uint256 constant PK_FABRICANTE = 0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d;
    address constant FABRICANTE    = 0x70997970C51812dc3A010C7d01b50e0d17dc79C8;

    // Account #2 — Hub Logístico: FrigoLogística Centro S.L.
    uint256 constant PK_HUB        = 0x5de4111afa1a4b94908f83103eb1f1706367c2e68ca870fc3fb9a804cdab365a;
    address constant HUB           = 0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC;

    // Account #3 — Comercio Detallista: Delicatessen Can Pep
    uint256 constant PK_COMERCIO   = 0x7c852118294e51e653712a81e05800f419141751be58f605c371e15141b007a6;
    address constant COMERCIO      = 0x90F79bf6EB2c4f870365E785982E1f101E93b906;

    function run() external {
        CheeseChain cc = CheeseChain(CONTRACT);

        console.log("=== CheeseChain SEED ===");
        console.log("Contrato:", CONTRACT);
        console.log("Admin:   ", ADMIN);

        // ── PASO 1: Cada actor se registra desde su propia wallet ─────────────
        // El contrato usa msg.sender — cada actor firma su propia transacción

        vm.startBroadcast(PK_FABRICANTE);
        cc.registrarActor(
            "Queseria Valles del Narcea S.L.",
            CheeseChain.ActorRole.Fabricante,
            "Cangas del Narcea, Asturias, Espana",
            43163500,   // 43.1635 × 1e6
            -6544100    // -6.5441 × 1e6
        );
        console.log("Fabricante registrado:", FABRICANTE);
        vm.stopBroadcast();

        vm.startBroadcast(PK_HUB);
        cc.registrarActor(
            "FrigoLogistica Centro S.L.",
            CheeseChain.ActorRole.HubLogistico,
            "Mercamadrid, Madrid, Espana",
            40376400,   // 40.3764 × 1e6
            -3652300    // -3.6523 × 1e6
        );
        console.log("Hub Logistico registrado:", HUB);
        vm.stopBroadcast();

        vm.startBroadcast(PK_COMERCIO);
        cc.registrarActor(
            "Delicatessen Can Pep",
            CheeseChain.ActorRole.ComercioDetallista,
            "Born, Barcelona, Espana",
            41385100,   // 41.3851 × 1e6
            2173400     //  2.1734 × 1e6
        );
        console.log("Comercio registrado:", COMERCIO);
        vm.stopBroadcast();

        // ── PASO 2: Admin aprueba los 3 actores ──────────────────────────────
        vm.startBroadcast(PK_ADMIN);
        cc.aprobarActor(FABRICANTE);
        console.log("Fabricante aprobado");
        cc.aprobarActor(HUB);
        console.log("Hub aprobado");
        cc.aprobarActor(COMERCIO);
        console.log("Comercio aprobado");
        vm.stopBroadcast();

        // ── PASO 3: Fabricante crea 2 lotes de queso ─────────────────────────
        vm.startBroadcast(PK_FABRICANTE);

        uint256 lote1Id = cc.crearLote(
            "Manchego Curado D.O.P.",
            "Denominacion de Origen Protegida La Mancha",
            block.timestamp - 180 days,   // elaborado hace 6 meses
            block.timestamp - 175 days,   // inicio maduración
            block.timestamp + 185 days,   // caducidad en ~6 meses
            25000,                         // 25 kg en gramos
            50,                            // 50 unidades (500g c/u)
            40,                            //  4.0 °C mínimo (×10)
            80,                            //  8.0 °C máximo (×10)
            80,                            // 80% humedad mínima
            95,                            // 95% humedad máxima
            "QmManchegoCuradoIPFShash12345"
        );
        console.log("Lote 1 creado - Manchego Curado. ID:", lote1Id);

        uint256 lote2Id = cc.crearLote(
            "Queso Cabrales Azul",
            "Denominacion de Origen Protegida Cabrales",
            block.timestamp - 90 days,
            block.timestamp - 88 days,
            block.timestamp + 270 days,
            15000,
            30,
            20,    // 2.0 °C mínimo
            60,    // 6.0 °C máximo
            85,
            98,
            "QmCabralesAzulIPFShash67890"
        );
        console.log("Lote 2 creado - Cabrales Azul. ID:", lote2Id);

        // Checkpoint inicial del fabricante en lote 1
        cc.registrarCheckpoint(
            lote1Id,
            "Fabricacion",
            43163500, -6544100,
            "Fabrica Valles del Narcea - Sala de Maduracion",
            55,    // 5.5 °C
            88,    // 88% humedad
            "Lote iniciado. Control de calidad OK. pH 5.2."
        );

        // Checkpoint salida fábrica lote 1
        cc.registrarCheckpoint(
            lote1Id,
            "SalidaFabrica",
            43163500, -6544100,
            "Muelle de carga Valles del Narcea",
            60,    // 6.0 °C
            85,
            "Embalado y precintado. Temperatura transporte programada 6C."
        );

        // Checkpoint inicial lote 2
        cc.registrarCheckpoint(
            lote2Id,
            "Fabricacion",
            43163500, -6544100,
            "Cueva de maduracion Narcea",
            35,    // 3.5 °C
            92,
            "Cabrales en cueva. Volteo manual cada 48h."
        );

        vm.stopBroadcast();

        // ── PASO 4: Hub registra llegada del lote 1 ───────────────────────────
        vm.startBroadcast(PK_HUB);
        cc.registrarCheckpoint(
            lote1Id,
            "LlegadaHub",
            40376400, -3652300,
            "Camara frigorifica Mercamadrid - Nave B",
            58,    // 5.8 °C
            87,
            "Recepcion correcta. Precintos intactos. Temperatura OK."
        );
        vm.stopBroadcast();

        // ── PASO 5: Fabricante inicia transferencia lote 1 → Hub ─────────────
        vm.startBroadcast(PK_FABRICANTE);
        cc.crearTransferencia(HUB, lote1Id);
        console.log("Transferencia Lote 1: Fabricante -> Hub creada");
        vm.stopBroadcast();

        // ── PASO 6: Hub acepta la transferencia ───────────────────────────────
        vm.startBroadcast(PK_HUB);
        cc.aceptarTransferencia(1); // transferencia ID 1
        console.log("Transferencia Lote 1 aceptada por Hub");
        vm.stopBroadcast();

        console.log("");
        console.log("=== SEED COMPLETADO ===");
        console.log("Actores:        3 (1 Fabricante, 1 Hub, 1 Comercio)");
        console.log("Lotes:          2 (Manchego Curado, Cabrales Azul)");
        console.log("Checkpoints:    4 (3 en Lote 1, 1 en Lote 2)");
        console.log("Transferencias: 1 (Lote 1: Fabricante -> Hub, Aceptada)");
        console.log("");
        console.log("Ejecuta ahora: POST /api/v1/seed/sync en Scalar");
    }
}
