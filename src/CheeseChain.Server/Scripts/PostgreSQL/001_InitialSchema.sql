-- ============================================================
-- CheeseChain — Esquema PostgreSQL
-- Script:  001_InitialSchema.sql
-- Motor:   PostgreSQL 16 (Docker)
-- BD:      cheesechain
-- Usuario: cheesechain / cheesechain_dev
--
-- Ejecutar:  Automático vía Docker (docker-entrypoint-initdb.d)
-- Manual:    psql -h localhost -U cheesechain -d cheesechain -f 001_InitialSchema.sql
--
-- ⚠️ Si el esquema cambia: docker compose down -v && docker compose up -d
-- ============================================================

-- ============================================================
-- Tabla: actores
-- Participantes del ecosistema: Fabricantes, Hubs Logísticos, Comercios.
-- rol:    1=Fabricante  2=HubLogístico  3=ComercioDetallista
-- estado: 0=Pendiente   1=Aprobado      2=Suspendido
-- ============================================================
CREATE TABLE IF NOT EXISTS actores (
    id               SERIAL          PRIMARY KEY,
    direccion_wallet VARCHAR(42)     NOT NULL,
    nombre           VARCHAR(200)    NOT NULL,
    rol              SMALLINT        NOT NULL,
    estado           SMALLINT        NOT NULL DEFAULT 0,
    ubicacion        VARCHAR(500),
    latitud          DECIMAL(10,7),
    longitud         DECIMAL(10,7),
    fecha_alta       TIMESTAMP       NOT NULL DEFAULT NOW(),
    fecha_modif      TIMESTAMP       NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_actores_wallet ON actores (LOWER(direccion_wallet));
CREATE INDEX        IF NOT EXISTS ix_actores_rol    ON actores (rol);
CREATE INDEX        IF NOT EXISTS ix_actores_estado ON actores (estado);

-- ============================================================
-- Tabla: lotes
-- Cada lote de queso creado por un Fabricante aprobado.
-- Tiene referencia al ID on-chain (smart contract) y datos off-chain (IPFS, QR).
-- estado: 0=Creado  1=EnTransito  2=EnHub  3=EnComercio  4=EnVenta  5=Vendido
-- ============================================================
CREATE TABLE IF NOT EXISTS lotes (
    id                       SERIAL          PRIMARY KEY,
    lote_id_on_chain         BIGINT          NOT NULL,
    fabricante_address       VARCHAR(42)     NOT NULL,
    tipo_queso               VARCHAR(200)    NOT NULL,
    denominacion_origen      VARCHAR(200)    NOT NULL DEFAULT '',
    fecha_elaboracion        TIMESTAMP       NOT NULL,
    fecha_inicio_maduracion  TIMESTAMP       NOT NULL,
    fecha_caducidad          TIMESTAMP       NOT NULL,
    cantidad_gramos          INTEGER         NOT NULL,
    num_unidades             INTEGER         NOT NULL DEFAULT 1,
    temp_min_requerida       DECIMAL(5,2)    NOT NULL,
    temp_max_requerida       DECIMAL(5,2)    NOT NULL,
    humedad_min_requerida    INTEGER         NOT NULL,
    humedad_max_requerida    INTEGER         NOT NULL,
    ipfs_metadata_hash       VARCHAR(100)    NOT NULL DEFAULT '',
    qr_url                   VARCHAR(500),
    estado                   SMALLINT        NOT NULL DEFAULT 0,
    fecha_creacion           TIMESTAMP       NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_lotes_on_chain       ON lotes (lote_id_on_chain);
CREATE INDEX        IF NOT EXISTS ix_lotes_fabricante      ON lotes (LOWER(fabricante_address));
CREATE INDEX        IF NOT EXISTS ix_lotes_estado          ON lotes (estado);

-- ============================================================
-- Tabla: checkpoints
-- Evento de trazabilidad: cada vez que un actor registra
-- la posición, temperatura y humedad del lote.
-- tipo_checkpoint: "Fabricacion" | "SalidaFabrica" | "LlegadaHub" |
--                  "SalidaHub"   | "LlegadaComercio" | "EnVenta"
-- ============================================================
CREATE TABLE IF NOT EXISTS checkpoints (
    id                   SERIAL          PRIMARY KEY,
    lote_id              INTEGER         NOT NULL REFERENCES lotes (id),
    actor_address        VARCHAR(42)     NOT NULL,
    actor_nombre         VARCHAR(200)    NOT NULL DEFAULT '',
    tipo_checkpoint      VARCHAR(50)     NOT NULL,
    timestamp_evento     TIMESTAMP       NOT NULL DEFAULT NOW(),
    latitud              DECIMAL(10,7),
    longitud             DECIMAL(10,7),
    ubicacion_nombre     VARCHAR(300),
    temperatura          DECIMAL(5,2)    NOT NULL,
    humedad              INTEGER         NOT NULL,
    alerta_cadena_frio   BOOLEAN         NOT NULL DEFAULT FALSE,
    notas                VARCHAR(1000)   NOT NULL DEFAULT ''
);

CREATE INDEX IF NOT EXISTS ix_checkpoints_lote    ON checkpoints (lote_id);
CREATE INDEX IF NOT EXISTS ix_checkpoints_actor   ON checkpoints (LOWER(actor_address));
CREATE INDEX IF NOT EXISTS ix_checkpoints_tipo    ON checkpoints (tipo_checkpoint);
-- Índice parcial solo sobre filas con alerta (consultas de cold-chain eficientes)
CREATE INDEX IF NOT EXISTS ix_checkpoints_alerta  ON checkpoints (lote_id)
    WHERE alerta_cadena_frio = TRUE;

-- ============================================================
-- Tabla: transferencias
-- Cambios de custodia entre actores.
-- Flujo válido: Fabricante (rol 1) → Hub (rol 2) → Comercio (rol 3)
-- estado: 0=Pendiente  1=Aceptada  2=Rechazada
-- ============================================================
CREATE TABLE IF NOT EXISTS transferencias (
    id               SERIAL          PRIMARY KEY,
    lote_id          INTEGER         NOT NULL REFERENCES lotes (id),
    from_address     VARCHAR(42)     NOT NULL,
    to_address       VARCHAR(42)     NOT NULL,
    fecha_solicitud  TIMESTAMP       NOT NULL DEFAULT NOW(),
    estado           SMALLINT        NOT NULL DEFAULT 0
);

CREATE INDEX IF NOT EXISTS ix_trans_lote    ON transferencias (lote_id);
CREATE INDEX IF NOT EXISTS ix_trans_from    ON transferencias (LOWER(from_address));
CREATE INDEX IF NOT EXISTS ix_trans_to      ON transferencias (LOWER(to_address));
CREATE INDEX IF NOT EXISTS ix_trans_estado  ON transferencias (estado);

-- ============================================================
-- Tabla: pagos_stripe
-- Pagos asociados a la compra de lotes en el comercio.
-- ============================================================
CREATE TABLE IF NOT EXISTS pagos_stripe (
    id                SERIAL          PRIMARY KEY,
    lote_id           INTEGER         NOT NULL REFERENCES lotes (id),
    stripe_session_id VARCHAR(200)    NOT NULL,
    stripe_payment_id VARCHAR(200),
    importe_centimos  INTEGER         NOT NULL,
    estado            VARCHAR(50)     NOT NULL DEFAULT 'pending',
    fecha_creacion    TIMESTAMP       NOT NULL DEFAULT NOW(),
    fecha_pago        TIMESTAMP
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_pagos_session ON pagos_stripe (stripe_session_id);
CREATE INDEX        IF NOT EXISTS ix_pagos_lote    ON pagos_stripe (lote_id);

-- ============================================================
-- Tabla: audit_logs
-- Registro de auditoría de todos los requests HTTP que llegan a la API.
-- Captura: método, ruta, IP, wallet, body request/response, status y duración.
-- Permite reconstruir exactamente qué JSON llegó y qué respondió la API.
-- ============================================================
CREATE TABLE IF NOT EXISTS audit_logs (
    id                  BIGSERIAL       PRIMARY KEY,

    -- Identificación del request
    timestamp_utc       TIMESTAMP       NOT NULL DEFAULT NOW(),
    metodo_http         VARCHAR(10)     NOT NULL,                -- GET, POST, PATCH, etc.
    ruta                VARCHAR(500)    NOT NULL,                -- /api/v1/lotes
    query_string        VARCHAR(1000)   NOT NULL DEFAULT '',     -- ?page=1&size=10
    content_type        VARCHAR(200)    NOT NULL DEFAULT '',     -- application/json

    -- Origen del request
    ip_origen           VARCHAR(50)     NOT NULL DEFAULT '',     -- 127.0.0.1 / ::1
    actor_wallet        VARCHAR(42)     NOT NULL DEFAULT '',     -- X-Wallet-Address header
    user_agent          VARCHAR(500)    NOT NULL DEFAULT '',     -- navegador o cliente HTTP

    -- Cuerpo del request (JSON que llegó)
    request_body        TEXT            NOT NULL DEFAULT '',     -- JSON truncado a 8 KB
    request_body_bytes  INTEGER         NOT NULL DEFAULT 0,      -- tamaño real en bytes

    -- Respuesta de la API
    respuesta_status    INTEGER         NOT NULL DEFAULT 0,      -- 200, 201, 400, 500...
    respuesta_body      TEXT            NOT NULL DEFAULT '',     -- JSON truncado a 8 KB
    respuesta_bytes     INTEGER         NOT NULL DEFAULT 0,      -- tamaño real en bytes

    -- Métricas
    duracion_ms         INTEGER         NOT NULL DEFAULT 0,      -- tiempo total del request

    -- Errores (si los hay)
    tiene_error         BOOLEAN         NOT NULL DEFAULT FALSE,
    mensaje_error       TEXT            NOT NULL DEFAULT ''
);

-- Índices para consultas frecuentes en el AuditController
CREATE INDEX IF NOT EXISTS ix_audit_timestamp   ON audit_logs (timestamp_utc DESC);
CREATE INDEX IF NOT EXISTS ix_audit_ruta        ON audit_logs (ruta);
CREATE INDEX IF NOT EXISTS ix_audit_metodo      ON audit_logs (metodo_http);
CREATE INDEX IF NOT EXISTS ix_audit_status      ON audit_logs (respuesta_status);
CREATE INDEX IF NOT EXISTS ix_audit_wallet      ON audit_logs (actor_wallet)
    WHERE actor_wallet <> '';
CREATE INDEX IF NOT EXISTS ix_audit_ip          ON audit_logs (ip_origen);
CREATE INDEX IF NOT EXISTS ix_audit_errores     ON audit_logs (timestamp_utc DESC)
    WHERE tiene_error = TRUE;

-- ============================================================
DO $$
BEGIN
    RAISE NOTICE 'CheeseChain v2 — Esquema PostgreSQL creado correctamente.';
END $$;
