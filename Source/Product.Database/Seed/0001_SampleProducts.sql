-- Local development only (run with --seed). Same product ids and prices as the Order and Inventory samples.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'cable', 'Cables'),
    ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'switch', 'Switches');

INSERT INTO "Products" ("Id", "FriendlyUrl", "Name", "ShortDescription", "ProductImage", "Description", "ProductSize",
                        "Price", "PriceDiscounted", "PricePartner", "Published", "PublishedBy", "PublishedOn", "CreatedBy", "CreatedOn") VALUES
    ('11111111-1111-1111-1111-111111111111', 'sample-cable-10m', 'Sample cable 10m', 'Copper cable, 10 m', 'https://placehold.co/600x400',
     '**Copper** cable, 2.5 mm²', 'Medium', 30.00, 25.00, 20.00, true, 'seed', now(), 'seed', now()),
    ('22222222-2222-2222-2222-222222222222', 'sample-switch', 'Sample switch', 'Wall switch', 'https://placehold.co/600x400',
     NULL, 'Small', 12.50, NULL, NULL, true, 'seed', now(), 'seed', now());

INSERT INTO "ProductTags" ("ProductId", "TagId") VALUES
    ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
    ('22222222-2222-2222-2222-222222222222', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb');
