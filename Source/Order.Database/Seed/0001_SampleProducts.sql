-- Local development only (run with --seed). In production these rows come from Product.Api's ProductUpdated events.
INSERT INTO "Products" ("Id", "Name", "UnitPrice", "FriendlyUrl", "ProductImage", "LargeItem", "Published") VALUES
    ('11111111-1111-1111-1111-111111111111', 'Sample cable 10m', 25.00, 'sample-cable-10m', 'https://placehold.co/600x400', false, true),
    ('22222222-2222-2222-2222-222222222222', 'Sample switch', 12.50, 'sample-switch', 'https://placehold.co/600x400', false, true);
