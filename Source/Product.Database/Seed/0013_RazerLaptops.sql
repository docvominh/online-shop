-- Local development only (run with --seed). Razer Blade laptops, 2022-2026, in 14-, 15-, 16-, 17- and 18-inch sizes.
-- Base configuration of each model at its US launch price. Of the 2026 models only the Blade 16 and Blade 18 had US
-- prices. Rows marked unverified are estimates. Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Commons
-- has no free photo of a recent Blade, so each shows an earlier Blade Pro and the credit says so.
-- No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Razer')::uuid, 'Razer', 'United States')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('AMD Ryzen 9 6900HX', 'AMD', 'Ryzen 9', 'X86_64', 8, 3.300),
    ('AMD Ryzen 9 7940HS', 'AMD', 'Ryzen 9', 'X86_64', 8, 4.000),
    ('AMD Ryzen AI 9 365', 'AMD', 'Ryzen AI 9', 'X86_64', 10, 2.000),
    ('Intel Core i7-12800H', 'Intel', 'Core i7', 'X86_64', 14, 2.400),
    ('Intel Core i7-13800H', 'Intel', 'Core i7', 'X86_64', 14, 2.500),
    ('Intel Core i9-13950HX', 'Intel', 'Core i9', 'X86_64', 24, 2.200),
    ('Intel Core Ultra X9 388H', 'Intel', 'Core Ultra X9', 'X86_64', 16, 2.100),
    ('Intel Core Ultra 9 290HX Plus', 'Intel', 'Core Ultra 9', 'X86_64', 24, 2.200)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE razer_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO razer_laptops VALUES
    ('Razer Blade 14 (2022)', 'Blade', '2022-02-15', 'AMD Ryzen 9 6900HX', 14.0, 1920, 1080, 1.78, 16, 1024, NULL, '{"Black","Mercury"}', '{"Backlit","UsbC","HighRefresh"}', 1999.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Razer Blade 15 (2022)', 'Blade', '2022-02-15', 'Intel Core i7-12800H', 15.6, 1920, 1080, 2.01, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2499.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 17 (2022)', 'Blade', '2022-02-15', 'Intel Core i7-12800H', 17.3, 2560, 1440, 2.75, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2699.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 14 (2023)', 'Blade', '2023-03-14', 'AMD Ryzen 9 7940HS', 14.0, 2560, 1600, 1.84, 16, 1024, NULL, '{"Black","Mercury"}', '{"Backlit","UsbC","HighRefresh"}', 2399.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 15 (2023)', 'Blade', '2023-01-31', 'Intel Core i7-13800H', 15.6, 2560, 1440, 2.01, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2499.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 16 (2023)', 'Blade', '2023-02-14', 'Intel Core i9-13950HX', 16.0, 2560, 1600, 2.45, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2699.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Razer Blade 18 (2023)', 'Blade', '2023-02-14', 'Intel Core i9-13950HX', 18.0, 2560, 1600, 3.20, 32, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2899.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Razer Blade 14 (2024)', 'Blade', '2024-02-13', 'AMD Ryzen 9 8945HS', 14.0, 2560, 1600, 1.84, 16, 1024, NULL, '{"Black","Mercury"}', '{"Backlit","UsbC","HighRefresh"}', 2199.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 16 (2024)', 'Blade', '2024-02-13', 'Intel Core i9-14900HX', 16.0, 2560, 1600, 2.45, 16, 1024, NULL, '{"Black","Mercury"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 2999.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 18 (2024)', 'Blade', '2024-02-13', 'Intel Core i9-14900HX', 18.0, 2560, 1600, 3.10, 32, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3099.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 14 (2025)', 'Blade', '2025-05-20', 'AMD Ryzen AI 9 365', 14.0, 2880, 1800, 1.62, 16, 1024, NULL, '{"Black","Mercury"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 2299.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 16 (2025)', 'Blade', '2025-03-25', 'AMD Ryzen AI 9 HX 370', 16.0, 2560, 1600, 2.14, 32, 1024, NULL, '{"Black"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 2399.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 18 (2025)', 'Blade', '2025-03-25', 'Intel Core Ultra 9 275HX', 18.0, 3840, 2400, 3.20, 32, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3199.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Razer Blade 16 (2026)', 'Blade', '2026-03-17', 'Intel Core Ultra X9 388H', 16.0, 2560, 1600, 2.10, 32, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 3499.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Razer Blade 18 (2026)', 'Blade', '2026-06-23', 'Intel Core Ultra 9 290HX Plus', 18.0, 3840, 2400, 3.20, 32, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3999.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/6d/Razer_Blade_Pro_1_2018-02-13.jpg/960px-Razer_Blade_Pro_1_2018-02-13.jpg', 'Pictured: an earlier Razer Blade Pro (17-inch), not this exact model. Photo: [FASTILY](https://commons.wikimedia.org/wiki/File:Razer_Blade_Pro_1_2018-02-13.jpg) · CC BY-SA 4.0 · Wikimedia Commons');  -- unverified

-- One tag per Razer line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:blade')::uuid, 'blade', 'Razer Blade')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE razer_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('razer-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(regexp_replace(l.line, '([a-z])([A-Z])', '\1-\2', 'g')) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM razer_laptops l;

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
FROM razer_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Razer')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM razer_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM razer_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
