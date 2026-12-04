-- Seed 006: power connector data of the RTX 4060 (id 2) on databases that had the
-- row before migration 003 added the columns. Seed 001 inserts with ON CONFLICT DO
-- NOTHING, so the values stayed NULL and the engine failed on such a database.
-- Safe to run more than once; filled rows are not touched.

BEGIN;

-- ASUS Dual RTX 4060: 1 x 8-pin (same values as in seed 001)
UPDATE gpus SET power_connector_type = 2, power_connector_count = 1
WHERE component_id = 2 AND (power_connector_type IS NULL OR power_connector_count IS NULL);

COMMIT;
