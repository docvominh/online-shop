-- Local development only (run with --seed). Microsoft Surface laptops, 2022-2026: Surface Laptop, Surface Laptop Go and
-- Surface Laptop Studio (Surface Pro, a tablet with a detachable keyboard, is left out). Base configuration of each model at
-- its US launch price. The 2026 prices come from press reports, which disagree on the 13.8-inch model.
-- Rows marked unverified are estimates. Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Most show the
-- nearest Surface model and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Microsoft')::uuid, 'Microsoft', 'United States')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Qualcomm Snapdragon X Plus X1P-26-100', 'Qualcomm', 'Snapdragon X', 'Arm64', 8, 3.000)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE microsoft_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO microsoft_laptops VALUES
    ('Microsoft Surface Laptop 5 (13.5-inch, 2022)', 'SurfaceLaptop', '2022-10-25', 'Intel Core i5-1235U', 13.5, 2256, 1504, 1.27, 8, 256, 18, '{"Platinum","Matte Black","Sage","Sandstone"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop 5 (15-inch, 2022)', 'SurfaceLaptop', '2022-10-25', 'Intel Core i7-1255U', 15.0, 2496, 1664, 1.56, 8, 256, 17, '{"Platinum","Matte Black"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop 6 for Business (13.5-inch, 2024)', 'SurfaceLaptop', '2024-04-09', 'Intel Core Ultra 5 135H', 13.5, 2256, 1504, 1.37, 8, 256, 18.5, '{"Platinum","Black"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop 6 for Business (15-inch, 2024)', 'SurfaceLaptop', '2024-04-09', 'Intel Core Ultra 5 135H', 15.0, 2496, 1664, 1.69, 8, 256, 19, '{"Platinum","Black"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop 7th Edition (13.8-inch, 2024)', 'SurfaceLaptop', '2024-06-18', 'Qualcomm Snapdragon X Plus X1P-64-100', 13.8, 2304, 1536, 1.34, 16, 256, 20, '{"Platinum","Black","Dune","Sapphire"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop 7th Edition (15-inch, 2024)', 'SurfaceLaptop', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-80-100', 15.0, 2496, 1664, 1.66, 16, 256, 22, '{"Platinum","Black"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop (13-inch, 2025)', 'SurfaceLaptop', '2025-05-20', 'Qualcomm Snapdragon X Plus X1P-26-100', 13.0, 1920, 1280, 1.22, 16, 256, 23, '{"Platinum","Violet","Ocean"}', '{"UsbC","Touchscreen"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop (13-inch, Intel, 2026)', 'SurfaceLaptop', '2026-05-19', 'Intel Core Ultra 7 355', 13.0, 1920, 1280, 1.24, 16, 512, NULL, '{"Platinum"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop (13.8-inch, Snapdragon X2, 2026)', 'SurfaceLaptop', '2026-06-18', 'Qualcomm Snapdragon X2 Elite X2E-80-100', 13.8, 2304, 1536, 1.34, 16, 512, NULL, '{"Platinum","Black"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop (15-inch, Snapdragon X2, 2026)', 'SurfaceLaptop', '2026-06-18', 'Qualcomm Snapdragon X2 Elite X2E-80-100', 15.0, 2496, 1664, 1.66, 16, 512, NULL, '{"Platinum","Black"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3a/Microsoft_Surface_Laptop_7.jpg/960px-Microsoft_Surface_Laptop_7.jpg', 'Pictured: Surface Laptop 7th Edition (13.8-inch, 2024), not this exact model. Photo: [StrangeApparition2011](https://commons.wikimedia.org/wiki/File:Microsoft_Surface_Laptop_7.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Microsoft Surface Laptop Go 2 (2022)', 'SurfaceLaptopGo', '2022-06-07', 'Intel Core i5-1135G7', 12.4, 1536, 1024, 1.13, 8, 128, 13.5, '{"Platinum","Ice Blue","Sage","Sandstone"}', '{"UsbC","Touchscreen"}', 599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f7/A_platinum_Microsoft_Surface_Laptop_Go.jpg/960px-A_platinum_Microsoft_Surface_Laptop_Go.jpg', 'Pictured: Surface Laptop Go (2020), not this exact model. Photo: [Ckazemi](https://commons.wikimedia.org/wiki/File:A_platinum_Microsoft_Surface_Laptop_Go.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop Go 3 (2023)', 'SurfaceLaptopGo', '2023-10-03', 'Intel Core i5-1235U', 12.4, 1536, 1024, 1.13, 8, 256, 15, '{"Platinum","Ice Blue","Sage","Sandstone"}', '{"UsbC","Fingerprint","Touchscreen"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/f/f7/A_platinum_Microsoft_Surface_Laptop_Go.jpg/960px-A_platinum_Microsoft_Surface_Laptop_Go.jpg', 'Pictured: Surface Laptop Go (2020), not this exact model. Photo: [Ckazemi](https://commons.wikimedia.org/wiki/File:A_platinum_Microsoft_Surface_Laptop_Go.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Microsoft Surface Laptop Studio 2 (2023)', 'SurfaceLaptopStudio', '2023-10-03', 'Intel Core i7-13700H', 14.4, 2400, 1600, 1.98, 16, 512, 19, '{"Platinum"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen","HighRefresh"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c1/Surface_Laptop_Studio_-_2.jpg/960px-Surface_Laptop_Studio_-_2.jpg', 'Pictured: Surface Laptop Studio (2021), not this exact model. Photo: [KKPCW](https://commons.wikimedia.org/wiki/File:Surface_Laptop_Studio_-_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons');

-- One tag per Microsoft line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:surface-laptop')::uuid, 'surface-laptop', 'Microsoft Surface Laptop'),
    (md5('tag:surface-laptop-go')::uuid, 'surface-laptop-go', 'Microsoft Surface Laptop Go'),
    (md5('tag:surface-laptop-studio')::uuid, 'surface-laptop-studio', 'Microsoft Surface Laptop Studio')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE microsoft_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('microsoft-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(regexp_replace(l.line, '([a-z])([A-Z])', '\1-\2', 'g')) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM microsoft_laptops l;

INSERT INTO "Products" ("Id", "FriendlyUrl", "Name", "ShortDescription", "ProductImage", "ImageCredit", "Description", "ProductSize",
                        "Price", "PriceDiscounted", "PricePartner", "Published", "PublishedBy", "PublishedOn", "CreatedBy", "CreatedOn")
SELECT r.id,
       r.url,
       r.model,
       -- e.g. Intel Core Ultra 7 155H · 14.0-inch · 16 GB · 512 GB SSD
       concat_ws(' · ', r.processor, r.screen || '-inch', r.ram_gb || ' GB',
                 CASE WHEN r.storage_gb >= 1024 THEN r.storage_gb / 1024 || ' TB' ELSE r.storage_gb || ' GB' END || ' SSD'),
       r.image,
       r.credit,
       NULL,
       CASE WHEN r.screen >= 17 OR r.kg >= 3.5 THEN 'Large' WHEN r.screen >= 14 THEN 'Medium' ELSE 'Small' END,
       r.price,
       -- 20% off the 2023 models, so price filters and sorts meet both prices.
       CASE WHEN extract(YEAR FROM r.released) = 2023 THEN round(r.price * 0.8) END,
       round(r.price * 0.8),
       true, 'seed', r.released::timestamptz, 'seed', now()
FROM microsoft_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Microsoft')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM microsoft_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM microsoft_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
