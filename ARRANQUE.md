# CheeseChain — Guía de Arranque del Entorno de Desarrollo

> **TFM · Máster en Blockchain con IA**
> Stack: Solidity + Foundry · .NET 8 + Blazor WASM · PostgreSQL · Docker

---

## Requisitos previos

| Herramienta | Versión mínima | Verificar con |
|---|---|---|
| Docker Desktop | 4.x | `docker --version` |
| Foundry (forge + anvil) | latest | `forge --version` |
| .NET SDK | 8.0 | `dotnet --version` |
| Node.js (opcional, para scripts) | 18.x | `node --version` |

---

## Estructura del proyecto

```
CheeseChain/
├── sc/                          # Smart contracts (Foundry)
│   ├── src/CheeseChain.sol      # Contrato principal
│   └── script/
│       ├── Deploy.s.sol         # Despliega el contrato
│       └── Seed.s.sol           # Siembra actores y lotes de demo
├── src/
│   ├── CheeseChain.Server/      # Backend API (.NET 8)
│   ├── CheeseChain.Client/      # Frontend Blazor WASM
│   └── CheeseChain.Shared/      # DTOs y modelos compartidos
└── docker-compose.yml           # PostgreSQL + pgAdmin
```

---

## Arranque completo (5 terminales)

Ejecutar **en este orden**. Cada terminal debe quedar abierta mientras se trabaja.

---

### Terminal 1 — PostgreSQL (Docker)

```powershell
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain
docker-compose up -d
```

Verificar que el contenedor esté corriendo:
```powershell
docker ps
# Debe aparecer: cheesechain-postgres   Up
```

> **Nota:** Si es la primera vez, Docker crea la base de datos y ejecuta el script
> `001_InitialSchema.sql` automáticamente. Los datos persisten entre reinicios.
> Solo se pierden si usás `docker-compose down -v`.

---

### Terminal 2 — Anvil (blockchain local)

```powershell
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\sc
anvil
```

Mantener esta terminal abierta. Anvil genera 10 wallets con 10.000 ETH cada una.

> ⚠️ **Importante:** Cada vez que Anvil se reinicia la blockchain queda vacía.
> Hay que redesplegar el contrato (Terminal 3) y sincronizar actores (ver sección más abajo).

---

### Terminal 3 — Deploy del contrato (una vez por sesión de Anvil)

Ejecutar **después** de que Anvil esté corriendo:

```powershell
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\sc
forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --broadcast
```

> El contrato se despliega desde la wallet Admin (0xf39F…). La dirección del contrato
> queda registrada en `sc/broadcast/Deploy.s.sol/31337/run-latest.json`.
> El backend la lee automáticamente al arrancar.

---

### Terminal 4 — Backend API (.NET)

```powershell
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\src\CheeseChain.Server
dotnet run
```

- API disponible en: `http://localhost:5165`
- Documentación Scalar: `http://localhost:5165/scalar`

---

### Terminal 5 — Frontend Blazor WASM

```powershell
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\src\CheeseChain.Client
dotnet run
```

- Aplicación en: `http://localhost:5199`
- Redirige automáticamente a `/dashboard`

---

## URLs del sistema

| Pantalla | URL |
|---|---|
| Dashboard (actores) | http://localhost:5199/dashboard |
| Panel admin (actores) | http://localhost:5199/admin |
| Trazabilidad pública | http://localhost:5199/trazabilidad/{id} |
| API — Scalar docs | http://localhost:5165/scalar |
| pgAdmin (BD) | http://localhost:5050 |

**pgAdmin:** usuario `admin@cheesechain.dev` / contraseña `admin`

---

## Wallets de desarrollo (Anvil)

Estas wallets tienen ETH preacreditado en Anvil. Usarlas para el dev login en el dashboard.

| Rol | Dirección | Private Key |
|---|---|---|
| 👑 Admin / Deployer | `0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266` | `0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80` |
| 🧀 Fabricante | `0x70997970C51812dc3A010C7d01b50e0d17dc79C8` | `0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d` |
| 🚚 Hub Logístico | `0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC` | `0x5de4111afa1a4b94908f83103eb1f1706367c2e68ca870fc3fb9a804cdab365a` |
| 🏪 Comercio | `0x90F79bf6EB2c4f870365E785982E1f101E93b906` | `0x7c852118294e51e653712a81e05800f419141751be58f605c371e15141b007a6` |

**Configuración MetaMask (red Anvil):**
- RPC URL: `http://localhost:8545`
- Chain ID: `31337`
- Símbolo: `ETH`

---

## Flujo tras reinicio de Anvil

Cuando Anvil se reinicia (p. ej. tras apagar la máquina), la blockchain queda vacía
pero PostgreSQL conserva todos los datos. Hay que re-sincronizar:

### Opción A — Desde la UI (recomendado)

1. Redesplegar el contrato (Terminal 3)
2. Abrir `http://localhost:5199/admin`
3. Hacer clic en **"🔄 Sincronizar blockchain"**

Esto registra y aprueba automáticamente todos los actores que están en PostgreSQL
directamente en el contrato on-chain.

### Opción B — Con script Foundry (siembra completa)

Si además querés re-sembrar lotes y checkpoints de demo en la blockchain:

```powershell
# 1. Redesplegar
forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --broadcast

# 2. Sembrar datos demo
forge script script/Seed.s.sol --rpc-url http://localhost:8545 --broadcast

# 3. Sincronizar PostgreSQL desde eventos blockchain
# POST http://localhost:5165/api/v1/seed/sync  (desde Scalar o el botón Admin)
```

---

## Flujo del demo (cadena de suministro)

```
Fabricante → crea lote → checkpoint "Fabricación"
           → checkpoint "Salida de fábrica"
           → transfiere al Hub Logístico

Hub        → checkpoint "Llegada al hub"
           → checkpoint "Salida del hub"
           → transfiere al Comercio

Comercio   → checkpoint "Llegada al comercio"
           → checkpoint "En venta"

Público    → escanea QR → /trazabilidad/{id} → ve toda la línea de tiempo
```

---

## Solución de problemas frecuentes

| Síntoma | Causa | Solución |
|---|---|---|
| Dashboard muestra interfaz por defecto de Blazor | `Home.razor` o `MainLayout.razor` con template original | Ya corregido — hacer Ctrl+F5 en el navegador |
| `ExpectedStartOfValueNotFound` en el cliente | Backend devuelve body vacío en error | Los controllers tienen try-catch — reiniciar backend |
| `Actor no registrado` al registrar checkpoint | Anvil reiniciado, actores no sincronizados | Usar botón "Sincronizar blockchain" en /admin |
| Error 401 / JWT inválido | Token expirado o sesión antigua | Hacer logout y volver a conectar desde dev login |
| Imagen del lote no aparece (Unsplash) | Access key de Unsplash inválida o agotada | Verificar `ApiBaseUrl` en `wwwroot/appsettings.json` |
| Puerto del backend cambió | `launchSettings.json` asignó otro puerto | Actualizar `ApiBaseUrl` en `wwwroot/appsettings.json` |
| BD vacía tras reiniciar Docker | Se usó `docker-compose down -v` | Correr `docker-compose up -d` — recreará el schema |
| Transferencia rechazada on-chain | Flujo inválido (ej: Hub → Fabricante) | El contrato solo permite Fabricante→Hub→Comercio |

---

## Configuración por archivo

| Archivo | Qué configura |
|---|---|
| `src/CheeseChain.Client/wwwroot/appsettings.json` | URL del backend, Unsplash key |
| `src/CheeseChain.Server/appsettings.json` | Connection string PostgreSQL, JWT, Unsplash, Pinata |
| `sc/foundry.toml` | RPC URL y configuración de Foundry |
| `docker-compose.yml` | Puertos y credenciales de PostgreSQL/pgAdmin |

---

*Última actualización: Mayo 2026*
