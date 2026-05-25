-- ============================================================
-- CheeseChain — SQLite (caché pública QR)
-- Script:  001_TrazabilidadCache.sql
-- Uso:     Este script es para SQLite — NO ejecutar en SSMS.
--          Se puede aplicar con DB Browser for SQLite o
--          automáticamente al arrancar la API (DbInitializer).
-- Propósito: Servir la página /trazabilidad/{id} al consumidor
--            sin wallet, sin consultar la blockchain directamente.
-- ============================================================

-- ============================================================
-- Tabla: TrazabilidadCache
-- Snapshot del lote sincronizado desde eventos del contrato
-- ============================================================
CREATE TABLE IF NOT EXISTS TrazabilidadCache (
    LoteIdOnChain           INTEGER PRIMARY KEY,
    NombreQueso             TEXT    NOT NULL,
    TipoQueso               TEXT    NOT NULL,
    DenominacionOrigen      TEXT    NULL,
    FabricanteNombre        TEXT    NOT NULL,
    FabricanteUbicacion     TEXT    NULL,
    FechaElaboracion        TEXT    NOT NULL,   -- ISO 8601 (YYYY-MM-DD)
    FechaCaducidad          TEXT    NOT NULL,
    PesoKg                  REAL    NOT NULL,
    TempMinCelsius          REAL    NOT NULL,
    TempMaxCelsius          REAL    NOT NULL,
    HumedadMinPct           REAL    NOT NULL,
    HumedadMaxPct           REAL    NOT NULL,
    IpfsHashFotos           TEXT    NULL,       -- CID Pinata fotos
    IpfsHashCertificado     TEXT    NULL,       -- CID Pinata certificado DOP
    EstadoActual            TEXT    NOT NULL,   -- "EnFabrica" | "EnTransito" | "EnComercio" | etc.
    TieneAlertaCadenaFrio   INTEGER NOT NULL DEFAULT 0,  -- 0=false 1=true
    UltimaActualizacion     TEXT    NOT NULL DEFAULT (datetime('now'))
);

-- ============================================================
-- Tabla: CheckpointsCache
-- Puntos GPS + temp/humedad del viaje del lote
-- ============================================================
CREATE TABLE IF NOT EXISTS CheckpointsCache (
    Id               INTEGER PRIMARY KEY AUTOINCREMENT,
    LoteIdOnChain    INTEGER NOT NULL REFERENCES TrazabilidadCache(LoteIdOnChain),
    ActorNombre      TEXT    NOT NULL,
    TipoActor        TEXT    NOT NULL,  -- "Fabricante" | "HubLogistico" | "ComercioDetallista"
    Temperatura      REAL    NOT NULL,
    Humedad          REAL    NOT NULL,
    Latitud          REAL    NULL,
    Longitud         REAL    NULL,
    UbicacionNombre  TEXT    NULL,
    AlertaCadenaFrio INTEGER NOT NULL DEFAULT 0,
    Observaciones    TEXT    NULL,
    Timestamp        TEXT    NOT NULL DEFAULT (datetime('now'))  -- ISO 8601
);

CREATE INDEX IF NOT EXISTS IX_CheckpointsCache_Lote
    ON CheckpointsCache (LoteIdOnChain);

CREATE INDEX IF NOT EXISTS IX_CheckpointsCache_Alerta
    ON CheckpointsCache (LoteIdOnChain)
    WHERE AlertaCadenaFrio = 1;
