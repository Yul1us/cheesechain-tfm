# CLAUDE.md — CheeseChain
> Archivo de contexto para Claude (Cowork / Claude Code).
> Leer este archivo al inicio de cada sesión para retomar sin fricción.

---

## Proyecto

**CheeseChain** — Trazabilidad de Quesos Madurados con Blockchain
TFM 2 · Máster en Blockchain con IA
Flujo: `Fabricante → Hub Logístico → Comercio Detallista → Consumidor (QR público)`

---

## Stack Tecnológico

| Capa | Tecnología |
|---|---|
| Smart Contract | Solidity 0.8.24 · Foundry (forge/anvil/cast) |
| Blockchain local | Anvil · Chain ID 31337 · `http://localhost:8545` |
| Backend API | ASP.NET Core 8.0 (C#) · REST + Scalar |
| Frontend | Blazor WebAssembly (.NET 8) |
| Web3 Interop | Nethereum.Web3 6.1.0 |
| Base de datos | PostgreSQL 16 (Docker) · Dapper · Npgsql |
| Caché QR/Trazabilidad | SQLite · Dapper |
| JS Interop | `wwwroot/js/cheesechain.js` (MetaMask + carrusel) |
| Imágenes de referencia | Unsplash API (proxy backend → evita CORS/COEP) |
| Almacenamiento real | IPFS via Pinata (CIDs manuales por lote) |
| Contenedores | Docker · docker-compose |
| API docs | Scalar UI en `/scalar` |

---

## Wallets de Desarrollo (Anvil)

| Rol | Dirección | Private Key |
|---|---|---|
| 👑 Admin/Deployer | `0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266` | `0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80` |
| 🧀 Fabricante | `0x70997970C51812dc3A010C7d01b50e0d17dc79C8` | `0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d` |
| 🚚 Hub Logístico | `0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC` | `0x5de4111afa1a4b94908f83103eb1f1706367c2e68ca870fc3fb9a804cdab365a` |
| 🏪 Comercio | `0x90F79bf6EB2c4f870365E785982E1f101E93b906` | `0x7c852118294e51e653712a81e05800f419141751be58f605c371e15141b007a6` |

MetaMask: RPC `http://localhost:8545` · Chain ID `31337` · símbolo `ETH`

---

## Contrato Desplegado

```
Address:  0x5FbDB2315678afecb367f032d93F642f64180aa3  (determinista, nonce=0 del deployer)
Chain ID: 31337
ABI:      sc/out/CheeseChain.sol/CheeseChain.json
          src/CheeseChain.Client/wwwroot/abi/CheeseChain.json  (copia para el cliente)
```

> ⚠️ Cada vez que Anvil se reinicia la blockchain queda vacía. Ver sección "Flujo tras reinicio".

---

## Base de Datos

```
Motor:    PostgreSQL 16 (Docker)
Host:     localhost:5432
BD:       cheesechain  /  Usuario: cheesechain  /  Password: cheesechain_dev
pgAdmin:  http://localhost:5050  →  admin@cheesechain.dev / admin
```

### Migraciones manuales (ejecutar con docker exec)
```powershell
# Migración 002 — añade columna unidades_vendidas a lotes
docker exec -it cheesechain-postgres psql -U cheesechain -d cheesechain `
  -f /docker-entrypoint-initdb.d/002_AddUnidadesVendidas.sql

# O inline:
docker exec -it cheesechain-postgres psql -U cheesechain -d cheesechain `
  -c "ALTER TABLE lotes ADD COLUMN IF NOT EXISTS unidades_vendidas INT NOT NULL DEFAULT 0;"
```
> ⚠️ Si los lotes desaparecen del dashboard tras reiniciar el backend, probablemente falta
> esta migración. La columna `unidades_vendidas` es requerida por todas las queries Dapper.

---

## Arranque (orden obligatorio)

### Terminal 1 — PostgreSQL
```powershell
cd CheeseChain
docker-compose up -d
```

### Terminal 2 — Anvil (mantener abierta)
```powershell
cd CheeseChain/sc
anvil
```

### Terminal 3 — Deploy del contrato (una vez por sesión de Anvil)
```powershell
cd CheeseChain/sc
forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --broadcast
```

### Terminal 4 — Backend API
```powershell
cd CheeseChain/src/CheeseChain.Server
dotnet run
# → http://localhost:5165   |   Scalar: http://localhost:5165/scalar
```

### Terminal 5 — Frontend Blazor
```powershell
cd CheeseChain/src/CheeseChain.Client
dotnet run
# → http://localhost:5199  (redirige automáticamente a /dashboard)
```

---

## Flujo tras reinicio de Anvil

La blockchain queda vacía pero PostgreSQL conserva todo. Dos opciones:

### Opción A — Desde la UI (recomendado para el demo)
1. Redesplegar: `forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --broadcast`
2. Ir a `http://localhost:5199/admin`
3. Clic en **"🔄 Sincronizar blockchain"** → registra y aprueba todos los actores on-chain

### Opción B — Siembra completa desde Foundry
```powershell
forge script script/Deploy.s.sol  --rpc-url http://localhost:8545 --broadcast
forge script script/Seed.s.sol    --rpc-url http://localhost:8545 --broadcast
# Luego: POST http://localhost:5165/api/v1/seed/sync
```

---

## URLs del Sistema

| Pantalla | URL |
|---|---|
| Dashboard actores | http://localhost:5199/dashboard |
| Panel admin (actores) | http://localhost:5199/admin |
| Trazabilidad pública | http://localhost:5199/trazabilidad/{id} |
| API Scalar docs | http://localhost:5165/scalar |
| pgAdmin | http://localhost:5050 |

---

## Configuración por Archivo

| Archivo | Qué configura |
|---|---|
| `src/CheeseChain.Client/wwwroot/appsettings.json` | `ApiBaseUrl` del backend, Unsplash key |
| `src/CheeseChain.Server/appsettings.json` | PostgreSQL, JWT, Unsplash key (sin `R` al inicio), Pinata |
| `docker-compose.yml` | Puertos y credenciales PostgreSQL/pgAdmin |

> ⚠️ La Unsplash AccessKey correcta en `appsettings.json` del servidor es
> `h27MXvU2-R2XcU5v4xLi7z4nNqzIOkBlcPK2WgSWLBY` (sin la `R` inicial que se coló antes).

---

## Estructura del Proyecto

```
CheeseChain/
├── ARRANQUE.md                          # Guía de arranque detallada para el usuario
├── CLAUDE.md                            # Este archivo — contexto para Claude
├── IA.md                                # Retrospectiva de uso de IA (obligatorio TFM) ✅
├── docker-compose.yml                   # PostgreSQL 16 + pgAdmin ✅
├── mcp-server/                          # MCP Server TypeScript (Foundry CLIs) ✅
│   ├── src/index.ts                     # 11 herramientas: forge, cast, anvil
│   ├── tsconfig.json
│   ├── package.json
│   └── README.md                        # Instrucciones de instalación y config
├── sc/                                  # Smart contracts (Foundry)
│   ├── src/CheeseChain.sol              # Contrato principal ✅
│   ├── test/CheeseChain.t.sol           # Tests (todos verdes) ✅
│   ├── script/Deploy.s.sol              # Deploy con PK_ADMIN explícita ✅
│   └── script/Seed.s.sol               # Siembra: 3 actores, 2 lotes, 4 cp, 1 trans ✅
└── src/
    ├── CheeseChain.Shared/              # Modelos, Enums, DTOs compartidos ✅
    │   ├── Models/                      # Actor, LoteQueso, Checkpoint, Transferencia
    │   ├── Enums/                       # ActorRole, ActorStatus, LoteStatus, TransferStatus
    │   └── DTOs/                        # CrearActorDto, CrearLoteDto, CrearCheckpointDto,
    │                                    # CrearTransferenciaDto, ResponderTransferenciaDto,
    │                                    # ActualizarIpfsDto, ApiResponseDto
    ├── CheeseChain.Server/              # Backend ASP.NET Core 8 ✅
    │   ├── Controllers/
    │   │   ├── ActoresController        # CRUD + Aprobar (con fallback blockchain) ✅
    │   │   ├── LotesController          # CRUD + PATCH /ipfs (con try-catch) ✅
    │   │   ├── CheckpointsController    # POST con auto-registro de actor si falta ✅
    │   │   ├── TransferenciasController # POST + Responder + auto-recovery ✅
    │   │   ├── TrazabilidadController   # GET público con caché SQLite + POST vender ✅
    │   │   ├── AuthController           # challenge + login + dev-token ✅
    │   │   ├── AuditController          # logs de auditoría ✅
    │   │   ├── SeedController           # status / sync / reset (solo Development) ✅
    │   │   └── UnsplashController       # Proxy GET /api/v1/unsplash/thumbnail ✅
    │   ├── Services/
    │   │   ├── BlockchainService        # Nethereum, ABI bindings correctos ✅
    │   │   ├── SyncService              # blockchain → PostgreSQL ✅
    │   │   ├── AuthService              # JWT + verificación firma Ethereum ✅
    │   │   ├── QrCodeService            # generación QR PNG ✅
    │   │   ├── PinataService            # upload IPFS ✅
    │   │   └── StripeService            # pagos (placeholder) ✅
    │   ├── Data/
    │   │   ├── PostgreSQL/              # Repositorios Dapper (Actor, Lote, Checkpoint,
    │   │   │                            # Transferencia, Audit, TrazabilidadCache) ✅
    │   │   └── Sqlite/                  # CacheRepository (QR + trazabilidad) ✅
    │   ├── Middleware/                  # ApiKeyMiddleware, AuditMiddleware ✅
    │   ├── Scripts/PostgreSQL/          # 001_InitialSchema.sql (montado en Docker) ✅
    │   │                              # 002_AddUnidadesVendidas.sql (ejecutar manual) ✅
    │   └── appsettings.json             # Todas las conexiones configuradas ✅
    └── CheeseChain.Client/              # Frontend Blazor WASM ✅
        ├── wwwroot/
        │   ├── css/app.css              # Design system completo (tokens, componentes) ✅
        │   ├── js/cheesechain.js        # MetaMask interop + carrusel JS ✅
        │   ├── abi/CheeseChain.json     # ABI del contrato ✅
        │   └── appsettings.json         # ApiBaseUrl + Unsplash key (configurable) ✅
        ├── Layout/
        │   ├── DashboardLayout.razor    # Header + nav (Dashboard / Actores) ✅
        │   ├── TrazabilidadLayout.razor # Layout público sin auth ✅
        │   └── MainLayout.razor         # Passthrough limpio (sin sidebar Blazor) ✅
        ├── Pages/
        │   ├── Home.razor               # Redirect a /dashboard ✅
        │   ├── Admin/Dashboard.razor    # Carrusel de lotes, theming por rol ✅
        │   ├── Admin/AdminPanel.razor   # Gestión de actores + botón sync blockchain ✅
        │   ├── Trazabilidad.razor       # Página pública de trazabilidad con mapa ✅
        │   └── NotFound.razor           # 404 ✅
        ├── Components/
        │   ├── CrearLoteDrawer.razor    # Formulario crear lote (drawer lateral) ✅
        │   ├── CheckpointDrawer.razor   # Formulario checkpoint con alerta cadena frío ✅
        │   └── TransferirLoteDrawer.razor # Formulario transferencia con selector actor ✅
        ├── Services/
        │   ├── WalletAuthService        # JWT + MetaMask + dev login ✅
        │   ├── DashboardApiService      # Todos los endpoints: lotes (por rol + custodia),
        │   │                            # actores, checkpoints, transferencias (pendientes +
        │   │                            # responder), sync, Unsplash ✅
        │   ├── TrazabilidadService      # GET público trazabilidad + ComprarCheckoutAsync + RegistrarVentaAsync ✅
        │   └── UnsplashService          # Caché en memoria, llama al proxy backend ✅
        └── Program.cs                   # DI, ApiBaseUrl desde appsettings.json ✅
```

---

## Estado Actual — Funcionalidades Implementadas

### Smart Contract ✅
- Registro y aprobación de actores (Fabricante, Hub, Comercio)
- Creación de lotes con metadata on-chain
- Checkpoints de trazabilidad (GPS × 1e6, temperatura × 10)
- Transferencias de custodia con validación de flujo
- 17/17 tests pasando

### Backend ✅
- API REST completa con JWT auth
- Blockchain tolerante a fallos: guarda en PostgreSQL aunque Anvil no esté
- Auto-recovery: si actor no está en blockchain, lo registra y reintenta
- Proxy Unsplash (evita CORP/COEP del navegador en dev)
- QR PNG generado y servido desde el backend
- Cache de trazabilidad pública en SQLite
- Audit log de todas las requests/responses
- Endpoint sincronizar blockchain (`POST /api/v1/seed/sync`)
- `GET /api/v1/lotes/custodia/{wallet}` — lotes bajo custodia de Hub o Comercio
- `GET /api/v1/transferencias/activas` — transferencias pendientes (estado=0) por lote
- `POST /api/v1/pinata/upload` — sube archivo a Pinata, devuelve CID ✅
- Auto-recovery lotes: si lote no existe en blockchain al registrar checkpoint,
  re-crea todos los actores y lotes en orden antes de reintentar
- **Stock tracking**: columna `unidades_vendidas` en PostgreSQL; protección contra
  race condition con UPDATE condicional (`WHERE (num_unidades - unidades_vendidas) >= @cantidad`)
- `POST /api/v1/trazabilidad/{loteId}/vender` — endpoint anónimo que descuenta stock
  vendido y devuelve unidades disponibles restantes; invalida caché SQLite del lote
- `POST /api/v1/stripe/checkout-session` — genera sesión de Stripe Checkout con
  `successUrl` que incluye `?pago=ok&cantidad=N` para registrar la venta al retornar

### Frontend ✅
- Auth con MetaMask (firma + JWT) y dev login sin MetaMask
- Dashboard **por rol**: Fabricante ve solo sus lotes, Hub/Comercio ven los suyos
  - Fabricante → `GET /lotes/fabricante/{wallet}`
  - Hub/Comercio → `GET /lotes/custodia/{wallet}`
  - Admin → `GET /lotes` (todos)
- Botones condicionales según rol: "Crear lote" solo Fabricante, "Transferir" oculto para Comercio
- **Panel de transferencias entrantes** para Hub y Comercio:
  - Lista de transferencias pendientes con lote, remitente y fecha
  - Botones Aceptar/Rechazar → actualiza el estado y recarga la lista de lotes
- **Badge numérico en el header** (rojo, animado) con conteo de transferencias pendientes
  para roles Hub y Comercio
- **Cuadrícula 2×2 de acciones** en cada lote card: Detalle / QR / Checkpoint / Transferir
  - Colores semánticos: verde (detalle), gris (QR), ámbar (checkpoint), azul (transferir)
  - Botón Transferir deshabilitado mientras hay una transferencia pendiente
  - Badge ámbar "Pendiente → 0x..." visible mientras el lote tiene transferencia en curso
- **Página de detalle de lote** `/lotes/{id}` (autenticada, layout dashboard):
  - Metadatos completos del lote (fabricante, fechas, temperaturas, unidades…)
  - Gráfica Chart.js temperatura/humedad a lo largo del tiempo
  - Mapa Leaflet con ruta numerada y polilínea
  - Timeline de checkpoints: número, tipo, actor, sensores, alertas cadena frío, notas
  - Historial de transferencias (verde/rojo/ámbar según estado)
  - Acciones: Vista pública y Descargar QR
- Dashboard con carrusel de lotes, theming visual por rol del actor
- Thumbnail de lote: 1) CID Pinata/IPFS 2) Unsplash referencial 3) monogram
- **Editor inline de CID / upload de imagen Pinata** por lote:
  - Pegar CID manualmente, O
  - Subir archivo de imagen directamente (llama a `POST /api/v1/pinata/upload`)
- Panel admin: listado, filtros, aprobación de actores, botón "Sincronizar blockchain",
  botón volver al dashboard
- Drawer "Registrar Checkpoint": tipo, temperatura (decimal coma/punto), humedad, GPS, notas
  - Detección automática de alerta de cadena de frío
- Drawer "Transferir Lote": paso de pago Stripe (mock demo) + selector actores aprobados
- Página pública `/trazabilidad/{id}`: barra de progreso cadena logística (4 etapas),
  mapa Leaflet con marcadores numerados, timeline con badges correlativos
- **Compra de lote por el consumidor** (Stripe Checkout real):
  - Selector de cantidad con botones −/+ (limitado al stock disponible)
  - Muestra vendedor correcto: comercio detallista si existe en la cadena, fabricante si no
  - Precio calculado en función de gramos/unidades del lote
  - Tras éxito en Stripe (`?pago=ok&cantidad=N`) llama a `/vender` y recarga stock
  - Muestra "Lote agotado" cuando `unidades_vendidas = num_unidades`
- **Stock visible en Dashboard**: card de lote muestra "X disp. de N" cuando hay ventas;
  "N uds" cuando no hay ventas aún
- **Stock visible en LoteDetalle**: línea de metadatos muestra "X disp. de N (Y vendidas)"

### MCP Server ✅
- `mcp-server/src/index.ts` — 11 herramientas que envuelven los CLI de Foundry
- Herramientas: `forge_build`, `forge_test`, `forge_deploy`, `forge_seed`, `forge_coverage`,
  `forge_snapshot`, `anvil_start`, `anvil_accounts`, `cast_balance`, `cast_call`, `cast_send`
- `tsconfig.json` y `README.md` incluidos
- Configurable en Claude Desktop via `claude_desktop_config.json`

### Documentación TFM ✅
- `ARRANQUE.md` — guía completa de arranque en 5 terminales
- `IA.md` — retrospectiva de IA: IAs usadas, tiempos (~46h total), 9 errores documentados
- `CLAUDE.md` — este archivo, checkpoint actualizado

---

## Bugs Corregidos (historial)

| Bug | Causa | Fix |
|---|---|---|
| TxHash siempre "N/A" | `nextLoteId` off-by-1 en `CrearLoteAsync` | Devolver `nextLoteId - 1` |
| Humedad siempre 0 | `type="number"` + locale español | `type="text" inputmode="decimal"` + `InvariantCulture` |
| Aceptar transferencia sin efecto | `ResponderTransferenciaDto.TransferenciaId` requerido causa HTTP 400 | Eliminar campo redundante (ID ya va en la URL) |
| Transferir siempre deshabilitado | `ObtenerActivaPorLoteAsync` filtraba `estado IN (0,1)` | Cambiar a `estado = 0` (solo Pending bloquea) |
| Checkpoint falla con "Lote no existe" | Anvil reiniciado borra blockchain | Auto-recovery: re-crear actores y lotes en orden antes de reintentar |
| Stripe "No se pudo iniciar el pago" | `@inject HttpClient Http` en Trazabilidad.razor usaba el cliente por defecto de Blazor WASM (`localhost:5199`), no el backend (`localhost:5165`) | Eliminar `@inject HttpClient Http`; mover todas las llamadas API a `TrazabilidadService` que ya tiene el `HttpClient` del backend configurado en `Program.cs` |
| "Venta directa del fabricante" aunque hay comercio en la cadena | `_comercio` detection comparaba `c.TipoActor == "Comercio"` pero el backend genera `"Comercio Detallista"` (con espacio) | Actualizar la condición a `c.TipoActor is "Comercio Detallista" or "Comercio" \|\| c.TipoCheckpoint is "LlegadaComercio" or "EnVenta"` |
| Todos los lotes desaparecen tras reinicio del backend | La columna `unidades_vendidas` no existía en PostgreSQL; Dapper lanzaba excepción en todos los SELECTs | Ejecutar la migración `002_AddUnidadesVendidas.sql` via `docker exec -it cheesechain-postgres psql -U cheesechain -d cheesechain` |
| Error de compilación RZ1010 en Trazabilidad.razor | Bloque `@{ var x = ...; }` colocado después de `@foreach` en el mismo scope Razor | Mover todos los valores calculados a propiedades computed (`PrecioUnidad`, `Disponibles`, `TotalCompra`) en el bloque `@code` |

---

## Pendiente para Completar el TFM

### Todo completado ✅
- [x] Mejora visual de Trazabilidad (mapa + timeline + barra de progreso)
- [x] Página de detalle de lote `/lotes/{id}`
- [x] Badge de transferencias pendientes en el header
- [x] Pinata upload desde la UI
- [x] Stripe pagos (flujo demo en drawer de transferencia)

---

## Lecciones Técnicas Críticas

### Nethereum — Bug con structs en view functions
`CallDeserializingToObjectAsync<T>` con funciones que retornan un struct falla porque
Solidity añade un puntero de 32 bytes al inicio del ABI encoding.
**Solución**: usar los getters automáticos de variables `public` del contrato
(retornan campos individuales sin wrapper de tuple).

### registrarActor() — msg.sender
El contrato exige que el PROPIO actor firme su registro (`msg.sender`).
`BlockchainService.RegistrarActorAsync()` lanza `NotSupportedException` si se intenta
llamar desde el backend con otra clave.
**Solución en dev**: usar `Seed.s.sol` con Foundry, luego `POST /api/v1/seed/sync`.
O el botón "Sincronizar blockchain" en `/admin` (que usa el mismo endpoint).

### DateTime UTC — Npgsql + Blazor
`InputDate` de Blazor entrega `DateTime` con `Kind=Local` o `Unspecified`.
Npgsql y `DateTimeOffset` rechazan fechas no-UTC para columnas `timestamptz`.
**Solución**: `DateTime.SpecifyKind(d, DateTimeKind.Utc)` antes de cualquier inserción.

### AuditMiddleware — Body vacío en excepciones
El middleware captura el body en un `MemoryStream`. Si el controller lanza una excepción
sin capturar, el `DeveloperExceptionPage` escribe en el stream original (ya consumido)
y el cliente recibe body vacío → `ExpectedStartOfValueNotFound`.
**Solución**: todos los controllers tienen try-catch que siempre devuelven JSON.

### CORP/COEP — Blazor WASM en dev
.NET dev server envía `Cross-Origin-Embedder-Policy: require-corp`.
Cualquier recurso externo sin los headers CORP/COEP correctos es bloqueado por el navegador.
**Solución**: proxy en el backend para Unsplash (`UnsplashController`).

### Decimal locale — inputs numéricos
`type="number"` en navegadores en español usa coma como separador.
`double.TryParse` sin cultura falla con coma.
**Solución**: `type="text" inputmode="decimal"` + normalizar `,` → `.` + `InvariantCulture`.

### ApiBaseUrl configurable
El puerto del cliente Blazor (`5199`) puede cambiar entre sesiones.
El puerto del backend (`5165`) está fijado en `launchSettings.json` del servidor.
**Solución**: `src/CheeseChain.Client/wwwroot/appsettings.json` con `ApiBaseUrl`.
Si cambia el puerto del backend, editar ese archivo y reiniciar el cliente.

### Conversiones on-chain ↔ C#
| Dato | On-chain | C# | Conversión |
|---|---|---|---|
| GPS lat/lon | `int256` × 1e6 | `double` | `(double)BigInteger / 1_000_000.0` |
| Temperatura | `int256` × 10 | `double` °C | `(double)BigInteger / 10.0` |
| Timestamp | `uint256` Unix | `DateTime` UTC | `DateTimeOffset.FromUnixTimeSeconds((long)bi).UtcDateTime` |
| Rol/Estado enum | `uint8` | `int` en DTO | `[Parameter("uint8", ..)] public int Role` |

### Deploy.s.sol — Foundry default sender
`vm.startBroadcast()` sin argumentos usa `0x1804c8AB...` (no la cuenta #0 de Anvil).
**Solución**: siempre `vm.startBroadcast(PK_ADMIN)` con la private key explícita.

### ActorStatus enum (C#)
Los valores son en inglés: `Pending=0, Approved=1, Rejected=2, Canceled=3`.
No usar `Aprobado`, `Pendiente`, etc. — solo los nombres ingleses del enum.

### HttpClient por defecto vs. nombrado en Blazor WASM
`@inject HttpClient Http` en una página Blazor WASM inyecta el cliente **por defecto**,
cuya `BaseAddress` es la del host Blazor (ej. `localhost:5199`), NO la del backend API.
**Síntoma**: Llamadas que deberían ir al backend (ej. Stripe) dan 404 o timeout silencioso.
**Solución**: nunca usar el `HttpClient` genérico en páginas que necesiten la API.
Encapsular todas las llamadas al backend en un servicio (ej. `TrazabilidadService`)
que recibe el `HttpClient` nombrado (con la `BaseAddress` correcta) vía inyección en `Program.cs`.

### Razor RZ1010 — bloques @{} tras @foreach
Colocar `@{ var x = ...; }` en el mismo scope Razor inmediatamente después de un `@foreach`
provoca el error de compilación `RZ1010: Unexpected '{' after '@' character`.
**Solución**: mover todos los valores calculados a propiedades C# computadas en el bloque
`@code { }` (ej. `private double PrecioUnidad => ...`). No usar variables locales inline
en la plantilla Razor cuando ya hay estructuras de control (`@foreach`, `@if`) en el scope.

### TipoActor en backend — valor exacto
`TrazabilidadController.DeterminarTipoActor()` devuelve `"Comercio Detallista"` (con espacio),
no `"Comercio"`. Comparaciones con `== "Comercio"` fallan silenciosamente.
**Solución**: comparar siempre con ambas variantes:
`c.TipoActor is "Comercio Detallista" or "Comercio"` y además verificar `TipoCheckpoint`.

---

## Endpoints Principales

### Auth
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/auth/challenge?address=` | Obtener nonce para firmar |
| POST | `/api/v1/auth/login` | JWT con firma MetaMask |
| POST | `/api/v1/auth/dev-token` | JWT sin firma (solo Development) |

### Actores
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/actores` | Todos los actores |
| GET | `/api/v1/actores/{id}` | Actor por ID |
| GET | `/api/v1/actores/wallet/{address}` | Actor por wallet |
| POST | `/api/v1/actores` | Registrar actor |
| PATCH | `/api/v1/actores/{id}/aprobar` | Aprobar actor (con fallback blockchain) |

### Lotes
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/lotes` | Todos los lotes |
| GET | `/api/v1/lotes/{id}` | Lote por ID |
| GET | `/api/v1/lotes/fabricante/{wallet}` | Lotes de un fabricante |
| GET | `/api/v1/lotes/custodia/{wallet}` | Lotes bajo custodia de Hub o Comercio |
| GET | `/api/v1/lotes/{id}/qr` | QR PNG del lote |
| POST | `/api/v1/lotes` | Crear lote (requiere header `X-Wallet-Address`) |
| PATCH | `/api/v1/lotes/{id}/ipfs` | Actualizar CID de Pinata |

### Checkpoints
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/checkpoints/lote/{loteId}` | Checkpoints de un lote |
| GET | `/api/v1/checkpoints/alertas` | Checkpoints con alerta cadena frío |
| POST | `/api/v1/checkpoints` | Crear checkpoint (requiere `X-Wallet-Address`) |

### Transferencias
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/transferencias/lote/{loteId}` | Historial de transferencias |
| GET | `/api/v1/transferencias/pendientes` | Pendientes para el actor autenticado |
| GET | `/api/v1/transferencias/activas` | Una por lote, solo estado=0 (Pending) |
| POST | `/api/v1/transferencias` | Iniciar transferencia (bloquea si ya hay una pendiente) |
| PATCH | `/api/v1/transferencias/{id}/responder` | Aceptar/rechazar transferencia |

### Pinata
| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/v1/pinata/upload` | Sube imagen a Pinata, devuelve CID |

### Trazabilidad pública
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/trazabilidad/{loteId}` | Timeline completo (sin auth, con caché) |
| POST | `/api/v1/trazabilidad/{loteId}/vender` | Descontar stock vendido (sin auth); body `{ "cantidad": N }` |

### Stripe
| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/v1/stripe/checkout-session` | Crear sesión Stripe Checkout; body `{ loteId, nombreProducto, importeCentimos, cantidad, baseUrl }` |

### Desarrollo
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/seed/status` | Estado de Anvil |
| POST | `/api/v1/seed/sync` | Sync blockchain → PostgreSQL |
| POST | `/api/v1/seed/reset` | Truncate + reseed completo |

---

*Checkpoint: Mayo 2026 — Sistema completo + compra consumidor. Última sesión: fix Stripe HttpClient (cliente por defecto vs. nombrado), fix vendedor mostrado (TipoActor "Comercio Detallista"), selector de cantidad +/−, stock tracking con `unidades_vendidas` en PostgreSQL (migración 002), endpoint `/vender` con protección race condition, stock visible en Dashboard y LoteDetalle, fix error de compilación RZ1010.*
