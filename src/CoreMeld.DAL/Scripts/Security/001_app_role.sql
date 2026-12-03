-- Database role of the desktop application (#55): it reads the catalog and only
-- inserts into the log. Run once by the database owner after all migrations;
-- safe to run again (do so after adding a new catalog table).
-- The password is not stored here. Set it separately:
--     ALTER ROLE coremeld_app PASSWORD '<strong password>';

BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'coremeld_app') THEN
        CREATE ROLE coremeld_app LOGIN;
    END IF;
END
$$;

-- Protection against runaway queries; not against a deliberate attack.
ALTER ROLE coremeld_app CONNECTION LIMIT 20;
ALTER ROLE coremeld_app SET statement_timeout = '15s';

REVOKE ALL ON ALL TABLES IN SCHEMA public FROM coremeld_app;
GRANT USAGE ON SCHEMA public TO coremeld_app;

GRANT SELECT ON
    categories, sockets, form_factors, components,
    cpus, motherboards, gpus, ram_modules, power_supplies, cases,
    storage_drives, cpu_coolers, cpu_cooler_sockets
TO coremeld_app;

GRANT INSERT ON app_logs TO coremeld_app;

COMMIT;
