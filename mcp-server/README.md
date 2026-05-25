# CheeseChain Foundry MCP Server

> **TFM 2 — Objetivo IA**: Construcción de un MCP que envuelva los CLI de Foundry

MCP Server en TypeScript que expone las herramientas de Foundry (`anvil`, `forge`, `cast`) como herramientas MCP utilizables desde Claude Desktop o Claude Code.

---

## Herramientas disponibles

| Herramienta | Descripción |
|---|---|
| `forge_build` | Compila los smart contracts del proyecto |
| `forge_test` | Ejecuta los tests unitarios con Foundry (soporte de filtro y verbosidad) |
| `forge_deploy` | Despliega `CheeseChain.sol` en Anvil local |
| `forge_seed` | Ejecuta `Seed.s.sol` para sembrar datos de demo |
| `forge_coverage` | Genera reporte de cobertura de tests |
| `forge_snapshot` | Toma instantánea del consumo de gas |
| `anvil_start` | Inicia el nodo Anvil (blockchain local) |
| `anvil_accounts` | Lista las cuentas pre-financiadas de Anvil con saldos |
| `cast_balance` | Consulta el saldo ETH de una dirección |
| `cast_call` | Llama a una función `view` del contrato |
| `cast_send` | Envía una transacción de escritura al contrato |

---

## Instalación y compilación

```bash
cd mcp-server
npm install
npm run build
```

Esto genera `dist/index.js`.

---

## Configuración en Claude Desktop

Agregar en `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "cheesechain-foundry": {
      "command": "node",
      "args": [
        "C:\\Users\\JULIO\\Documents\\ProyectosBlockchain\\CheeseChain\\mcp-server\\dist\\index.js"
      ]
    }
  }
}
```

**Ruta típica del archivo de configuración de Claude Desktop en Windows:**
```
%APPDATA%\Claude\claude_desktop_config.json
```

---

## Uso en desarrollo (sin compilar)

```bash
npm run dev    # Ejecuta con ts-node directamente
```

---

## Requisitos

- Node.js 18+
- Foundry instalado globalmente (`forge`, `anvil`, `cast` en el PATH)
- Anvil corriendo en `http://localhost:8545` para las herramientas que lo requieren

---

## Ejemplos de uso desde Claude

Una vez configurado, Claude puede invocar las herramientas directamente en la conversación:

- *"Compila los contratos"* → `forge_build`
- *"Ejecuta los tests de CheeseChain"* → `forge_test`
- *"¿Cuánto ETH tiene el Fabricante?"* → `cast_balance` con la dirección del Fabricante
- *"Despliega el contrato"* → `forge_deploy` con la private key del admin
- *"Siembra los datos de demo"* → `forge_seed`

---

*Objetivo TFM 2 — Máster en Blockchain con IA*
