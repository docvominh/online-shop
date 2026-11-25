-- Local development only (run with --seed). Matches Inventory.Database's sample stock, as if StockChanged had arrived.
-- A count that already came through StockChanged is newer, so it's kept.
INSERT INTO "ProductStocks" ("ProductId", "Available", "ChangedOn") VALUES
    ('11111111-1111-1111-1111-111111111111', 5, now()),
    ('22222222-2222-2222-2222-222222222222', 0, now())
ON CONFLICT ("ProductId") DO NOTHING;
