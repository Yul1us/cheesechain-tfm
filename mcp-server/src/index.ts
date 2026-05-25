#!/usr/bin/env node
/**
 * CheeseChain MCP Server
 * Envuelve los CLIs de Foundry: anvil, forge, cast
 * Para usar con Claude Desktop / Claude Code
 *
 * TFM 2 - Objetivo IA: Construcción de MCP que envuelva los CLIs de Foundry
 */

import { Server } from "@modelcontextprotocol/sdk/server/index.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { CallToolRequestSchema, ListToolsRequestSchema } from "@modelcontextprotocol/sdk/types.js";
import { exec } from "child_process";
import { promisify } from "util";

const execAsync = promisify(exec);
const ANVIL_RPC = "http://localhost:8545";

const server = new Server(
    { name: "cheesechain-foundry-mcp", version: "1.0.0" },
    { capabilities: { tools: {} } }
);

// =========================================================
//  LISTADO DE HERRAMIENTAS
// =========================================================
server.setRequestHandler(ListToolsRequestSchema, async () => ({
    tools: [
        {
            name: "forge_build",
            description: "Compila los smart contracts del proyecto CheeseChain",
            inputSchema: { type: "object", properties: {} }
        },
        {
            name: "forge_test",
            description: "Ejecuta los tests unitarios de CheeseChain con Foundry",
            inputSchema: {
                type: "object",
                properties: {
                    filter: { type: "string", description: "Filtro de test (ej: testCrearLote)" },
                    verbose: { type: "boolean", description: "Mostrar traza detallada (-vvv)" }
                }
            }
        },
        {
            name: "forge_deploy",
            description: "Despliega CheeseChain en Anvil local",
            inputSchema: {
                type: "object",
                properties: {
                    privateKey: { type: "string", description: "Private key del admin de Anvil" }
                },
                required: ["privateKey"]
            }
        },
        {
            name: "anvil_start",
            description: "Inicia el nodo Anvil local (blockchain de desarrollo)",
            inputSchema: { type: "object", properties: {} }
        },
        {
            name: "cast_balance",
            description: "Consulta el balance ETH de una dirección en Anvil",
            inputSchema: {
                type: "object",
                properties: {
                    address: { type: "string", description: "Dirección Ethereum a consultar" }
                },
                required: ["address"]
            }
        },
        {
            name: "cast_call",
            description: "Llama a una función view del contrato CheeseChain",
            inputSchema: {
                type: "object",
                properties: {
                    contractAddress: { type: "string" },
                    signature: { type: "string", description: "Ej: getLote(uint256)" },
                    args: { type: "string", description: "Argumentos separados por espacio" }
                },
                required: ["contractAddress", "signature"]
            }
        },
        {
            name: "forge_coverage",
            description: "Genera reporte de cobertura de tests",
            inputSchema: { type: "object", properties: {} }
        },
        {
            name: "forge_seed",
            description: "Ejecuta Seed.s.sol para sembrar datos de demo en Anvil (lotes, checkpoints, actores)",
            inputSchema: {
                type: "object",
                properties: {
                    privateKey: { type: "string", description: "Private key del admin (opcional, usa Anvil #0 por defecto)" }
                }
            }
        },
        {
            name: "anvil_accounts",
            description: "Lista las 10 cuentas pre-financiadas de Anvil con sus saldos",
            inputSchema: { type: "object", properties: {} }
        },
        {
            name: "cast_send",
            description: "Envía una transacción al contrato CheeseChain (función de escritura)",
            inputSchema: {
                type: "object",
                properties: {
                    contractAddress: { type: "string", description: "Dirección del contrato" },
                    signature: { type: "string", description: "Firma de la función, ej: aprobarActor(address)" },
                    args: { type: "string", description: "Argumentos de la llamada" },
                    privateKey: { type: "string", description: "Private key del firmante" }
                },
                required: ["contractAddress", "signature", "privateKey"]
            }
        },
        {
            name: "forge_snapshot",
            description: "Toma una instantánea del estado de gas de los tests",
            inputSchema: { type: "object", properties: {} }
        }
    ]
}));

// =========================================================
//  MANEJADOR DE HERRAMIENTAS
// =========================================================
server.setRequestHandler(CallToolRequestSchema, async (request) => {
    const { name, arguments: args } = request.params;

    try {
        switch (name) {
            case "forge_build": {
                const { stdout, stderr } = await execAsync("forge build", { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "forge_test": {
                const filter  = args?.filter  ? `--match-test ${args.filter}` : "";
                const verbose = args?.verbose  ? "-vvv" : "";
                const cmd     = `forge test ${filter} ${verbose} --rpc-url ${ANVIL_RPC}`.trim();
                const { stdout, stderr } = await execAsync(cmd, { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "forge_deploy": {
                const pk  = args?.privateKey as string;
                const cmd = `forge script script/Deploy.s.sol --rpc-url ${ANVIL_RPC} --private-key ${pk} --broadcast`;
                const { stdout, stderr } = await execAsync(cmd, { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "anvil_start": {
                // Arranca anvil en background; devuelve las cuentas
                const { stdout } = await execAsync("anvil --print-accounts 2>&1 | head -60 &");
                return { content: [{ type: "text", text: stdout || "Anvil iniciado en http://localhost:8545" }] };
            }

            case "cast_balance": {
                const address = args?.address as string;
                const { stdout } = await execAsync(`cast balance ${address} --rpc-url ${ANVIL_RPC} --ether`);
                return { content: [{ type: "text", text: `Balance: ${stdout.trim()} ETH` }] };
            }

            case "cast_call": {
                const contract = args?.contractAddress as string;
                const sig      = args?.signature as string;
                const callArgs = args?.args ? ` ${args.args}` : "";
                const { stdout } = await execAsync(
                    `cast call ${contract} "${sig}"${callArgs} --rpc-url ${ANVIL_RPC}`
                );
                return { content: [{ type: "text", text: stdout.trim() }] };
            }

            case "forge_coverage": {
                const { stdout, stderr } = await execAsync("forge coverage", { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "forge_seed": {
                const pk  = (args?.privateKey as string) ?? "0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80";
                const cmd = `forge script script/Seed.s.sol --rpc-url ${ANVIL_RPC} --private-key ${pk} --broadcast`;
                const { stdout, stderr } = await execAsync(cmd, { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "anvil_accounts": {
                const ANVIL_ACCOUNTS = [
                    { rol: "Admin / Deployer", addr: "0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266" },
                    { rol: "Fabricante",       addr: "0x70997970C51812dc3A010C7d01b50e0d17dc79C8" },
                    { rol: "Hub Logístico",    addr: "0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC" },
                    { rol: "Comercio",         addr: "0x90F79bf6EB2c4f870365E785982E1f101E93b906" },
                ];
                const balances = await Promise.all(
                    ANVIL_ACCOUNTS.map(async a => {
                        try {
                            const { stdout } = await execAsync(
                                `cast balance ${a.addr} --rpc-url ${ANVIL_RPC} --ether`
                            );
                            return `${a.rol.padEnd(18)} ${a.addr}  ${stdout.trim()} ETH`;
                        } catch {
                            return `${a.rol.padEnd(18)} ${a.addr}  (sin conexión)`;
                        }
                    })
                );
                return { content: [{ type: "text", text: balances.join("\n") }] };
            }

            case "cast_send": {
                const contract = args?.contractAddress as string;
                const sig      = args?.signature as string;
                const callArgs = args?.args ? ` ${args.args}` : "";
                const pk       = args?.privateKey as string;
                const cmd      = `cast send ${contract} "${sig}"${callArgs} --rpc-url ${ANVIL_RPC} --private-key ${pk}`;
                const { stdout, stderr } = await execAsync(cmd);
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            case "forge_snapshot": {
                const { stdout, stderr } = await execAsync("forge snapshot", { cwd: "../sc" });
                return { content: [{ type: "text", text: stdout || stderr }] };
            }

            default:
                return { content: [{ type: "text", text: `Herramienta desconocida: ${name}` }] };
        }
    } catch (err: any) {
        return { content: [{ type: "text", text: `Error: ${err.message}` }], isError: true };
    }
});

// =========================================================
//  INICIO
// =========================================================
async function main() {
    const transport = new StdioServerTransport();
    await server.connect(transport);
    console.error("CheeseChain Foundry MCP Server corriendo...");
}

main().catch(console.error);
