-- Price range and link to the part page (part of #76, needed by #77).
-- components.price stays as the average price. Safe to run more than once.

BEGIN;

ALTER TABLE components
    ADD COLUMN IF NOT EXISTS price_min DECIMAL(10, 2) CHECK (price_min >= 0),
    ADD COLUMN IF NOT EXISTS price_max DECIMAL(10, 2) CHECK (price_max >= 0),
    ADD COLUMN IF NOT EXISTS product_url VARCHAR(500);

ALTER TABLE components DROP CONSTRAINT IF EXISTS components_price_range_check;
ALTER TABLE components
    ADD CONSTRAINT components_price_range_check CHECK (price_min <= price_max);

COMMIT;
