-- ============================================================
-- Migración 002 — Añadir columna unidades_vendidas a lotes
-- Permite rastrear el stock vendido vía Stripe Checkout.
-- Ejecutar una sola vez contra la BD de PostgreSQL.
-- ============================================================

ALTER TABLE lotes
    ADD COLUMN IF NOT EXISTS unidades_vendidas INT NOT NULL DEFAULT 0;

-- Verificar
SELECT column_name, data_type, column_default
FROM   information_schema.columns
WHERE  table_name = 'lotes' AND column_name = 'unidades_vendidas';
