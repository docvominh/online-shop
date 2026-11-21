-- Local development only. Fills the checkout columns (0002_Checkout.sql) for databases seeded before they existed.
UPDATE "Products" SET "FriendlyUrl" = 'sample-cable-10m', "ProductImage" = 'https://placehold.co/600x400'
WHERE "Id" = '11111111-1111-1111-1111-111111111111';

UPDATE "Products" SET "FriendlyUrl" = 'sample-switch', "ProductImage" = 'https://placehold.co/600x400'
WHERE "Id" = '22222222-2222-2222-2222-222222222222';
