# 🎬 Guía de Demo — CheeseChain TFM (Video Loom 5 min)

> **Objetivo**: Demostrar el flujo completo de la DApp en un único video de 5 minutos.
> Prepará todo antes de grabar. Durante la grabación solo seguí el script.

---

## ✅ PREPARACIÓN PREVIA (hacer ANTES de abrir Loom)

### Terminal 1 — Blockchain local Anvil
```bash
anvil
```
Dejá esta terminal visible en segundo plano. Anvil tiene que mostrar las cuentas y el bloque 0.

### Terminal 2 — Desplegar contrato + Seed
```bash
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\sc

# Desplegar
forge script script/Deploy.s.sol \
  --rpc-url http://localhost:8545 \
  --private-key 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 \
  --broadcast

# Sembrar actores y estado inicial
forge script script/Seed.s.sol \
  --rpc-url http://localhost:8545 \
  --private-key 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 \
  --broadcast
```

### Terminal 3 — Backend .NET
```bash
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\src
dotnet run --project CheeseChain.Server
```
Esperá a ver `Now listening on: https://localhost:5001` antes de continuar.

### Terminal 4 — (opcional, si corres cliente separado)
El backend sirve el cliente Blazor WASM directamente, no necesitás terminal extra.

### MetaMask — Configuración de cuentas
Asegurate de tener las 4 wallets importadas con la red **Anvil Local**:

| Rol | Address |
|-----|---------|
| 👑 Admin | `0xf39Fd...92266` |
| 🧀 Fabricante | `0x70997...79C8` |
| 🚚 Hub Logístico | `0x3C44C...3BC` |
| 🏪 Comercio | `0x90F79...906` |

**Red Anvil:**
- RPC URL: `http://localhost:8545`
- Chain ID: `31337`

### Sincronizar actores con la DB
Una vez corriendo el backend, abrí en el navegador:
```
https://localhost:5001/scalar
```
Ejecutá el endpoint `POST /api/v1/seed/sync` (o `GET /api/v1/seed/sync`) para poblar PostgreSQL con los actores del contrato.

### Stripe — tarjeta de prueba
Tené a mano:
- **Número**: `4242 4242 4242 4242`
- **Fecha**: cualquier futura, ej: `12/26`
- **CVC**: `123`

---

## 🎬 SCRIPT DE GRABACIÓN — 5 MINUTOS

> Tip: grabá con Chrome a pantalla completa, sin barras de herramientas visibles. Usá Loom con micrófono activado.

---

### ⏱️ MIN 0:00–0:45 — Intro + Arquitectura

**Pantalla**: Mostrá el README o un diagrama simple (podés abrir `img/` del proyecto).

**Qué decís:**
> "CheeseChain es una DApp de trazabilidad de quesos madurados construida sobre Ethereum con Solidity, un backend .NET 10 con ASP.NET Core, Blazor WebAssembly como frontend y PostgreSQL como base de datos. Los checkpoints de la cadena logística se registran on-chain, los certificados van a IPFS via Pinata, y el pago entre actores usa Stripe."

> "El flujo es: Fabricante crea el lote → transfiere al Hub Logístico → Hub transfiere al Comercio → el Comercio lo pone en venta → el Consumidor escanea el QR y ve todo sin necesidad de wallet."

**Pantalla**: Mostrá brevemente el terminal con Anvil corriendo (bloque minando).

---

### ⏱️ MIN 0:45–1:30 — Smart Contracts + Tests Foundry

**Pantalla**: Terminal con los tests.

```bash
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\sc
forge test -v
```

**Qué decís:**
> "El contrato CheeseChain.sol está completamente testeado con Foundry. Los 17 tests pasan — cubren registro de actores, creación de lotes, control de roles, checkpoints, cadena de frío y transferencias entre actores."

Mostrá el output de `forge test` con los 17 ✓ en verde.

---

### ⏱️ MIN 1:30–2:30 — Rol Fabricante — Crear lote + Checkpoint

**Pantalla**: Abrí `https://localhost:5001` en Chrome.

1. **Conectar MetaMask** como **Fabricante** (`0x70997...79C8`)
2. Click en "Conectar MetaMask" → MetaMask se abre → confirmar.
3. El Dashboard muestra rol **Fabricante** con el color verde.
4. Click en **"+ Nuevo Lote"**.
5. Completar:
   - Tipo: `Manchego Curado D.O.P.`
   - Denominación: `D.O.P. La Mancha`
   - Fechas: elaboración hoy, maduración +7 días, caducidad +365 días
   - Gramos: `5000`, Unidades: `50`
   - Temp. 4°C / 8°C, Humedad 80% / 95%
6. Click **"Crear Lote"** → MetaMask pide confirmación → Firmar.
7. Sale el **QR generado** — mostralo en cámara un segundo.

**Qué decís:**
> "El lote queda registrado on-chain y el QR de trazabilidad pública se genera automáticamente. Ahora registramos el primer checkpoint de fabricación."

8. En la card del lote, click **"Checkpoint"**.
9. Completar: Tipo `🏭 Fabricación`, Temperatura `5.5`, Humedad `85`, Ubicación `Quesería La Mancha`, coordenadas opcionales.
10. Click **"Registrar"** → firma MetaMask → éxito con TxHash.

---

### ⏱️ MIN 2:30–3:15 — Transferencia Fabricante → Hub (con Stripe)

**Pantalla**: Seguir en el Dashboard como Fabricante.

1. En la card del lote, click **"Transferir"**.
2. Seleccionar destinatario: `Hub Logístico`.
3. Se calcula el precio automáticamente (3€/kg × 5 kg = 15€).
4. Paso 2 muestra el formulario de pago Stripe real.
5. Ingresar tarjeta de prueba: `4242 4242 4242 4242 | 12/26 | 123`.
6. Click **"Pagar y Transferir"** → MetaMask confirma la transacción on-chain.

**Qué decís:**
> "El pago Stripe y la transferencia blockchain ocurren de forma atómica — primero se procesa el pago y luego se registra la transferencia en el smart contract."

---

### ⏱️ MIN 3:15–3:45 — Hub → Comercio (resumen rápido)

**Pantalla**: Cambiar a cuenta Hub en MetaMask.

1. Cambiar wallet a Hub Logístico en MetaMask → refrescar la página.
2. El Dashboard muestra **"Transferencias pendientes"** con badge de notificación.
3. Click en la transferencia pendiente → **"Aceptar"** → firma → checkpoint `🚚 Llegada al Hub`.
4. Transferir al Comercio (igual que antes, pero más rápido — podés acelerar la narración).

**Qué decís:**
> "El Hub acepta la transferencia, registra el checkpoint de llegada con temperatura y geolocalización, y reenvía el lote al Comercio Detallista."

---

### ⏱️ MIN 3:45–5:00 — Vista del Consumidor (página pública QR)

**Pantalla**: Abrí una nueva ventana de incógnito (sin MetaMask).

Navegá a:
```
https://localhost:5001/trazabilidad/1
```

**Qué decís:**
> "Esta es la página pública que ve el consumidor al escanear el código QR del queso. No necesita wallet ni MetaMask — es solo una URL."

Mostrá en orden:
1. **Hero**: nombre del queso, fabricante, estado y fecha de caducidad.
2. **Barra de progreso** de la cadena logística (Fabricación → Hub → Comercio → Consumidor).
3. **Gráfico de temperatura y humedad** a lo largo de la ruta.
4. **Mapa Leaflet** con los puntos de la cadena (si tenés coordenadas cargadas).
5. **Timeline de checkpoints** — cada evento con actor, temperatura, y chip "Cadena de frío OK".
6. **Sección de compra** — click en **"Comprar con Stripe"**.
7. La página redirige al Checkout de Stripe → mostrá brevemente la página de pago de Stripe.
8. Volvé con `Esc` o cerrá la pestaña.

**Qué decís:**
> "Toda la cadena de custodia está registrada de forma inmutable en blockchain — el consumidor puede verificar que su queso Manchego viajó siempre entre 4 y 8 grados, sin ninguna ruptura de cadena de frío."

**Cierre (últimos 5 segundos):**
> "CheeseChain — trazabilidad inmutable, del queso al consumidor. Gracias."

---

## 🃏 TARJETA DE ACCIONES RÁPIDAS (tenerla impresa al grabar)

```
FORGE TEST       →  forge test -v (sc/)
BACKEND          →  https://localhost:5001
SCALAR           →  https://localhost:5001/scalar
TRAZABILIDAD     →  https://localhost:5001/trazabilidad/1
STRIPE TEST CARD →  4242 4242 4242 4242 | 12/26 | 123

WALLETS:
  Admin     0xf39Fd...92266  PK: 0xac0974...
  Fabricante 0x70997...79C8  PK: 0x59c699...
  Hub        0x3C44C...3BC   PK: 0x5de411...
  Comercio   0x90F79...906   PK: 0x7c8521...
```

---

## ⚠️ POSIBLES PROBLEMAS Y SOLUCIONES RÁPIDAS

| Problema | Solución |
|----------|----------|
| MetaMask pide cambiar de red | Click en "Cambiar a Anvil Local" |
| "Nonce incorrecto" en MetaMask | Settings → Advanced → Reset Account |
| El backend no arranca | Verificar que Docker + PostgreSQL estén corriendo |
| Stripe da error | Verificar que `appsettings.Development.json` tenga la `sk_test_` actualizada |
| Página de trazabilidad en blanco | Verificar que el lote tenga al menos 1 checkpoint registrado |
| `forge test` falla | `cd sc && forge install && forge build` primero |

---

## 📋 CHECKLIST ANTES DE GRABAR

- [ ] Anvil corriendo (Terminal 1)
- [ ] Contrato desplegado y Seed ejecutado (Terminal 2)
- [ ] Backend .NET corriendo en `localhost:5001` (Terminal 3)
- [ ] PostgreSQL corriendo (Docker)
- [ ] Sync de actores ejecutado vía Scalar
- [ ] MetaMask con las 4 wallets importadas en red Anvil
- [ ] Chrome principal: `localhost:5001` (con MetaMask)
- [ ] Chrome incógnito: `localhost:5001/trazabilidad/1` listo
- [ ] Tarjeta Stripe de prueba a mano: `4242...`
- [ ] `forge test` pasando los 17 tests en verde
- [ ] Audio del micrófono testeado en Loom
- [ ] Pantalla limpia (cerrar Slack, correo, notificaciones)
