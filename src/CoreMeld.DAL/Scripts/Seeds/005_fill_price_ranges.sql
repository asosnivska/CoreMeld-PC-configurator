-- Seed 005: initial price range for the existing parts.
-- Only one price is known for them, so min = max = price. The parser (#76)
-- will write real ranges and product_url. Rows that already have a range
-- are not touched. Safe to run more than once.

BEGIN;

UPDATE components SET price_min = price, price_max = price
WHERE price_min IS NULL AND price_max IS NULL;

COMMIT;
