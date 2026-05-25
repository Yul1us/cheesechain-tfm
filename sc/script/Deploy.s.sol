// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import {Script, console} from "forge-std/Script.sol";
import {CheeseChain} from "../src/CheeseChain.sol";

contract DeployScript is Script {

    // ── Cuentas Anvil (hardcoded para desarrollo local) ───────────────────────
    // Account #0 — Admin / Deployer
    uint256 constant PK_ADMIN  = 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80;
    address constant ADMIN     = 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266;
    // Account #1 - Fabricante
    address constant FABRICANTE = 0x70997970C51812dc3A010C7d01b50e0d17dc79C8;
    // Account #2 - Hub Logístico
    address constant HUB       = 0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC;
    // Account #3 - Comercio Detallista
    address constant RETAIL    = 0x90F79bf6EB2c4f870365E785982E1f101E93b906;
    // Consumer: NO tiene wallet — accede vía QR público sin MetaMask

    function run() external {
        // Firma con la private key del Admin (cuenta #0 de Anvil).
        // El contrato queda en la dirección determinista:
        // keccak256(rlp(0xf39F..., nonce=0)) = 0x5FbDB2315678afecb367f032d93F642f64180aa3
        vm.startBroadcast(PK_ADMIN);

        CheeseChain cheeseChain = new CheeseChain();

        console.log("=== CheeseChain desplegado ===");
        console.log("Contrato: ", address(cheeseChain));
        console.log("Admin:    ", cheeseChain.admin());
        console.log("---");
        console.log("Cuenta #0 Admin:      ", ADMIN);
        console.log("Cuenta #1 Fabricante: ", FABRICANTE);
        console.log("Cuenta #2 Hub:        ", HUB);
        console.log("Cuenta #3 Retail:     ", RETAIL);
        console.log("Consumer:             sin wallet (acceso QR publico)");

        vm.stopBroadcast();
    }
}
