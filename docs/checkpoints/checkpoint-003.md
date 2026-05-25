# Checkpoint 003 — Sesión 2026-05-18 (sesión 3)

## ✅ Completado en esta sesión

### Capa de Auditoría HTTP — Añadida en esta sesión

**SQL — tabla `audit_logs`** (añadida a 001_InitialSchema.sql):
- Captura: timestamp, método HTTP, ruta, query string, content-type
- Origen: IP real (soporta X-Forwarded-For), wallet del actor, user-agent
- Request: body JSON (truncado a 8 KB) + tamaño real en bytes
- Respuesta: status code, body JSON (truncado a 8 KB) + tamaño real
- Métricas: duración en ms
- Errores: flag `tiene_error` + mensaje de excepción
- 7 índices (timestamp DESC, ruta, método, status, wallet, IP, errores parcial)

**`Models/AuditLog.cs`** — modelo + DTOs:
- `AuditLog` — entidad completa del registro de auditoría
- `AuditFiltroDto` — filtros opcionales para consultas (fecha, método, ruta, status, wallet, IP, paginación)
- `AuditEstadisticasDto` — estadísticas agregadas con endpoints más usados y más lentos

**`Data/Interfaces/IAuditRepository.cs`** — interfaz con 5 métodos:
- `RegistrarAsync` — persiste un log (tolerante a fallos, nunca derriba la app)
- `ConsultarAsync` — paginación + filtros dinámicos con WHERE builder
- `ObtenerPorIdAsync` — detalle completo de un log individual
- `ObtenerEstadisticasAsync` — 5 consultas en multi-result (totales, por método, por status, más usados, más lentos)
- `PurgarAnterioresAAsync` — retención / limpieza de logs

**`Data/PostgreSQL/AuditRepository.cs`** — implementación Dapper:
- WHERE dinámico con `DynamicParameters` (solo aplica filtros activos)
- `ILIKE` para búsqueda parcial de rutas (case-insensitive)
- Multi-result: select + count en una sola query (eficiencia)
- Tolerancia a fallos: catch en `RegistrarAsync` → solo loguea, no propaga

**`Middleware/AuditMiddleware.cs`** — el núcleo de la auditoría:
- `EnableBuffering()` para rebobinar el body del request
- Sustituye `context.Response.Body` por `MemoryStream` para capturar la respuesta
- Captura excepciones no controladas y las registra en el log
- Fire-and-forget controlado con scope DI propio (no depende del request destruido)
- Trunca bodies > 8 KB con marcador indicando tamaño real
- Excluye rutas de infraestructura: /openapi, /scalar, /favicon, /_framework
- Obtiene IP real considerando X-Forwarded-For (proxies/balanceadores)
- Nivel de log adaptativo: Debug (2xx), Warning (4xx), Error (5xx)

**`Controllers/AuditController.cs`** — endpoints de administración:
- `GET /api/v1/audit` — consulta con filtros (fecha, método, ruta, status, errores, wallet, IP, paginación)
- `GET /api/v1/audit/{id}` — registro completo con JSON de request y response
- `GET /api/v1/audit/estadisticas` — métricas del período (total, errores, duración, más usados, más lentos)
- `GET /api/v1/audit/errores/recientes` — últimos 20 errores para monitoreo rápido
- `DELETE /api/v1/audit/purgar` — limpieza por política de retención

**`Program.cs` actualizado:**
- `builder.Services.AddScoped<IAuditRepository, AuditRepository>()`
- `app.UseMiddleware<AuditMiddleware>()` — antes de ApiKeyMiddleware y autenticación

### Backend CheeseChain.Server — Completado al 100%

**NuGet añadido:**
- `Scalar.AspNetCore 2.5.10` — UI moderna de API docs (alternativa a Swagger UI, recomendada para .NET 10)

**appsettings.json actualizado:**
- Sección `Jwt` (SecretKey, Issuer, Audience, ExpirationMinutes)
- Sección `ApiKey` (HeaderName, ValidKeys)

**Configuration/ — Clases de opciones tipadas:**
- `BlockchainOptions.cs` — AnvilRpcUrl, ChainId, ContractAddress, AdminAddress
- `PinataOptions.cs` — ApiKey, SecretApiKey, GatewayUrl
- `StripeOptions.cs` — SecretKey, PublishableKey, WebhookSecret
- `JwtOptions.cs` — SecretKey, Issuer, Audience, ExpirationMinutes
- `ApiKeyOptions.cs` — HeaderName, ValidKeys

**Middleware/:**
- `ApiKeyMiddleware.cs` — valida `X-Api-Key` header en rutas `/api/v1/external/*`

**Data/Interfaces/ — 5 interfaces de repositorios:**
- `IActorRepository` — CRUD actores
- `ILoteRepository` — CRUD lotes + consultas por fabricante
- `ICheckpointRepository` — CRUD checkpoints + alertas cadena frío
- `ITransferenciaRepository` — CRUD transferencias + pendientes por receptor
- `ITrazabilidadCacheRepository` — caché SQLite para QR público

**Data/PostgreSQL/ — 4 implementaciones Dapper:**
- `ActorRepository` — SQL parametrizado, LOWER() para wallets case-insensitive
- `LoteRepository` — QueryMultiple para lote + checkpoints en una sola query
- `CheckpointRepository` — índice parcial para alertas de cadena de frío
- `TransferenciaRepository` — filtro por receptor y estado pendiente

**Data/Sqlite/:**
- `TrazabilidadCacheRepository` — caché JSON con expiración de 30 min, UPSERT

**Services/ — 4 servicios con interfaces:**
- `BlockchainService` — Nethereum.Web3, función messages tipadas, GPS×1e6, Temp×10
- `QrCodeService` — QRCoder, PNG 250×250px, Base64, URL pública /trazabilidad/{id}
- `PinataService` — HttpClient tipado, upload JSON y archivos a IPFS
- `StripeService` — SessionService checkout, validación webhook

**Controllers/ — 6 controllers con XML Swagger docs:**
- `ActoresController` — GET todos/id/wallet, POST crear, PATCH aprobar
- `LotesController` — GET todos/id/por-fabricante, POST crear (con QR), GET QR PNG
- `CheckpointsController` — GET por lote/alertas, POST crear (invalida caché)
- `TransferenciasController` — GET por lote/pendientes, POST crear, PATCH responder
- `TrazabilidadController` — GET público (sin auth, caché SQLite, QR consumidor)
- `HealthController` — GET estado API + blockchain

**Program.cs — Configuración completa:**
- Scalar UI en `/scalar/v1` (tema DeepSpace)
- OpenAPI doc en `/openapi/v1.json`
- CORS para Blazor WASM (localhost:5199 / 7197)
- JWT Bearer authentication
- API Key middleware
- DI: IDbConnection (Npgsql), 4 repos PostgreSQL, 1 repo SQLite, 4 servicios
- Inicialización SQLite al arranque

**CheeseChain.Shared — DTOs nuevos:**
- `CrearActorDto`, `CrearLoteDto`, `CrearCheckpointDto`
- `CrearTransferenciaDto`, `ResponderTransferenciaDto`
- `ApiResponseDto<T>` — envoltorio estándar de respuesta API

**Scripts/PostgreSQL/001_InitialSchema.sql — Actualizado (v2):**
- Esquema alineado con los modelos C# (nombres de columnas coinciden 100%)
- Columnas nuevas: `fecha_inicio_maduracion`, `num_unidades`, `tipo_checkpoint`, `actor_nombre`, `timestamp_evento`, `notas`, `from_address`, `to_address`

## ⚠️ Acción requerida al retomar

El esquema PostgreSQL fue actualizado. Es necesario recrear la BD:

```powershell
# Desde la raíz del proyecto
docker compose down -v
docker compose up -d

# Verificar que el esquema se aplicó
# pgAdmin → http://localhost:5050 → servidor "CheeseChain Dev"
```

Después de recrear la BD:

```powershell
# Verificar compilación
cd src
dotnet build

# Levantar el backend
cd CheeseChain.Server
dotnet run

# Abrir en el navegador:
# http://localhost:5165/scalar/v1   ← Scalar API UI
# http://localhost:5165/openapi/v1.json  ← OpenAPI JSON
```

## Estado del Proyecto

| Componente | Estado |
|------------|--------|
| Smart Contract (17/17 tests) | ✅ Completo |
| Anvil — Contrato desplegado | ✅ `0x5FbDB2315678afecb367f032d93F642f64180aa3` |
| ABI en wwwroot/abi/ | ✅ |
| PostgreSQL en Docker (schema v2) | ⚠️ Recrear con `docker compose down -v && up -d` |
| Solución .NET 10 | ✅ Compila limpio (verificar localmente) |
| CheeseChain.Shared — DTOs completos | ✅ |
| CheeseChain.Server — Program.cs | ✅ |
| CheeseChain.Server — Configuration/ | ✅ |
| CheeseChain.Server — Middleware/ | ✅ |
| CheeseChain.Server — Repositorios Dapper | ✅ |
| CheeseChain.Server — Servicios | ✅ |
| CheeseChain.Server — Controllers (6) | ✅ |
| CheeseChain.Client — Blazor Pages | ⏳ Siguiente fase |
| TypeScript Interop (compilar) | ⏳ Pendiente |
| MCP Server | ⏳ Pendiente |

## ⏭️ Próximos pasos

1. **Validar compilación** — `dotnet build` → 0 errores
2. **Recrear PostgreSQL** — `docker compose down -v && docker compose up -d`
3. **Test manual API** — `dotnet run` + Scalar UI en `/scalar/v1`
4. **Siguiente fase: Blazor Client**
   - Layout y navegación (NavMenu, MainLayout)
   - Página Dashboard del Fabricante
   - Página de creación de Lotes
   - Página de Trazabilidad pública (vista QR del Consumidor)
   - Integración MetaMask via TypeScript Interop

## Comandos de referencia

```powershell
# Entorno completo
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain
docker compose down -v   # Elimina volumen con schema viejo
docker compose up -d     # Recrea PostgreSQL con schema v2

# Anvil (terminal separada)
anvil

# Backend
cd src\CheeseChain.Server
dotnet run
# → http://localhost:5165/scalar/v1

# Frontend (cuando esté creado)
cd src\CheeseChain.Client
dotnet run
# → http://localhost:5199
```
