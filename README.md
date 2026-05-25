# 🧀 CheeseChain — Trazabilidad de Quesos Madurados con Blockchain

## TFM 2 · Máster en Blockchain con IA

**Plataforma descentralizada para la trazabilidad de quesos madurados (alimentos perecederos), desde el fabricante hasta el consumidor final, con verificación mediante código QR y georreferenciación de rutas logísticas.**

📄 **[Instrucciones Generales de Entrega - TFM](./Instrucciones%20Generales%20de%20Entrega%20-%20TFM%202c00249c79f781e69c36da256cd077f0.md)**
📋 **[Especificación técnica del TFM 2](./TFM%202%20Trazabilidad%20Log%C3%ADstica%20con%20Blockchain.md)**

---

## 🎯 Objetivos del Proyecto

**CheeseChain** es el proyecto final donde construirás desde cero una DApp completa para gestionar la trazabilidad de **quesos madurados** a lo largo de su cadena de distribución: desde la quesería fabricante hasta el consumidor, garantizando control de temperatura, humedad y condiciones de maduración en cada etapa.

### 📚 Objetivos de Aprendizaje

1.  **Desarrollo de Smart Contracts**: Programar contratos inteligentes en Solidity adaptados al dominio quesero
2.  **Testing Blockchain**: Escribir y hacer pasar tests unitarios con Foundry
3.  **Aplicaciones Descentralizadas (DApps)**: Construir un frontend completo en Blazor WebAssembly que interactúe con blockchain
4.  **Gestión de Roles y Permisos**: Implementar el flujo Fabricante → Hub Logístico → Comercio Detallista → Consumidor
5.  **Integración Web3**: Conectar Blazor con MetaMask usando Nethereum y TypeScript Interop
6.  **QR de Trazabilidad Pública**: El consumidor escanea un QR y ve el historial completo sin necesidad de wallet
7.  **Georreferenciación**: Registrar coordenadas GPS en cada checkpoint y visualizarlas en Leaflet

### Objetivo relacionado con la IA

1.  Uso de la Inteligencia Artificial para el desarrollo del proyecto.
2.  Retrospectiva del uso de la IA. (HACER UN FICHERO **IA.md**)
    - 2.1. IAs usadas
    - 2.2. Tiempo consumido aproximado separando el smart contract y el frontend
    - 2.3. Errores más habituales analizando los chats de la IA
    - 2.4. Ficheros de los chats de la IA
3.  Construcción de un MCP que envuelva los CLI de Foundry: anvil, cast, forge
4.  Opcional: Manejo del contrato inteligente en la aplicación con IA

### 🏗️ Objetivos Técnicos

Tu aplicación final debe implementar:

  - **Registro inmutable de lotes** de queso con atributos específicos (tipo, maduración, temperatura, humedad)
  - **Flujo controlado** entre actores: Fabricante → Hub Logístico → Comercio Detallista → Consumidor
  - **Control de cadena de frío**: cada checkpoint registra temperatura y humedad en blockchain
  - **Georreferenciación**: coordenadas GPS en cada evento logístico, visualizadas en mapa Leaflet
  - **QR de trazabilidad pública**: página accesible sin wallet que muestra el historial completo del lote
  - **Almacenamiento IPFS**: certificados, fotos del queso y documentos sanitarios via Pinata
  - **Pagos inter-localidades**: integración Stripe + TOKEN para transacciones entre actores
  - **Gestión de roles** con aprobación por administrador
  - **Interfaz intuitiva** para todos los roles del sistema

### 🖼️ Vista Previa de la Aplicación

## Implementación de referencia: (url pendiente)

## 🏭 Actores del Sistema

El flujo de la cadena quesera va de izquierda a derecha. Cada actor solo puede transferir al siguiente eslabón; el consumidor accede a la trazabilidad mediante QR sin necesidad de wallet:

```
🧀 Fabricante  →  🚚 Hub Logístico  →  🏪 Comercio Detallista  →  📱 Consumidor (QR)
```

### 1\. 🧀 **Fabricante**

  - **Función**: Crea y registra lotes de queso en el sistema
  - **Permisos**: Crear lotes con todos sus atributos (tipo, maduración, temperatura requerida, humedad, fecha elaboración, fecha caducidad), transferir solo a Hub Logístico
  - **Datos que registra**: coordenadas GPS de la quesería, foto del lote (IPFS), certificados sanitarios (IPFS), temperatura y humedad en origen
  - **Ejemplos**: Queserías artesanales, empresas lácteas, cooperativas queseras

### 2\. 🚚 **Hub Logístico**

  - **Función**: Centro de distribución intermedio; recibe lotes del fabricante y los despacha a los comercios
  - **Permisos**: Recibir lotes de Fabricante, registrar checkpoints de tránsito con geolocalización, transferir solo a Comercio Detallista
  - **Datos que registra**: coordenadas GPS del hub, temperatura y humedad durante el tránsito, incidencias (ruptura de cadena de frío, daños), timestamp de entrada/salida
  - **Ejemplos**: Almacenes frigoríficos, plataformas logísticas, centros de distribución alimentaria

### 3\. 🏪 **Comercio Detallista**

  - **Función**: Punto de venta final; recibe el lote y pone a disposición del consumidor con código QR
  - **Permisos**: Recibir lotes de Hub Logístico, confirmar recepción, generar QR de trazabilidad pública
  - **Datos que registra**: coordenadas GPS del comercio, condiciones de almacenamiento en tienda, temperatura en cámara
  - **Ejemplos**: Supermercados, tiendas de quesos, mercados gourmet, restaurantes

### 4\. 📱 **Consumidor**

  - **Función**: Punto final de la cadena; escanea el QR del producto
  - **Permisos**: Solo lectura — accede a la trazabilidad completa del lote en una página pública sin necesidad de wallet ni MetaMask
  - **Ve en el QR**: Origen (quesería), tipo de queso, tiempo de maduración, toda la ruta en mapa Leaflet, temperaturas y humedades registradas, certificados sanitarios
  - **Ejemplos**: Clientes en tienda, compradores online

### 5\. 👑 **Admin (Administrador)**

  - **Función**: Gestiona el sistema y aprueba actores
  - **Permisos**: Aprobar/rechazar registros de Fabricantes, Hubs y Comercios; supervisar el sistema
  - **Nota**: Rol único del creador del contrato (primera cuenta de Anvil)

-----

## 🛠️ Prerequisitos e Instalación

### 📋 Requisitos del Sistema

Antes de comenzar, asegúrate de tener instalado:

1.  **.NET SDK 8.0** (o superior)

    ```bash
    # Verificar versión
    dotnet --version
    # Debe mostrar 8.x.x o superior
    ```

2.  **Git**

    ```bash
    git --version
    ```

3.  **Foundry** (para smart contracts)

    ```bash
    # Instalar Foundry
    curl -L https://foundry.paradigm.xyz | bash
    foundryup

    # Verificar instalación
    forge --version
    anvil --version
    ```

4.  **MetaMask Browser Extension**

      - Instalar desde [metamask.io](https://metamask.io/)
      - Crear una wallet de prueba

### 🔧 Configuración del Entorno

El siguiente diagrama muestra cómo interactúan las diferentes herramientas en tu entorno de desarrollo local (Foundry, Anvil, Blazor WebAssembly y MetaMask):

![Arquitectura del Entorno de Desarrollo Local](img/Arquitectura%20del%20Entorno%20de%20Desarrollo%20Local.png)

#### 1\. **Estructura del Repositorio**

El proyecto vive en `ProyectosBlockchain/CheeseChain/` y **no se clona** — se construye desde cero:

```
CheeseChain/
├── sc/                              # Foundry — Smart Contracts
│   ├── src/CheeseChain.sol          # Contrato principal
│   ├── script/Deploy.s.sol          # Script de despliegue
│   ├── test/CheeseChain.t.sol       # Tests unitarios
│   └── foundry.toml
│
├── src/                             # Solución .NET
│   ├── CheeseChain.Client/          # 🖥️  Blazor WebAssembly (frontend)
│   │   ├── Pages/                   # Páginas Razor
│   │   │   ├── Index.razor          # Landing / Login
│   │   │   ├── Dashboard.razor      # Panel con mapa Leaflet
│   │   │   ├── Trazabilidad.razor   # ⭐ Página pública QR (sin wallet)
│   │   │   ├── Perfil.razor
│   │   │   ├── Lotes/               # Crear, ver, checkpoint, transferir
│   │   │   ├── Transferencias/
│   │   │   └── Admin/               # Aprobar actores
│   │   ├── Components/              # Componentes Razor reutilizables
│   │   │   ├── UI/                  # Button, Card, Badge, Alert
│   │   │   ├── Header.razor
│   │   │   ├── MapaLeaflet.razor
│   │   │   └── CheckpointTimeline.razor
│   │   ├── Services/
│   │   │   ├── ContractConfig.cs    # Cuentas Anvil + dirección contrato
│   │   │   ├── ContractService.cs   # Nethereum — interacción blockchain
│   │   │   └── Web3Service.cs       # Estado global de conexión MetaMask
│   │   ├── Interop/                 # TypeScript compilado a wwwroot/js/
│   │   │   ├── MetaMaskInterop.ts
│   │   │   └── LeafletInterop.ts
│   │   └── wwwroot/
│   │       ├── index.html
│   │       ├── css/                 # TailwindCSS output
│   │       ├── js/                  # TS compilado (MetaMask + Leaflet)
│   │       └── abi/                 # ABI copiado de sc/out/
│   │
│   ├── CheeseChain.Server/          # 🔧  ASP.NET Core 8.0 (backend)
│   │   ├── Controllers/
│   │   │   ├── LotesController.cs
│   │   │   ├── ActoresController.cs
│   │   │   ├── CheckpointsController.cs
│   │   │   ├── TransferenciasController.cs
│   │   │   └── TrazabilidadController.cs   # Endpoint público para QR
│   │   ├── Data/
│   │   │   ├── PostgreSQL/          # Repositorios Dapper — PostgreSQL (principal)
│   │   │   │   ├── LoteRepository.cs
│   │   │   │   ├── ActorRepository.cs
│   │   │   │   └── TransferenciaRepository.cs
│   │   │   ├── Sqlite/              # Repositorios Dapper — SQLite (caché QR)
│   │   │   │   └── TrazabilidadCacheRepository.cs
│   │   │   ├── Interfaces/          # ILoteRepository, IActorRepository...
│   │   │   └── DbInitializer.cs     # Crea tablas al arrancar
│   │   ├── Services/
│   │   │   ├── BlockchainService.cs # Nethereum — escucha eventos del contrato
│   │   │   ├── PinataService.cs     # Subida de archivos a IPFS
│   │   │   ├── StripeService.cs     # Pasarela de pagos
│   │   │   └── QrCodeService.cs     # Generación de QR
│   │   ├── Scripts/                 # SQL para ejecutar en pgAdmin / psql / SQLite
│   │   │   ├── PostgreSQL/001_InitialSchema.sql   # ← BD principal (Docker)
│   │   │   ├── SqlServer/001_InitialSchema.sql    # Referencia T-SQL (alternativa)
│   │   │   └── Sqlite/001_TrazabilidadCache.sql   # Caché pública QR
│   │   ├── Program.cs
│   │   └── appsettings.json         # Cadenas de conexión, Pinata, Stripe
│   │
│   └── CheeseChain.Shared/          # 📦  Modelos y DTOs compartidos
│       ├── Models/                  # Actor, LoteQueso, Checkpoint, Transferencia
│       ├── DTOs/                    # TrazabilidadPublicaDto (para la página QR)
│       └── Enums/                   # ActorRole, LoteStatus, TransferStatus...
│
├── mcp-server/                      # 🤖  MCP TypeScript — Foundry CLIs
│   └── src/index.ts                 # Herramientas: forge_build, forge_test,
│                                    # forge_deploy, cast_balance, cast_call, anvil_start
├── docs/
├── screenshots/
├── IA.md                            # Retrospectiva de uso de IA (obligatorio)
├── .gitignore
└── README.md
```

#### 2\. **Configurar Smart Contracts (`sc/`)**

```bash
cd sc

# Instalar dependencias de Foundry
forge install

# Compilar contratos
forge build

# Ejecutar tests (opcional pero recomendado)
forge test

# Verificar que todo funciona
ls out/  # Debe mostrar archivos compilados
```

#### 3\. **Configurar Frontend (`web/`)**

```bash
# Crear proyecto Blazor WebAssembly con ASP.NET Core hosted
dotnet new blazorwasm -o web --hosted

cd web

# Agregar paquetes NuGet necesarios al proyecto Client
dotnet add Client/Client.csproj package Nethereum.Web3
dotnet add Client/Client.csproj package Nethereum.Blazor
dotnet add Client/Client.csproj package Microsoft.AspNetCore.Components.WebAssembly

# Agregar paquetes al proyecto Server
dotnet add Server/Server.csproj package Dapper
dotnet add Server/Server.csproj package Npgsql          # Driver PostgreSQL para Dapper
dotnet add Server/Server.csproj package Microsoft.Data.Sqlite  # SQLite — caché QR
dotnet add Server/Server.csproj package Stripe.net
dotnet add Server/Server.csproj package IPFS.Http.Client

# Verificar que compila correctamente
dotnet build

# Para TailwindCSS, inicializar en la carpeta Client
cd Client
npm install -D tailwindcss @tailwindcss/forms
npx tailwindcss init
```

#### 4\. **Configurar Blockchain Local**

**Terminal 1 - Ejecutar Anvil:**

```bash
# Iniciar blockchain local
anvil

# Copiar las private keys que aparecen
# Ejemplo de salida:
# Account #0: 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266
# Private Key: 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80
```

**Terminal 2 - Desplegar Contrato:**

```bash
cd sc

# Desplegar contrato (usa una private key de Anvil)
forge script script/Deploy.s.sol \
  --rpc-url http://localhost:8545 \
  --private-key 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 \
  --broadcast

# Copiar la dirección del contrato desplegado
```

#### 5\. **Configurar MetaMask**

1.  **Agregar Red Anvil Local:**

      - Network Name: `Anvil Local`
      - RPC URL: `http://localhost:8545`
      - Chain ID: `31337`
      - Currency Symbol: `ETH`

2.  **Importar las 4 cuentas del proyecto CheeseChain:**

> ⚠️ Estas son cuentas públicas de Anvil solo para desarrollo. **Nunca las uses en mainnet.**

| Rol | Address | Private Key |
|---|---|---|
| **Admin** (deployer) | `0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266` | `0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80` |
| **Fabricante** | `0x70997970C51812dc3A010C7d01b50e0d17dc79C8` | `0x59c6995e998f97a5a0044966f0945389dc9e86dae88c7a8412f4603b6b78690d` |
| **Hub Logístico** | `0x3C44CdDdB6a900fa2b585dd299e03d12FA4293BC` | `0x5de4111afa1a4b94908f83103eb1f1706367c2e68ca870fc3fb9a804cdab365a` |
| **Comercio Detallista** | `0x90F79bf6EB2c4f870365E785982E1f101E93b906` | `0x7c852118294e51e653712a81e05800f419141751be58f605c371e15141b007a6` |
| **Consumer** | Sin wallet 📱 | Accede a `/trazabilidad/{id}` vía QR — no requiere MetaMask |

#### 6\. **Actualizar Configuración**

**Archivo: `web/Client/Services/ContractConfig.cs`**

```csharp
namespace SupplyChain.Client.Services
{
    public static class ContractConfig
    {
        public const string ContractAddress = "0x..."; // Dirección del contrato desplegado
        public const string AdminAddress = "0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266"; // Primera cuenta de Anvil
        public const string AnvilRpcUrl = "http://localhost:8545";
        public const int ChainId = 31337;
    }
}
```

**Archivo: `web/Server/appsettings.Development.json`**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SupplyChainDb;Trusted_Connection=True;"
  },
  "Pinata": {
    "ApiKey": "tu_api_key",
    "SecretApiKey": "tu_secret_key"
  },
  "Stripe": {
    "SecretKey": "sk_test_...",
    "PublishableKey": "pk_test_..."
  }
}
```

#### 7\. **Iniciar Aplicación**

```bash
cd web

# Modo desarrollo (inicia Server + Client juntos)
dotnet run --project Server

# Abrir https://localhost:5001 (o el puerto que indique la consola)
```

-----

## 🚀 Funcionalidades a Implementar

### 🔐 **Sistema de Autenticación Web3**

Deberás codificar:

  - **Conexión con MetaMask** mediante JS Interop (TypeScript) desde Blazor
  - **Persistencia de sesión** usando `ProtectedSessionStorage` de ASP.NET o `IJSRuntime`
  - **Desconexión automática** limpiando el estado del servicio C#
  - **Detección de cambios de cuenta** mediante eventos de MetaMask via TypeScript Interop

### 👥 **Gestión de Actores**

Tu implementación debe incluir:

  - **Registro por roles**: Fabricante, Hub Logístico, Comercio Detallista
  - **Aprobación por administrador** antes de poder operar en el sistema
  - **Estados**: Pending, Approved, Rejected, Canceled

### 🧀 **Registro de Lotes de Queso**

Desarrollarás:

  - **Creación de lotes** con atributos específicos del queso: tipo (Manchego, Gouda, Parmesano, etc.), fecha elaboración, fecha inicio maduración, fecha caducidad estimada, temperatura requerida (°C), humedad requerida (%), peso total (kg), número de unidades
  - **Metadatos JSON en IPFS**: foto del lote, descripción, certificados sanitarios, denominación de origen
  - **Generación de QR** para cada lote: enlace a página pública de trazabilidad

### 🗺️ **Checkpoints Georreferenciados**

Implementarás:

  - **Registro de eventos logísticos** con coordenadas GPS (latitud, longitud), temperatura y humedad medidas, timestamp
  - **Tipos de checkpoint**: Fabricación, Salida Quesería, Llegada Hub, Salida Hub, Llegada Comercio, En Venta
  - **Alertas de ruptura de cadena de frío**: si la temperatura/humedad está fuera del rango definido
  - **Mapa Leaflet** en el frontend Blazor (via TypeScript Interop) con la ruta completa del lote

### 📦 **Transferencias Controladas**

Implementarás:

  - **Flujo dirigido**: Fabricante → Hub Logístico → Comercio Detallista
  - **Sistema de aprobación**: el receptor debe aceptar la transferencia
  - **Validación automática** de permisos por rol (solo puede transferir al siguiente eslabón)
  - **Trazabilidad completa** de todos los movimientos on-chain

### 📱 **Página Pública de Trazabilidad (QR)**

Crearás una página pública accesible sin wallet:

  - **URL pública**: `/trazabilidad/{loteId}` — accesible al escanear el QR
  - **Muestra**: origen (quesería + mapa), tipo de queso, tiempo de maduración, toda la ruta en mapa Leaflet interactivo, gráfica de temperatura/humedad en cada checkpoint, certificados y documentos (IPFS)
  - **Sin MetaMask requerido**: datos leídos desde el servidor ASP.NET Core (que consulta el nodo Ethereum)

### 🗺️ **Georreferenciación con Leaflet**

Implementarás en el backend y frontend:

  - **Backend (ASP.NET Core)**: almacenar coordenadas GPS de cada checkpoint en PostgreSQL via Dapper; servir la ruta completa como GeoJSON desde la API
  - **Frontend (Blazor + TypeScript Interop)**: inicializar mapa Leaflet, dibujar polilínea de la ruta, marcadores en cada checkpoint con popup de datos (temperatura, humedad, actor, timestamp)
  - **Integración**: los datos de geolocalización también se registran on-chain (en el smart contract) para garantizar inmutabilidad

### 💳 **Pasarela de Pagos Inter-Localidades**

Implementarás:

  - **Stripe** como pasarela en el servidor ASP.NET Core para pagos entre actores
  - **TOKEN** como unidad de intercambio entre localidades (Fabricante ↔ Hub ↔ Comercio)
  - Integración Stripe → confirmación on-chain del pago

### 📦 **Almacenamiento Descentralizado (IPFS via Pinata)**

Deberás implementar:

  - Subida de **fotos del lote de queso**, certificados sanitarios y denominaciones de origen a Pinata
  - El hash IPFS queda registrado en el smart contract con cada lote
  - Subida desde Blazor → endpoint ASP.NET Core → Pinata API

### 🎨 **Interfaz Moderna**

Crearás:

  - **Design responsive** con TailwindCSS integrado en Blazor WASM
  - **Componentes reutilizables** con shadcn/ui (vía clases Tailwind y componentes Razor)
  - **Mapa interactivo** Leaflet integrado via TypeScript Interop
  - **Navegación intuitiva** según rol del usuario usando el sistema de routing de Blazor

-----

## 📱 Estructura de la Aplicación

### 🌐 **Páginas Principales**

#### **`/` - Página Principal** (`Pages/Index.razor`)

  - **No conectado**: Invitación a conectar MetaMask, acceso rápido a escaneo QR
  - **Conectado pero no registrado**: Formulario de registro por rol (Fabricante / Hub / Comercio)
  - **Conectado y pendiente**: Estado de espera de aprobación
  - **Conectado y aprobado**: Bienvenida con acceso al dashboard

#### **`/dashboard` - Panel Principal** (`Pages/Dashboard.razor`)

  - **Fabricante**: lotes registrados, transferencias pendientes, resumen de temperaturas
  - **Hub Logístico**: lotes en tránsito, checkpoints registrados, alertas de cadena de frío
  - **Comercio Detallista**: lotes recibidos, QR disponibles para imprimir
  - **Mapa Leaflet** con los lotes activos geolocalizados según el rol

#### **`/lotes` - Gestión de Lotes** (`Pages/Lotes/`)

  - **Lista de lotes** del actor conectado (`Pages/Lotes/Index.razor`)
  - **Crear lote** (`Pages/Lotes/Create.razor`) — solo Fabricante; incluye subida de foto/certificado a IPFS
  - **Detalles del lote** (`Pages/Lotes/Detail.razor`) — mapa de ruta Leaflet + historial de checkpoints + gráfica temperatura/humedad
  - **Registrar checkpoint** (`Pages/Lotes/Checkpoint.razor`) — con captura de coordenadas GPS vía browser Geolocation API
  - **Transferir lote** (`Pages/Lotes/Transfer.razor`)

#### **`/transferencias` - Transferencias** (`Pages/Transferencias/Index.razor`)

  - **Pendientes de aceptación**
  - **Historial completo**
  - **Acciones**: Aceptar/Rechazar

#### **`/trazabilidad/{loteId}` - Página Pública QR** (`Pages/Trazabilidad.razor`)

  - ⭐ **Sin login ni MetaMask requerido** — accesible al escanear el QR impreso en el queso
  - **Muestra**: quesería de origen, tipo de queso, maduración, fecha elaboración/caducidad
  - **Mapa Leaflet** con la ruta completa del lote (fábrica → hub → comercio)
  - **Historial de checkpoints**: temperatura y humedad en cada etapa
  - **Documentos**: fotos y certificados almacenados en IPFS (Pinata)

#### **`/admin` - Administración** (solo Admin, `Pages/Admin/`)

  - **Panel de administración** (`Pages/Admin/Index.razor`)
  - **Gestión de actores** (`Pages/Admin/Actores.razor`) — aprobar/rechazar Fabricantes, Hubs, Comercios

#### **`/perfil` - Perfil** (`Pages/Perfil.razor`)

  - **Información del actor conectado**
  - **Historial de lotes gestionados**

### 🏗️ **Estructura del Proyecto a Crear**

Tu tarea es crear toda esta estructura desde cero:

```
📁 supply-chain-tracker/
├── 📁 sc/                              # Smart Contracts (TU TAREA)
│   ├── 📁 src/
│   │   └── SupplyChain.sol             # ⚠️ CONTRATO PRINCIPAL A PROGRAMAR
│   ├── 📁 script/
│   │   └── Deploy.s.sol                # ⚠️ SCRIPT DE DESPLIEGUE A CREAR
│   ├── 📁 test/
│   │   └── SupplyChain.t.sol           # ⚠️ TESTS A ESCRIBIR CON FOUNDRY
│   └── foundry.toml                    # ⚠️ CONFIGURACIÓN A CREAR
├── 📁 web/                             # Aplicación Blazor WebAssembly (TU TAREA)
│   ├── 📁 Client/                      # Proyecto Blazor WASM (frontend)
│   │   ├── 📁 Pages/                   # ⚠️ PÁGINAS RAZOR A IMPLEMENTAR
│   │   ├── 📁 Components/              # ⚠️ COMPONENTES RAZOR A CREAR
│   │   ├── 📁 Services/                # ⚠️ SERVICIOS WEB3/NETHEREUM A PROGRAMAR
│   │   ├── 📁 Interop/                 # ⚠️ JS INTEROP (TypeScript) A DESARROLLAR
│   │   ├── 📁 Models/                  # ⚠️ MODELOS C# A CREAR
│   │   ├── 📁 wwwroot/
│   │   │   ├── 📁 css/                 # TailwindCSS output
│   │   │   └── 📁 js/                  # ⚠️ ARCHIVOS TypeScript COMPILADOS
│   │   └── tailwind.config.js          # ⚠️ CONFIGURACIÓN TAILWIND
│   ├── 📁 Server/                      # Proyecto ASP.NET Core (backend/API)
│   │   ├── 📁 Controllers/             # ⚠️ API CONTROLLERS A CREAR
│   │   ├── 📁 Data/                    # ⚠️ REPOSITORIOS DAPPER A IMPLEMENTAR
│   │   ├── 📁 Services/                # ⚠️ SERVICIOS (Pinata, Stripe) A CREAR
│   │   └── appsettings.json            # ⚠️ CONFIGURACIÓN (PostgreSQL, Pinata, Stripe)
│   └── 📁 Shared/                      # DTOs y modelos compartidos
│       └── 📁 Models/                  # ⚠️ CLASES COMPARTIDAS A DEFINIR
├── 📁 screenshots/                     # Imágenes de referencia (PROPORCIONADAS)
└── README.md                           # Esta guía (PROPORCIONADA)
```

> **⚠️ IMPORTANTE**: Solo se proporciona este README.md y las imágenes de referencia. Todo el código debe ser desarrollado por ti.

-----

## 🔄 Flujos de Trabajo

### 1\. **Registro de Actor**

```mermaid
graph TD
    A[Conectar MetaMask] --> B[Seleccionar Rol]
    B --> B1[Fabricante / Hub Logístico / Comercio Detallista]
    B1 --> C[Enviar Solicitud]
    C --> D[Estado: Pending]
    D --> E[Admin Revisa]
    E --> F{Aprobación}
    F -->|Sí| G[Estado: Approved]
    F -->|No| H[Estado: Rejected]
    G --> I[Acceso al Sistema]
```

### 2\. **Registro de Lote de Queso**

```mermaid
graph TD
    A[Fabricante Aprobado] --> B["Crear Lote de Queso"]
    B --> C[Definir Tipo y Denominación de Origen]
    C --> D[Establecer Fechas - Elaboración / Maduración / Caducidad]
    D --> E[Definir Rango Temperatura y Humedad]
    E --> F[Subir Foto y Certificados a IPFS - Pinata]
    F --> G[Registrar Checkpoint de Fabricación con GPS]
    G --> H[Lote Creado en Blockchain + QR generado]
```

### 3\. **Transferencia de Lote**

```mermaid
graph TD
    A[Propietario Token] --> B["Transferir Token"]
    B --> C[Seleccionar Destinatario]
    C --> D[Especificar Cantidad]
    D --> E[Enviar Transferencia]
    E --> F[Estado: Pending]
    F --> G[Destinatario Revisa]
    G --> H{Decisión}
    H -->|Aceptar| I[Transferencia Completada]
    H -->|Rechazar| J[Transferencia Rechazada]
```

A continuación se muestra una representación visual detallada del flujo de transferencia, incluyendo las interacciones entre el frontend y el smart contract:

![Flujo de Trabajo de Transferencia de Tokens](img/Flujo%20de%20Trabajo%20de%20Transferencia%20de%20Tokens.png)

-----

## 📊 Estructuras de Datos a Implementar

### **🔥 PARTE 1: SMART CONTRACT (sc/src/CheeseChain.sol)**

El contrato inteligente gestiona el ciclo completo de un lote de queso: desde su registro por el fabricante hasta la confirmación de recepción por el comercio, incluyendo checkpoints georreferenciados y control de cadena de frío.

#### **Enums a Definir**

```solidity
// ⚠️ TU TAREA: Definir estos enums
enum ActorStatus  { Pending, Approved, Rejected, Canceled }
enum LoteStatus   { Fabricado, EnTransito, EnHub, SalidaHub, EnComercio, Retirado }
enum TransferStatus { Pending, Accepted, Rejected }
enum ActorRole    { None, Fabricante, HubLogistico, ComercioDetallista, Admin }
```

#### **Structs a Implementar**

```solidity
// ⚠️ TU TAREA: Implementar estos structs

struct Actor {
    uint256 id;
    address actorAddress;
    ActorRole role;
    ActorStatus status;
    string nombre;
    string ubicacion;       // Nombre descriptivo de la ubicación
    int256 latitud;         // Coordenada GPS * 1e6 (para evitar decimales en Solidity)
    int256 longitud;        // Coordenada GPS * 1e6
}

struct LoteQueso {
    uint256 id;
    address fabricante;
    string tipoQueso;           // "Manchego", "Gouda", "Parmesano", etc.
    string denominacionOrigen;
    uint256 fechaElaboracion;   // timestamp Unix
    uint256 fechaInicioMaduracion;
    uint256 fechaCaducidad;
    uint256 cantidadKg;         // Peso total del lote en gramos (para evitar decimales)
    uint256 numUnidades;
    int256 temperaturaRequeridaMin; // °C * 10 (ej: 40 = 4.0 °C)
    int256 temperaturaRequeridaMax;
    uint256 humedadRequeridaMin;    // % relativa
    uint256 humedadRequeridaMax;
    string ipfsMetadataHash;        // Hash IPFS con foto, certificados, descripción
    string qrCode;                  // URL pública de trazabilidad: /trazabilidad/{id}
    LoteStatus status;
    uint256[] checkpointIds;
}

struct Checkpoint {
    uint256 id;
    uint256 loteId;
    address actor;
    string tipoCheckpoint;      // "Fabricacion", "SalidaFabrica", "LlegadaHub",
                                //  "SalidaHub", "LlegadaComercio", "EnVenta"
    uint256 timestamp;
    int256 latitud;             // GPS * 1e6
    int256 longitud;            // GPS * 1e6
    string ubicacionNombre;     // Descripción legible de la ubicación
    int256 temperatura;         // °C * 10
    uint256 humedad;            // % relativa
    bool alertaCadenaFrio;      // true si temperatura/humedad fuera de rango
    string notas;
}

struct Transferencia {
    uint256 id;
    address from;
    address to;
    uint256 loteId;
    uint256 fechaSolicitud;
    TransferStatus status;
}

// Variables de estado
address public admin;
uint256 public nextActorId     = 1;
uint256 public nextLoteId      = 1;
uint256 public nextCheckpointId = 1;
uint256 public nextTransferenciaId = 1;

mapping(uint256 => Actor)        public actors;
mapping(address => uint256)      public addressToActorId;
mapping(uint256 => LoteQueso)    public lotes;
mapping(uint256 => Checkpoint)   public checkpoints;
mapping(uint256 => Transferencia) public transferencias;

// Eventos
event ActorRegistrado(address indexed actor, ActorRole role, string nombre);
event ActorAprobado(address indexed actor, ActorRole role);
event LoteCreado(uint256 indexed loteId, address indexed fabricante, string tipoQueso, string ipfsHash);
event CheckpointRegistrado(uint256 indexed checkpointId, uint256 indexed loteId, string tipo, bool alertaCadenaFrio);
event TransferenciaCreada(uint256 indexed transferenciaId, address indexed from, address indexed to, uint256 loteId);
event TransferenciaAceptada(uint256 indexed transferenciaId);
event TransferenciaRechazada(uint256 indexed transferenciaId);
event AlertaCadenaFrio(uint256 indexed loteId, uint256 indexed checkpointId, int256 temperaturaRegistrada);
```

#### **Funciones del Contrato a Implementar**

```solidity
// ⚠️ TU TAREA: Programar estas funciones

// Gestión de Actores
function registrarActor(string memory nombre, ActorRole role, string memory ubicacion,
                        int256 latitud, int256 longitud) public { }
function aprobarActor(address actorAddress) public { }   // solo admin
function rechazarActor(address actorAddress) public { }  // solo admin
function getActor(address actorAddress) public view returns (Actor memory) { }
function esAdmin(address addr) public view returns (bool) { }

// Gestión de Lotes
function crearLote(string memory tipoQueso, string memory denominacion,
                   uint256 fechaElaboracion, uint256 fechaInicioMaduracion,
                   uint256 fechaCaducidad, uint256 cantidadKg, uint256 numUnidades,
                   int256 tempMin, int256 tempMax, uint256 humedadMin, uint256 humedadMax,
                   string memory ipfsHash) public returns (uint256) { }
function getLote(uint256 loteId) public view returns (LoteQueso memory) { }
function getLotesPorFabricante(address fabricante) public view returns (uint256[] memory) { }

// Gestión de Checkpoints
function registrarCheckpoint(uint256 loteId, string memory tipo,
                             int256 latitud, int256 longitud, string memory ubicacionNombre,
                             int256 temperatura, uint256 humedad, string memory notas)
                             public returns (uint256) { }
function getCheckpoint(uint256 checkpointId) public view returns (Checkpoint memory) { }
function getCheckpointsDeLote(uint256 loteId) public view returns (Checkpoint[] memory) { }

// Gestión de Transferencias
function crearTransferencia(address to, uint256 loteId) public { }
function aceptarTransferencia(uint256 transferenciaId) public { }
function rechazarTransferencia(uint256 transferenciaId) public { }
function getTransferencia(uint256 transId) public view returns (Transferencia memory) { }
function getTransferenciasPorActor(address actor) public view returns (uint256[] memory) { }
```

#### **Tests a Escribir (sc/test/CheeseChain.t.sol)**

```solidity
// ⚠️ TU TAREA: Escribir y hacer pasar estos tests con Foundry
contract CheeseChainTest is Test {
    // Setup y configuración inicial con cuentas de Anvil
    function setUp() public { }

    // Tests de gestión de actores
    function testRegistrarFabricante() public { }
    function testRegistrarHubLogistico() public { }
    function testRegistrarComercioDetallista() public { }
    function testAdminApruebaActor() public { }
    function testAdminRechazaActor() public { }
    function testActorNoAprobadoNoPuedeOperar() public { }
    function testSoloAdminPuedeAprobar() public { }

    // Tests de creación de lotes
    function testCrearLoteManchego() public { }
    function testCrearLoteConIPFSHash() public { }
    function testSoloFabricanteCrearLote() public { }
    function testLoteIncrementaId() public { }
    function testGetLote() public { }
    function testGetLotesPorFabricante() public { }
    function testQRGenerado() public { }

    // Tests de checkpoints
    function testRegistrarCheckpointFabricacion() public { }
    function testRegistrarCheckpointLlegadaHub() public { }
    function testRegistrarCheckpointSalidaHub() public { }
    function testRegistrarCheckpointLlegadaComercio() public { }
    function testCheckpointConCoordenadas() public { }
    function testAlertaCadenaFrioTemperaturaAlta() public { }
    function testAlertaCadenaFrioTemperaturaBaja() public { }
    function testAlertaCadenaFrioHumedad() public { }
    function testCheckpointSinAlertaDentroDeLimites() public { }
    function testGetCheckpointsDeLote() public { }

    // Tests de transferencias
    function testTransferenciaFabricanteAHub() public { }
    function testTransferenciaHubAComercio() public { }
    function testSoloSiguienteEslabon() public { }     // Fabricante no puede ir directo a Comercio
    function testAceptarTransferencia() public { }
    function testRechazarTransferencia() public { }
    function testTransferenciaNoExistente() public { }
    function testDobleAceptacion() public { }

    // Tests de validaciones
    function testActorNoAprobadoNoPuedeTransferir() public { }
    function testActorNoAprobadoNoPuedeCrearCheckpoint() public { }
    function testSoloAdminPuedeCambiarEstado() public { }
    function testConsumidorNoTieneWallet() public { } // La trazabilidad es pública

    // Tests de eventos
    function testEventoActorRegistrado() public { }
    function testEventoActorAprobado() public { }
    function testEventoLoteCreado() public { }
    function testEventoCheckpointRegistrado() public { }
    function testEventoAlertaCadenaFrio() public { }
    function testEventoTransferenciaCreada() public { }
    function testEventoTransferenciaAceptada() public { }

    // Tests de flujo completo
    function testFlujoCadenaQuesera() public { }        // Fabricante→Hub→Comercio completo
    function testFlujoCadenaFrioRota() public { }       // Con alerta de temperatura
    function testTrazabilidadPublicaLote() public { }   // Lectura sin cuenta
}
```

### **🌐 PARTE 2: FRONTEND (web/)**

#### **Páginas Razor a Crear (Client/Pages/)**

```csharp
// ⚠️ TU TAREA: Crear todas estas páginas Razor

Pages/
├── Index.razor                      // Landing / Login / Registro por rol
├── MainLayout.razor                 // Layout principal con Web3Service inyectado
├── Dashboard.razor                  // Dashboard personalizado por rol (con mapa Leaflet)
├── Lotes/
│   ├── Index.razor                  // Lista de lotes del actor conectado
│   ├── Create.razor                 // Crear nuevo lote (solo Fabricante) + subida IPFS
│   ├── Detail.razor                 // Detalle del lote: mapa ruta, historial, gráfica temp/humedad
│   ├── Checkpoint.razor             // Registrar checkpoint con GPS
│   └── Transfer.razor               // Transferir lote al siguiente eslabón
├── Transferencias/
│   └── Index.razor                  // Transferencias: pendientes + historial
├── Trazabilidad.razor               // ⭐ PÁGINA PÚBLICA (sin wallet) — acceso por QR
├── Admin/
│   ├── Index.razor                  // Panel de administración
│   └── Actores.razor                // Aprobar/rechazar Fabricantes, Hubs, Comercios
└── Perfil.razor                     // Perfil del actor y su historial
```

#### **Servicios C# y JS Interop a Programar**

```csharp
// ⚠️ TU TAREA: Implementar servicio Web3 con Nethereum
// Client/Services/Web3Service.cs
public class Web3Service
{
    private readonly IJSRuntime _jsRuntime;
    // Estado global de conexión (inyectado como Singleton o Scoped)
    // Reconexión automática vía IJSRuntime
    // Gestión de eventos MetaMask via TypeScript Interop
    
    public Task<string> ConnectMetaMaskAsync() { }
    public Task DisconnectAsync() { }
    public Task<string> GetCurrentAccountAsync() { }
}

// Client/Interop/MetaMaskInterop.ts  (TypeScript, compilado a wwwroot/js/)
export async function connectMetaMask(): Promise<string> {
    // Interoperabilidad JS con MetaMask
    // Devuelve la cuenta conectada
}

// Client/Interop/LeafletInterop.ts  (TypeScript, compilado a wwwroot/js/)
export function initMap(elementId: string, lat: number, lng: number): void {
    // Inicializa mapa Leaflet en el elemento Blazor indicado
}
export function drawRoute(checkpoints: GeoPoint[]): void {
    // Dibuja polilínea con los checkpoints del lote
    // Agrega marcadores con popup: actor, temperatura, humedad, timestamp
}
export function getCurrentPosition(): Promise<GeolocationCoordinates> {
    // Obtiene la posición GPS actual del dispositivo (para registrar checkpoints)
}
```

```csharp
// ⚠️ TU TAREA: Crear servicio de contrato con Nethereum
// Client/Services/ContractService.cs
public class ContractService
{
    private readonly Web3 _web3; // Nethereum.Web3 by Juan Blanco
    // Interacción con smart contract en Anvil
    // Manejo de transacciones y eventos
    // Conversión de tipos Solidity ↔ C#
}
```

#### **Repositorios Dapper a Implementar (Server/Data/)**

```csharp
// ⚠️ TU TAREA: Crear repositorios con Dapper sobre PostgreSQL (via Npgsql)
// Server/Data/PostgreSQL/LoteRepository.cs
public class LoteRepository
{
    private readonly IDbConnection _db; // NpgsqlConnection a PostgreSQL (Docker)
    // Dapper: QueryAsync, ExecuteAsync para operaciones CRUD
    // Indexado local de eventos blockchain
}

// Server/Data/PostgreSQL/ActorRepository.cs
public class ActorRepository
{
    // Gestión de actores y roles en PostgreSQL
}

// Server/Data/Sqlite/TrazabilidadCacheRepository.cs
public class TrazabilidadCacheRepository
{
    // Caché de trazabilidad pública para la página QR (sin blockchain)
}
```

#### **Componentes Razor UI a Desarrollar (Client/Components/)**

```csharp
// ⚠️ TU TAREA: Crear componentes Razor con TailwindCSS
Components/
├── UI/                              // Componentes base estilo shadcn/ui
│   ├── Button.razor
│   ├── Card.razor
│   ├── Select.razor
│   └── Label.razor
├── Header.razor                     // Navegación principal
├── TokenCard.razor                  // Tarjeta de token
├── TransferList.razor               // Lista de transferencias
└── UserTable.razor                  // Tabla de usuarios (admin)
```

#### **Configuración a Crear**

```csharp
// ⚠️ TU TAREA: Configurar integración blockchain
// Client/Services/ContractConfig.cs
public static class ContractConfig
{
    public const string ContractAddress = "0x..."; // Dirección contrato desplegado
    public const string AdminAddress = "0x...";    // Admin del sistema
    public const string AnvilRpcUrl = "http://localhost:8545";
    public const int ChainId = 31337;

    // ABI generado por Foundry (out/SupplyChain.sol/SupplyChain.json)
    public static readonly string ABI = File.ReadAllText("wwwroot/abi/SupplyChain.json");
}
```

-----

## ⚠️ Errores Comunes y Soluciones

### 🚨 **Problemas de Conexión**

**Error**: "MetaMask not detected"

```typescript
// Solución: Verificar que MetaMask esté instalado
if (typeof window.ethereum === 'undefined') {
  alert('Please install MetaMask!');
  return;
}
```

**Error**: "Wrong network"

```typescript
// Solución: Verificar chain ID
const chainId = await window.ethereum.request({ method: 'eth_chainId' });
if (parseInt(chainId, 16) !== 31337) {
  alert('Please connect to Anvil network (Chain ID: 31337)');
}
```

### 🚨 **Problemas de Smart Contract**

**Error**: "Contract not deployed"

```bash
# Solución: Verificar que Anvil esté corriendo y redesplegar
anvil & # En un terminal
forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --private-key 0x... --broadcast
```

**Error**: "Transaction reverted"

```solidity
// Causa común: Usuario no aprobado
// Solución: Verificar status del usuario en /admin/users
```

### 🚨 **Problemas de Frontend Blazor**

**Error**: JS Interop no disponible en el primer render

```csharp
// ❌ Incorrecto: IJSRuntime no está listo en OnInitialized
protected override void OnInitialized()
{
    var account = await JSRuntime.InvokeAsync<string>("connectMetaMask"); // Error
}

// ✅ Correcto: usar OnAfterRenderAsync
protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        var account = await JSRuntime.InvokeAsync<string>("connectMetaMask");
    }
}
```

**Error**: Nethereum no puede conectar con Anvil

```csharp
// Solución: Verificar que Anvil esté corriendo y el RPC sea correcto
var web3 = new Web3("http://localhost:8545");
var blockNumber = await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
Console.WriteLine($"Bloque actual: {blockNumber}"); // Si falla, Anvil no está activo
```

**Error**: CORS en desarrollo entre Blazor WASM y ASP.NET Core Server

```csharp
// Server/Program.cs - agregar política CORS para desarrollo
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevPolicy", policy =>
        policy.WithOrigins("https://localhost:5001")
              .AllowAnyHeader()
              .AllowAnyMethod());
});
app.UseCors("DevPolicy");
```

-----

## 🧪 Testing y Validación

### **Tests de Smart Contract**

```bash
cd sc

# Ejecutar todos los tests
forge test

# Test específico con verbosidad
forge test --match-test testCreateToken -vvv

# Test con coverage
forge coverage
```

### **Validación de Frontend Blazor**

```bash
cd web

# Build de producción (detecta errores de compilación C#)
dotnet build --configuration Release

# Publicar como WebAssembly estático
dotnet publish Client -c Release -o ./publish

# Desarrollo con hot reload
dotnet watch run --project Server
```

### **Casos de Prueba Recomendados**

1.  **Flujo completo de cadena quesera**:

      - Registrarse como Fabricante y obtener aprobación del admin
      - Crear lote de Manchego Curado DOP con foto en IPFS
      - Registrar checkpoint de fabricación con coordenadas GPS
      - Transferir lote al Hub Logístico
      - Hub registra checkpoint de llegada con temperatura y humedad
      - Hub transfiere al Comercio Detallista
      - Comercio confirma recepción — QR generado
      - Escanear QR → ver ruta completa en Leaflet sin wallet

2.  **Validación de cadena de frío**:

      - Registrar checkpoint con temperatura fuera del rango definido
      - Verificar que `alertaCadenaFrio = true` en el contrato
      - Verificar que el evento `AlertaCadenaFrio` fue emitido
      - Ver alerta visual en el mapa Leaflet del dashboard

3.  **Validación de permisos por rol**:

      - Intentar transferir Fabricante directamente a Comercio (debe fallar)
      - Intentar crear lote sin estar aprobado (debe fallar)
      - Acceder a páginas de admin sin ser admin (debe redirigir)

4.  **Estados de transferencia**:

      - Aceptar transferencia → lote cambia de propietario
      - Rechazar transferencia → lote vuelve al estado anterior
      - Verificar checkpoint automático tras aceptación

-----

## 🎓 Plan de Desarrollo para Estudiantes

### **🚀 FASE 1: FUNDAMENTOS (OBLIGATORIO)**

1.  **Configurar entorno de desarrollo**

      - Instalar .NET SDK 8.0, Foundry, MetaMask
      - Crear estructura de carpetas del proyecto
      - Configurar Anvil para blockchain local

2.  **Desarrollar Smart Contract**

      - Programar `SupplyChain.sol` con todas las estructuras
      - Implementar todas las funciones requeridas
      - **✅ GOAL**: Todos los tests deben pasar con `forge test`

3.  **Crear Frontend Base**

      - Configurar Blazor WebAssembly con TailwindCSS y Nethereum
      - Implementar Web3Provider con localStorage
      - Crear todas las páginas básicas

### **🔥 FASE 2: FUNCIONALIDAD CORE (OBLIGATORIO)**

4.  **Sistema de Autenticación**

      - Conectar con MetaMask
      - Registro de usuarios por roles
      - Panel de admin para aprobaciones

5.  **Gestión de Tokens**

      - Crear tokens con metadatos
      - Sistema de parentesco (productos de materias primas)
      - Visualización de tokens por usuario

6.  **Sistema de Transferencias**

      - Transferir tokens entre roles
      - Sistema de aceptación/rechazo
      - Trazabilidad completa

-----

## 📚 Recursos Adicionales

### **Documentación Oficial**

  - [Solidity Docs](https://docs.soliditylang.org/)
  - [Foundry Book](https://book.getfoundry.sh/)
  - [Blazor WebAssembly Docs](https://learn.microsoft.com/aspnet/core/blazor/)
  - [Nethereum Docs](https://docs.nethereum.com/) - Web3 para .NET por Juan Blanco
  - [Dapper Docs](https://github.com/DapperLib/Dapper) - Micro-ORM ligero para .NET
  - [Npgsql Docs](https://www.npgsql.org/doc/) - Driver PostgreSQL para .NET
  - [PostgreSQL Docs](https://www.postgresql.org/docs/) - Base de datos transaccional
  - [Pinata Docs](https://docs.pinata.cloud/) - IPFS pinning service
  - [Stripe .NET Docs](https://stripe.com/docs/api?lang=dotnet) - Pasarela de pagos
  - [Docker Docs](https://docs.docker.com/) - Contenedores para entorno de desarrollo

### **Tutoriales Recomendados**

  - [CryptoZombies](https://cryptozombies.io/) - Aprender Solidity
  - [Buildspace](https://buildspace.so/) - Proyectos Web3
  - [Microsoft Learn - Blazor](https://learn.microsoft.com/training/paths/build-web-apps-with-blazor/) - Desarrollo Blazor WASM
  - [Nethereum Playground](http://playground.nethereum.com/) - Ejemplos interactivos con Nethereum
  - [PostgreSQL Tutorial](https://www.postgresqltutorial.com/) - PostgreSQL desde cero

### **Herramientas de Desarrollo**

  - [Remix IDE](https://remix.ethereum.org/) - Editor Solidity online
  - [OpenZeppelin](https://openzeppelin.com/) - Contratos seguros
  - [Visual Studio / VS Code](https://code.visualstudio.com/) - IDE recomendado con extensión C# Dev Kit
  - [pgAdmin](https://www.pgadmin.org/) - GUI para PostgreSQL (incluido en docker-compose)
  - [Docker Desktop](https://www.docker.com/products/docker-desktop/) - Gestión de contenedores en Windows

-----

## ✅ Checklist de Desarrollo

### **🔧 CONFIGURACIÓN INICIAL**

  - [ ] .NET SDK 8.0 instalado y verificado (`dotnet --version`)
  - [ ] Foundry instalado (`curl -L https://foundry.paradigm.xyz | bash`)
  - [ ] MetaMask instalado y configurado en el navegador
  - [ ] Docker Desktop instalado y corriendo en Windows
  - [ ] PostgreSQL corriendo en Docker (`docker-compose up -d` desde la raíz del proyecto)
  - [ ] pgAdmin accesible en `http://localhost:5050` (incluido en docker-compose)
  - [ ] SQLite disponible (paquete `Microsoft.Data.Sqlite` vía NuGet — sin instalación adicional)
  - [ ] Cuenta en Pinata creada y API keys obtenidas
  - [ ] Cuenta Stripe (modo test) creada y keys obtenidas
  - [ ] Estructura de carpetas creada desde cero
  - [ ] Anvil corriendo en puerto 8545

### **⚡ SMART CONTRACT**

  - [ ] `SupplyChain.sol` programado con todas las estructuras
  - [ ] Enums `UserStatus` y `TransferStatus` definidos
  - [ ] Structs `Token`, `Transfer`, `User` implementados
  - [ ] Todas las funciones públicas programadas
  - [ ] Modificadores de acceso implementados
  - [ ] Script de deploy `Deploy.s.sol` creado
  - [ ] Tests unitarios escritos y **TODOS PASANDO** ✅
  - [ ] Contrato desplegado exitosamente en Anvil

### **🌐 FRONTEND (Blazor WebAssembly)**

  - [ ] Proyecto Blazor WASM hosted con ASP.NET Core inicializado (`dotnet new blazorwasm --hosted`)
  - [ ] Paquetes NuGet instalados: Nethereum.Web3, Nethereum.Blazor, Dapper, Npgsql, Microsoft.Data.Sqlite, Stripe.net, IPFS.Http.Client
  - [ ] TailwindCSS configurado en proyecto Client
  - [ ] Librería Leaflet referenciada en `index.html` (`<script src="leaflet.js">`)
  - [ ] TypeScript compilado para MetaMask Interop y Leaflet Interop (`Client/Interop/*.ts`)
  - [ ] `Web3Service.cs` programado con Nethereum y `IJSRuntime`
  - [ ] TypeScript Interop para MetaMask implementado (`Client/Interop/`)
  - [ ] `ContractService.cs` creado para interacción con smart contract
  - [ ] Repositorios Dapper creados en `Server/Data/` (LoteRepository, CheckpointRepository, ActorRepository)
  - [ ] SQLite usado para datos de lectura rápida / caché de trazabilidad pública (sin MetaMask)
  - [ ] SQL Server LocalDB usado para datos transaccionales del sistema (actores, lotes, transferencias)
  - [ ] `ContractConfig.cs` con dirección y ABI del contrato `CheeseChain.sol` actualizado
  - [ ] Todas las páginas Razor creadas y funcionando:
      - [ ] `Index.razor` - Landing con conexión MetaMask
      - [ ] `Dashboard.razor` - Panel principal con mapa Leaflet
      - [ ] `Lotes/Index.razor` y `Lotes/Create.razor` - Registro de lotes
      - [ ] `Lotes/Detail.razor` - Detalle con mapa de ruta y gráfica temperatura/humedad
      - [ ] `Lotes/Checkpoint.razor` - Registro de checkpoint con GPS
      - [ ] `Lotes/Transfer.razor` - Transferencia al siguiente eslabón
      - [ ] `Transferencias/Index.razor` - Transferencias pendientes e historial
      - [ ] `Trazabilidad.razor` - ⭐ Página pública QR (sin wallet)
      - [ ] `Admin/Index.razor` y `Admin/Actores.razor` - Panel administración
      - [ ] `Perfil.razor` - Perfil del actor
  - [ ] `Header.razor` con navegación implementado
  - [ ] Componentes Razor UI base creados (Button, Card, Select, Badge, Alert)
  - [ ] Mapa Leaflet funcionando en Dashboard y en página de detalle de lote
  - [ ] Página pública `/trazabilidad/{id}` accesible sin wallet

### **🔗 INTEGRACIÓN**

  - [ ] Conexión MetaMask funcionando vía TypeScript Interop desde Blazor
  - [ ] Registro de actores por rol (Fabricante / Hub / Comercio) implementado
  - [ ] Aprobación por admin operativa
  - [ ] Creación de lotes de queso con foto/certificado en IPFS (Pinata)
  - [ ] Registro de checkpoints con coordenadas GPS y datos de temperatura/humedad
  - [ ] Alertas de ruptura de cadena de frío funcionando
  - [ ] Sistema de transferencias Fabricante→Hub→Comercio completo
  - [ ] Aceptar/rechazar transferencias funcionando
  - [ ] Mapa Leaflet con ruta completa del lote visible
  - [ ] Página pública `/trazabilidad/{id}` accesible por QR sin wallet
  - [ ] Persistencia de sesión con `ProtectedSessionStorage` o `IJSRuntime`
  - [ ] Pasarela Stripe integrada en ASP.NET Core Server
  - [ ] PostgreSQL corriendo en Docker (`docker-compose up -d`) para datos transaccionales
  - [ ] SQLite para caché de trazabilidad pública (consultas rápidas sin blockchain)

### **📱 FUNCIONALIDAD COMPLETA**

  - [ ] Flujo completo Fabricante → Hub Logístico → Comercio Detallista → QR Consumidor
  - [ ] Validaciones de permisos por rol (no se puede saltar eslabones)
  - [ ] Alertas de cadena de frío visibles en mapa Leaflet y dashboard
  - [ ] Página pública de QR funcionando sin MetaMask
  - [ ] Estados visuales correctos (pending, approved, en tránsito, etc.)
  - [ ] Manejo de errores implementado
  - [ ] Design responsive funcionando
  - [ ] Build de producción sin errores (`dotnet build --configuration Release`)

### **🎯 ENTREGA FINAL**

Para información sobre los requisitos de entrega, criterios de evaluación, formato y plazos, consulta:
📄 **[Instrucciones Generales de Entrega - TFM](./Instrucciones%20Generales%20de%20Entrega%20-%20TFM%202c00249c79f781e69c36da256cd077f0.md)**

-----

## 🤝 Soporte y Comunidad

### **💡 Tips para el Desarrollo**

  - **Commits frecuentes** con mensajes descriptivos
  - **Testing exhaustivo** - los tests son tu red de seguridad
  - **Debugging metódico** - usa console.log y Foundry traces
  - **Documentar decisiones** en comentarios del código
  - **Backup de private keys** de prueba (nunca usar en mainnet)

### **🆘 Cuando Necesites Ayuda**

1.  **Revisa este README** - contiene toda la información necesaria
2.  **Consulta la documentación oficial** de las tecnologías
3.  **Utiliza los debugging tools** de Foundry y Chrome DevTools
4.  **Verifica configuraciones** - 90% de los errores son de setup
5.  **Tests primero** - si el test pasa, el problema está en frontend

### **🏆 Objetivos de Aprendizaje Alcanzados**

Al completar este proyecto habrás aprendido:

  - ✅ **Solidity** - Programación de smart contracts para trazabilidad alimentaria
  - ✅ **Foundry** - Testing y deployment con Anvil (nodo local)
  - ✅ **ASP.NET Core 8.0 + Blazor WASM** - Desarrollo full-stack moderno en C#
  - ✅ **Nethereum** - Integración Web3 en el ecosistema .NET (by Juan Blanco)
  - ✅ **Docker** - Contenedores para entorno de desarrollo reproducible (PostgreSQL + pgAdmin)
  - ✅ **PostgreSQL** - Base de datos relacional open-source para datos transaccionales
  - ✅ **Dapper** - Acceso eficiente a PostgreSQL y SQLite como micro-ORM ligero
  - ✅ **TypeScript Interop** - Interoperabilidad JS/TS en aplicaciones Blazor (MetaMask + Leaflet)
  - ✅ **Leaflet** - Georreferenciación y visualización de rutas logísticas en mapas interactivos
  - ✅ **IPFS via Pinata** - Almacenamiento descentralizado de certificados y fotos
  - ✅ **Stripe** - Integración de pagos inter-localidades en aplicaciones blockchain
  - ✅ **QR Trazabilidad Pública** - Páginas accesibles sin wallet para el consumidor final
  - ✅ **Cadena de Frío Digital** - Control de temperatura y humedad en cada etapa logística
  - ✅ **DApp Architecture** - Diseño de aplicaciones descentralizadas con .NET en dominio alimentario

-----

## 🎉 ¡Comienza tu Desarrollo\!

**Recuerda**: Este es un proyecto desafiante pero muy recompensante. Solo tienes este README y las imágenes de referencia - ¡todo el código debe ser creado por ti\!

**Próximos pasos**:

1.  📋 Estudia bien este README y las imágenes de referencia
2.  🛠️ Configura tu entorno de desarrollo
3.  ⚡ Empieza por el smart contract y haz que los tests pasen
4.  🌐 Construye el frontend paso a paso
5.  🔗 Integra todo y prueba el flujo completo

¡Feliz programación\! 🚀💻🔗
