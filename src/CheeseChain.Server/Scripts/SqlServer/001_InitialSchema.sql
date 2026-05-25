-- ============================================================
-- CheeseChain — SQL Server LocalDB
-- Script:  001_InitialSchema.sql
-- Uso:     Ejecutar manualmente en SSMS contra la BD CheeseChain
--          Crear la BD primero:  CREATE DATABASE CheeseChain;
-- ============================================================

USE CheeseChain;
GO

-- ============================================================
-- Tabla: Actores
-- Almacena Fabricantes, Hubs Logísticos y Comercios Detallistas
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'Actores' AND xtype = 'U')
BEGIN
    CREATE TABLE Actores (
        Id              INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
        DireccionWallet NVARCHAR(42)    NOT NULL,   -- 0x... dirección Ethereum
        Nombre          NVARCHAR(200)   NOT NULL,
        Rol             TINYINT         NOT NULL,   -- 1=Fabricante 2=HubLogistico 3=ComercioDetallista
        Estado          TINYINT         NOT NULL DEFAULT 0,  -- 0=Pendiente 1=Activo 2=Suspendido
        Ubicacion       NVARCHAR(300)   NULL,
        Latitud         DECIMAL(10,7)   NULL,
        Longitud        DECIMAL(10,7)   NULL,
        FechaAlta       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
        FechaModif      DATETIME2       NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE UNIQUE INDEX UX_Actores_Wallet ON Actores (DireccionWallet);
    CREATE INDEX IX_Actores_Rol          ON Actores (Rol);

    PRINT 'Tabla Actores creada.';
END
ELSE
    PRINT 'Tabla Actores ya existe — omitida.';
GO

-- ============================================================
-- Tabla: Lotes
-- Un lote de queso creado por un Fabricante
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'Lotes' AND xtype = 'U')
BEGIN
    CREATE TABLE Lotes (
        Id                  INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
        LoteIdOnChain       BIGINT          NOT NULL,   -- ID en el smart contract
        FabricanteWallet    NVARCHAR(42)    NOT NULL,
        NombreQueso         NVARCHAR(200)   NOT NULL,
        TipoQueso           NVARCHAR(100)   NOT NULL,
        DenominacionOrigen  NVARCHAR(200)   NULL,
        PesoKg              DECIMAL(8,3)    NOT NULL,
        FechaElaboracion    DATE            NOT NULL,
        FechaCaducidad      DATE            NOT NULL,
        TempMinCelsius      DECIMAL(5,2)    NOT NULL,   -- Rango frío permitido (mínimo)
        TempMaxCelsius      DECIMAL(5,2)    NOT NULL,   -- Rango frío permitido (máximo)
        HumedadMinPct       DECIMAL(5,2)    NOT NULL,
        HumedadMaxPct       DECIMAL(5,2)    NOT NULL,
        IpfsHashFotos       NVARCHAR(100)   NULL,       -- CID Pinata de las fotos
        IpfsHashCertificado NVARCHAR(100)   NULL,       -- CID Pinata del certificado DOP
        QrUrl               NVARCHAR(500)   NULL,       -- /trazabilidad/{LoteIdOnChain}
        Estado              TINYINT         NOT NULL DEFAULT 0,
        TxHashCreacion      NVARCHAR(66)    NULL,       -- Hash de la tx en Anvil/cadena
        FechaCreacion       DATETIME2       NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE UNIQUE INDEX UX_Lotes_OnChain   ON Lotes (LoteIdOnChain);
    CREATE INDEX IX_Lotes_Fabricante       ON Lotes (FabricanteWallet);
    CREATE INDEX IX_Lotes_Estado           ON Lotes (Estado);

    PRINT 'Tabla Lotes creada.';
END
ELSE
    PRINT 'Tabla Lotes ya existe — omitida.';
GO

-- ============================================================
-- Tabla: Checkpoints
-- Registros GPS + temperatura/humedad durante el transporte
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'Checkpoints' AND xtype = 'U')
BEGIN
    CREATE TABLE Checkpoints (
        Id               INT          NOT NULL IDENTITY(1,1) PRIMARY KEY,
        LoteIdOnChain    BIGINT       NOT NULL,
        ActorWallet      NVARCHAR(42) NOT NULL,
        Temperatura      DECIMAL(5,2) NOT NULL,   -- °C real (ej: 4.20)
        Humedad          DECIMAL(5,2) NOT NULL,   -- % real (ej: 85.50)
        Latitud          DECIMAL(10,7) NULL,
        Longitud         DECIMAL(10,7) NULL,
        UbicacionNombre  NVARCHAR(300) NULL,
        AlertaCadenaFrio BIT          NOT NULL DEFAULT 0,
        Observaciones    NVARCHAR(500) NULL,
        TxHash           NVARCHAR(66)  NULL,
        Timestamp        DATETIME2    NOT NULL DEFAULT GETUTCDATE(),

        CONSTRAINT FK_Checkpoints_Lote
            FOREIGN KEY (LoteIdOnChain) REFERENCES Lotes (LoteIdOnChain)
    );

    CREATE INDEX IX_Checkpoints_Lote   ON Checkpoints (LoteIdOnChain);
    CREATE INDEX IX_Checkpoints_Actor  ON Checkpoints (ActorWallet);
    -- Índice filtrado solo para alertas (consultas de cold-chain)
    CREATE INDEX IX_Checkpoints_Alerta ON Checkpoints (LoteIdOnChain)
        WHERE AlertaCadenaFrio = 1;

    PRINT 'Tabla Checkpoints creada.';
END
ELSE
    PRINT 'Tabla Checkpoints ya existe — omitida.';
GO

-- ============================================================
-- Tabla: Transferencias
-- Movimiento de un lote entre actores de la cadena
-- Flujo válido: Fabricante → HubLogistico → ComercioDetallista
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'Transferencias' AND xtype = 'U')
BEGIN
    CREATE TABLE Transferencias (
        Id               INT          NOT NULL IDENTITY(1,1) PRIMARY KEY,
        LoteIdOnChain    BIGINT       NOT NULL,
        OrigenWallet     NVARCHAR(42) NOT NULL,
        DestinoWallet    NVARCHAR(42) NOT NULL,
        Estado           TINYINT      NOT NULL DEFAULT 0,  -- 0=Pendiente 1=Aceptada 2=Rechazada
        FechaSolicitud   DATETIME2    NOT NULL DEFAULT GETUTCDATE(),
        FechaResolucion  DATETIME2    NULL,
        TxHashSolicitud  NVARCHAR(66) NULL,
        TxHashResolucion NVARCHAR(66) NULL,
        Observaciones    NVARCHAR(500) NULL,

        CONSTRAINT FK_Transferencias_Lote
            FOREIGN KEY (LoteIdOnChain) REFERENCES Lotes (LoteIdOnChain)
    );

    CREATE INDEX IX_Trans_Lote    ON Transferencias (LoteIdOnChain);
    CREATE INDEX IX_Trans_Origen  ON Transferencias (OrigenWallet);
    CREATE INDEX IX_Trans_Destino ON Transferencias (DestinoWallet);
    CREATE INDEX IX_Trans_Estado  ON Transferencias (Estado);

    PRINT 'Tabla Transferencias creada.';
END
ELSE
    PRINT 'Tabla Transferencias ya existe — omitida.';
GO

-- ============================================================
-- Tabla: PagosStripe
-- Pagos inter-localidad (Stripe) asociados a transferencias
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'PagosStripe' AND xtype = 'U')
BEGIN
    CREATE TABLE PagosStripe (
        Id              INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
        TransferenciaId INT             NOT NULL,
        StripePaymentId NVARCHAR(100)   NOT NULL,   -- pi_xxxxx de Stripe
        ImporteEuros    DECIMAL(10,2)   NOT NULL,
        Estado          NVARCHAR(50)    NOT NULL,   -- succeeded | pending | failed
        FechaPago       DATETIME2       NOT NULL DEFAULT GETUTCDATE(),

        CONSTRAINT FK_Pagos_Transferencia
            FOREIGN KEY (TransferenciaId) REFERENCES Transferencias (Id)
    );

    CREATE UNIQUE INDEX UX_Pagos_StripeId ON PagosStripe (StripePaymentId);

    PRINT 'Tabla PagosStripe creada.';
END
ELSE
    PRINT 'Tabla PagosStripe ya existe — omitida.';
GO

PRINT '======================================================';
PRINT 'CheeseChain — Esquema SQL Server creado correctamente.';
PRINT '======================================================';
GO
