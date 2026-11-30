-- Local development only (run with --seed). Gigabyte laptops, 2022-2025: Aorus, Aero and the budget G5, G6 and Gaming
-- A16. Base configuration of each model at its US launch price. Gigabyte announced its 2026 models at CES 2026 without
-- US prices, so they are left out. Every row is an estimate (marked unverified). Commons has no free photo of a recent
-- Gigabyte laptop on its own, so each row shows a generic gaming laptop of another brand and the credit says so.
-- No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Gigabyte')::uuid, 'Gigabyte', 'Taiwan')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Intel Core i9-13900H', 'Intel', 'Core i9', 'X86_64', 14, 2.600)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE gigabyte_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO gigabyte_laptops VALUES
    ('Gigabyte Aorus 15 (XE5, 2022)', 'Aorus', '2022-02-15', 'Intel Core i7-12700H', 15.6, 2560, 1440, 2.40, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus 17X (XES, 2022)', 'Aorus', '2022-03-15', 'Intel Core i9-12900HX', 17.3, 1920, 1080, 2.70, 32, 2048, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus 15 (BKF, 2023)', 'Aorus', '2023-02-14', 'Intel Core i7-13700H', 15.6, 2560, 1440, 2.40, 16, 1024, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus 16X (2023)', 'Aorus', '2023-04-11', 'Intel Core i9-13900HX', 16.0, 2560, 1600, 2.30, 16, 1024, NULL, '{"Aurora Gray"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus 17X (AZF, 2023)', 'Aorus', '2023-02-14', 'Intel Core i9-13900HX', 17.3, 2560, 1440, 2.90, 32, 2048, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus 16X (2024)', 'Aorus', '2024-03-12', 'Intel Core i7-14650HX', 16.0, 2560, 1600, 2.30, 16, 1024, NULL, '{"Aurora Gray"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aorus Master 16 (2025)', 'Aorus', '2025-03-18', 'Intel Core Ultra 9 275HX', 16.0, 2560, 1600, 2.50, 32, 2048, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 3299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aero 16 OLED (XE5, 2022)', 'Aero', '2022-02-15', 'Intel Core i7-12700H', 16.0, 3840, 2400, 2.30, 16, 1024, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 2199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aero 14 OLED (BMF, 2023)', 'Aero', '2023-03-14', 'Intel Core i7-13700H', 14.0, 2880, 1800, 1.40, 16, 1024, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 1449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aero 16 OLED (BSF, 2023)', 'Aero', '2023-03-14', 'Intel Core i9-13900H', 16.0, 3840, 2400, 2.10, 16, 1024, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 2099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Aero X16 (2025)', 'Aero', '2025-06-10', 'AMD Ryzen AI 9 HX 370', 16.0, 2560, 1600, 1.90, 32, 1024, NULL, '{"Silver"}', '{"Backlit","UsbC","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte G5 (KF, 2023)', 'GigabyteGaming', '2023-02-14', 'Intel Core i5-12500H', 15.6, 1920, 1080, 1.90, 8, 512, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte G6 (KF, 2023)', 'GigabyteGaming', '2023-02-14', 'Intel Core i7-13620H', 16.0, 1920, 1200, 2.20, 16, 512, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte G6X (2024)', 'GigabyteGaming', '2024-03-12', 'Intel Core i7-13650HX', 16.0, 1920, 1200, 2.50, 16, 1024, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Gigabyte Gaming A16 (2025)', 'GigabyteGaming', '2025-04-15', 'Intel Core i7-13620H', 16.0, 1920, 1200, 2.20, 16, 1024, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a9/Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png/960px-Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png', 'Pictured: an exone go gaming laptop, not a Gigabyte laptop. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:Laptop_der_Marke_exone_go_20240203_HOF06886_RAW-Export_000276.png) · CC BY 4.0 · Wikimedia Commons');  -- unverified

-- One tag per Gigabyte line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:aorus')::uuid, 'aorus', 'Gigabyte Aorus'),
    (md5('tag:aero')::uuid, 'aero', 'Gigabyte Aero'),
    (md5('tag:gigabyte-gaming')::uuid, 'gigabyte-gaming', 'Gigabyte Gaming')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE gigabyte_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('gigabyte-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(regexp_replace(l.line, '([a-z])([A-Z])', '\1-\2', 'g')) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM gigabyte_laptops l;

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
FROM gigabyte_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Gigabyte')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM gigabyte_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM gigabyte_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
