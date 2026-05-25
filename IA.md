# IA.md — Retrospectiva del Uso de Inteligencia Artificial

## TFM 2 · Máster en Blockchain con IA · CheeseChain

---

## 2.1. IAs usadas

| IA | Rol | Uso principal |
|---|---|---|
| **Claude Sonnet 4.5 / 4.6** (Anthropic) | Asistente principal de desarrollo | Diseño de arquitectura, escritura de código Solidity + C# + Blazor, depuración de errores, generación de tests, creación del MCP server |
| **Claude Code / Cowork** | Agente de ficheros y terminal | Lectura, escritura y edición de ficheros del proyecto; ejecución de comandos en el workspace |
| **Claude in Chrome** | Navegador asistido | Verificación de documentación oficial (Nethereum, Foundry Book, Dapper) |

### Herramientas auxiliares usadas con la IA

- **Claude Agent SDK** — para el modo Cowork con acceso a ficheros del proyecto
- **MCP propio (CheeseChain Foundry MCP)** — construido como parte del TFM; envuelve `forge`, `cast` y `anvil` como herramientas MCP
- **Postman / Scalar** — para verificar manualmente los endpoints de la API generada con asistencia IA

---

## 2.2. Tiempo consumido aproximado

### Smart Contract (`sc/`)

| Fase | Tiempo estimado |
|---|---|
| Diseño de structs, enums y mappings | ~1 h |
| Implementación de funciones (actores, lotes, checkpoints, transferencias) | ~2 h |
| Depuración de bindings Nethereum (struct anidado bug) | ~1.5 h |
| Escritura de tests Foundry (`CheeseChain.t.sol`) | ~2 h |
| Creación de scripts `Deploy.s.sol` y `Seed.s.sol` | ~1 h |
| **Total smart contract** | **~7.5 h** |

### Frontend + Backend (`src/`)

| Fase | Tiempo estimado |
|---|---|
| Arquitectura: solución .NET 8, proyectos Client/Server/Shared | ~1 h |
| Backend — repositorios Dapper, interfaces, DTOs | ~3 h |
| Backend — controllers (Lotes, Checkpoints, Transferencias, Auth, Admin) | ~3 h |
| Backend — servicios (BlockchainService, AuthService, QrCodeService, SyncService) | ~4 h |
| Backend — middleware (AuditMiddleware, ApiKeyMiddleware) | ~1.5 h |
| Frontend — fundación Blazor (Program.cs, layouts, servicios) | ~2 h |
| Frontend — Dashboard autenticado (carrusel, drawers, theming por rol) | ~5 h |
| Frontend — Página pública Trazabilidad (chart, timeline, Leaflet) | ~3 h |
| Frontend — AdminPanel + sincronización blockchain | ~1.5 h |
| Frontend — drawers Checkpoint y Transferencia | ~3 h |
| Frontend — dashboard por rol + panel transferencias pendientes | ~2 h |
| CSS / Design System (variables, componentes, responsive) | ~3 h |
| Depuración y corrección de errores (ver sección 2.3) | ~4 h |
| Compra consumidor: Stripe real, selector cantidad, stock tracking, fix HttpClient | ~4 h |
| **Total frontend + backend** | **~40 h** |

### MCP Server

| Fase | Tiempo estimado |
|---|---|
| Diseño e implementación `mcp-server/src/index.ts` | ~2 h |
| `tsconfig.json`, `package.json`, `README.md` | ~0.5 h |
| **Total MCP server** | **~2.5 h** |

### **Tiempo total estimado: ~50 h**

> **Nota:** La IA aceleró el desarrollo de forma significativa. Sin asistencia IA, el tiempo estimado habría sido de 150–200 h para la misma calidad de código y funcionalidad.

---

## 2.3. Errores más habituales al usar la IA

### a) Saturación de contexto en sesiones largas

**Descripción:** A lo largo de sesiones largas, el contexto de la IA se saturaba y comenzaba a perder coherencia sobre qué archivos ya existían, qué funciones ya estaban implementadas, y qué errores ya habían sido corregidos.

**Síntoma:** La IA regeneraba código que ya existía, o sugería cambios que entraban en conflicto con implementaciones anteriores.

**Solución adoptada:** Escritura periódica de `CLAUDE.md` como "checkpoint" de estado del proyecto, con estructura, features implementadas, pendientes y lecciones aprendidas. Esto permitía reiniciar sesiones sin perder contexto útil.

---

### b) Tipos incorrectos en Nethereum (struct anidado bug)

**Descripción:** Al intentar leer un `struct` de Solidity que contenía arrays dinámicos (como `uint256[] checkpointIds`) desde C# con Nethereum, la deserialización fallaba silenciosamente o producía valores incorrectos.

**Síntoma:** `getLote()` devolvía un objeto con campos vacíos; `getCheckpointsDeLote()` siempre devolvía array vacío.

**Raíz del problema:** Nethereum requiere definir clases POCO exactas con atributos `[Parameter]` correctamente anotados para structs complejos. Sin estos atributos, la deserialización ABI falla.

**Solución adoptada:** Eliminar la dependencia de llamadas directas on-chain para lectura de datos; en su lugar, usar PostgreSQL como fuente de verdad para lecturas, y la blockchain solo para escrituras (registro inmutable). El `SyncService` mantiene ambas fuentes sincronizadas.

---

### c) Errores de ciclo de vida en Blazor WASM

**Descripción:** La IA sugería usar `OnInitialized` o `OnInitializedAsync` para llamadas a JS Interop (MetaMask, charts), lo que fallaba en Blazor WASM porque el DOM no está listo en esa fase.

**Síntoma:** Excepción `JavaScript interop calls cannot be issued at this time` en la consola del navegador.

**Solución:** Mover todas las llamadas JS a `OnAfterRenderAsync(bool firstRender)` con el guard `if (firstRender)`.

---

### d) Conflicto @bind / @oninput en Blazor (error RZ10008)

**Descripción:** La IA generaba inputs con `@bind` (que internamente usa `oninput`) y `@oninput` explícito de forma simultánea.

**Síntoma:** Error de compilación `RZ10008: Specified event 'oninput' is used two or more times for this element`.

**Solución:** Reemplazar `@bind` por `value=@_campo` + `@oninput` exclusivo, o usar `@bind:event="oninput"` sin `@oninput` adicional.

---

### e) Locale decimal en Blazor (coma vs. punto)

**Descripción:** Los inputs de temperatura usaban `type="number"`, que en navegadores con locale español envían la coma como separador decimal. Solidity y la API esperan punto decimal.

**Síntoma:** `double.TryParse("4,5")` fallaba → temperatura interpretada como 0 → alerta de cadena de frío errónea.

**Solución:**
```csharp
// Usar type="text" con inputmode="decimal" en lugar de type="number"
<input type="text" inputmode="decimal" value="@_temp"
       @oninput="e => SetTemp(e.Value?.ToString())" />

private void SetTemp(string? raw)
{
    var normalizado = (raw ?? "").Replace(',', '.');
    if (double.TryParse(normalizado,
            NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
        _dto.Temperatura = val;
}
```

---

### f) Registro de actores en blockchain — restricción `msg.sender`

**Descripción:** El contrato Solidity exige que cada actor llame a `registrarActor()` con su propia wallet (`msg.sender`). La IA sugería que el backend (con la private key del admin) registrara actores en su nombre, lo que el contrato rechazaba con `revert`.

**Síntoma:** Error `Actor no registrado on-chain` al crear checkpoints o transferencias tras reinicio de Anvil.

**Solución:** No intentar registrar actores desde el backend. En cambio, implementar el botón "Sincronizar blockchain" en el AdminPanel que llama a `POST /api/v1/seed/sync`, el cual re-registra los actores aprobados en PostgreSQL directamente al contrato usando las private keys conocidas del entorno de desarrollo.

---

### g) Cuerpo HTTP vacío en errores del backend (AuditMiddleware)

**Descripción:** El `AuditMiddleware` leía el body del request antes que el controller, agotando el stream. Cuando el controller lanzaba una excepción no capturada, el response llegaba vacío al cliente.

**Síntoma:** `Unexpected end of JSON input` en el cliente Blazor al parsear la respuesta de error.

**Solución:** Envolver todos los controllers con `try-catch` que siempre devuelvan JSON bien formado; y configurar `EnableBuffering()` en el middleware para que el body del request pueda leerse múltiples veces.

---

### h) Imágenes Unsplash bloqueadas por CORP/COEP

**Descripción:** La imagen de Unsplash se cargaba correctamente, pero el navegador la bloqueaba al mostrarla en el `<img>` del dashboard.

**Síntoma:** `ERR_BLOCKED_BY_RESPONSE` en la consola del navegador.

**Causa:** .NET en modo dev envía `Cross-Origin-Embedder-Policy: require-corp`. Las imágenes externas necesitan el header `Cross-Origin-Resource-Policy: cross-origin` para ser embebidas.

**Solución:** Crear un endpoint proxy en el backend (`GET /api/v1/proxy/image?url=...`) que descarga la imagen server-side y la sirve con los headers correctos, evitando el problema cross-origin en el cliente.

---

### i) Nombres de enum en inglés vs. español

**Descripción:** La IA en ocasiones generaba código C# usando nombres de enum en español (`ActorStatus.Aprobado`, `ActorStatus.Pendiente`) cuando el enum en el proyecto Shared usa nombres en inglés (`Approved`, `Pending`, `Rejected`, `Canceled`).

**Síntoma:** Error de compilación `CS0117: 'ActorStatus' does not contain a definition for 'Aprobado'`.

**Solución:** Documentar en `CLAUDE.md` que todos los enums del proyecto usan convención en inglés, y establecer este como referencia obligatoria al inicio de cada sesión.

---

### j) HttpClient incorrecto en Blazor WASM — Stripe silently calls wrong server

**Descripción:** La página `Trazabilidad.razor` usaba `@inject HttpClient Http` para llamar al endpoint de Stripe en el backend.

**Síntoma:** Error genérico "No se pudo iniciar el pago. Inténtalo de nuevo." sin información adicional. El backend (puerto 5165) no recibía ninguna petición.

**Causa raíz:** `@inject HttpClient Http` en Blazor WASM inyecta el cliente HTTP **por defecto**, cuya `BaseAddress` apunta al host Blazor (`localhost:5199`), no al backend API (`localhost:5165`). Las peticiones llegaban al servidor estático de Blazor, que devolvía 404, y el cliente lo interpretaba como error genérico.

**Solución:** Eliminar `@inject HttpClient Http` de la página. Encapsular todas las llamadas al backend dentro de `TrazabilidadService`, que recibe el `HttpClient` con nombre correcto configurado en `Program.cs` del cliente Blazor. Regla general: nunca usar `HttpClient` genérico en páginas que llaman a la API — siempre usar servicios.

---

### k) Error de compilación RZ1010 — bloque @{} después de @foreach en Razor

**Descripción:** Al añadir variables locales calculadas (`var precioPorKg = ...`) en el template Razor después de un bucle `@foreach`, el compilador Razor lanzaba un error de compilación.

**Síntoma:** `Error RZ1010: Unexpected '{' after '@' character. Only valid identifiers, keywords, comments, '(' and '{' are valid at the start of a code block and only comments are allowed inside the '@' character.`

**Causa raíz:** El parser de Razor no puede colocar bloques `@{ }` de código arbitrario en el mismo nivel de scope que una estructura `@foreach` o `@if` que le precede.

**Solución:** Mover todos los valores calculados a propiedades C# computadas en el bloque `@code { }` de la página (por ejemplo, `private double PrecioUnidad => ...`, `private int Disponibles => ...`). No usar variables locales inline en la plantilla Razor cuando haya estructuras de control en el mismo scope.

---

## 2.4. Ficheros de los chats de la IA

Los chats de trabajo con Claude se almacenaron como transcripciones en el sistema de sesiones de Claude Cowork. Las sesiones principales fueron:

| Sesión | Contenido principal |
|---|---|
| Sesión 1 | Diseño del smart contract, structs, enums, funciones principales |
| Sesión 2 | Tests Foundry, script Deploy, script Seed |
| Sesión 3 | Backend .NET: repositorios, controllers, servicios, middleware |
| Sesión 4 | AuthController, AuthService (JWT + verificación de firma Ethereum) |
| Sesión 5 | Frontend Blazor: estructura base, servicios, páginas base |
| Sesión 6 | Dashboard autenticado, carrusel, drawers de checkpoint y transferencia |
| Sesión 7 | AdminPanel, sincronización blockchain, fixes de errores (Unsplash, locale, enum) |
| Sesión 8 | Dashboard por rol, transferencias pendientes, MCP server, IA.md |
| Sesión 9 | Testing end-to-end: fix Stripe (HttpClient incorrecto), fix vendedor mostrado (TipoActor con espacio), selector cantidad +/−, stock tracking `unidades_vendidas`, endpoint `/vender`, migración 002 PostgreSQL, fix RZ1010 Razor |

Las transcripciones completas (formato `.jsonl`) están disponibles en:
```
%APPDATA%\Claude\local-agent-mode-sessions\
```

---

## Reflexión final

El uso de IA en este proyecto fue determinante para:

1. **Velocidad de prototipado**: La arquitectura completa (Solidity + .NET + Blazor) se diseñó y ejecutó en días en lugar de semanas.

2. **Calidad del código**: La IA generó código idiomático, correctamente documentado con XML comments para Scalar/Swagger, y con manejo de errores explícito desde el principio.

3. **Detección temprana de problemas**: Al describir la arquitectura, la IA anticipó problemas como la restricción `msg.sender` en Solidity, el ciclo de vida de Blazor WASM, y la compatibilidad de tipos con Nethereum.

4. **Aprendizaje acelerado**: Las explicaciones de la IA sobre las causas raíz de cada error (no solo la corrección inmediata) aceleraron la comprensión de tecnologías nuevas como Nethereum, Dapper, Blazor WASM y el protocolo MCP.

El mayor riesgo identificado fue la **dependencia excesiva** en la IA para generar código sin entender completamente su funcionamiento interno. La estrategia adoptada para mitigarlo fue revisar y ejecutar manualmente cada bloque de código antes de integrarlo, y documentar las decisiones técnicas en `CLAUDE.md` y en este `IA.md`.

---

*Última actualización: Mayo 2026 — Sesión 9 añadida (Stripe real, stock tracking, fixes RZ1010 y HttpClient)*
