-- Local development only (run with --seed). Recent Acer models, 2022-2025: about five each of Swift, Aspire,
-- Predator (Helios, Triton), Nitro and TravelMate. Base configuration of each model at its US launch price.
-- Acer announced its 2026 models at CES 2026 without US prices, so they are left out. Rows marked unverified are estimates.
-- Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Few recent Acer models have a free photo, so most
-- show the nearest model of the same line and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Acer')::uuid, 'Acer', 'Taiwan')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Intel Core i7-1260P', 'Intel', 'Core i7', 'X86_64', 12, 2.100),
    ('Intel Core i3-N305', 'Intel', 'Core i3', 'X86_64', 8, 1.800),
    ('Intel Core i5-13420H', 'Intel', 'Core i5', 'X86_64', 8, 2.100),
    ('AMD Ryzen 7 7840U', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.300)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE acer_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO acer_laptops VALUES
    ('Acer Swift 3 (SF314-512, 2022)', 'Swift', '2022-03-08', 'Intel Core i5-1240P', 14.0, 2560, 1440, 1.25, 8, 512, NULL, '{"Pure Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/31/Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg/960px-Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg', 'Pictured: an earlier Acer Swift 3 (SF314-56), not this exact model. Photo: [Donald Trung Quoc Don](https://commons.wikimedia.org/wiki/File:Acer_Swift_3_SF314-56-52CP,_Expert_Veendam_%282020%29_01.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Swift 5 (SF14-71T, 2022)', 'Swift', '2022-06-14', 'Intel Core i7-1260P', 14.0, 2560, 1600, 1.20, 16, 1024, NULL, '{"Mist Green"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a2/Acer_Swift_7_20201101a.jpg/960px-Acer_Swift_7_20201101a.jpg', 'Pictured: an Acer Swift 7, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Acer_Swift_7_20201101a.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Swift Edge 16 (SFA16-41, 2023)', 'Swift', '2023-05-16', 'AMD Ryzen 7 7840U', 16.0, 3200, 2000, 1.23, 16, 1024, NULL, '{"Olivine Black"}', '{"Backlit","UsbC","Fingerprint","Oled","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a2/Acer_Swift_7_20201101a.jpg/960px-Acer_Swift_7_20201101a.jpg', 'Pictured: an Acer Swift 7, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Acer_Swift_7_20201101a.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Acer Swift Go 14 (SFG14-71, 2023)', 'Swift', '2023-03-14', 'Intel Core i7-13700H', 14.0, 2880, 1800, 1.25, 16, 512, NULL, '{"Pure Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled","HighRefresh"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/31/Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg/960px-Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg', 'Pictured: an earlier Acer Swift 3 (SF314-56), not this exact model. Photo: [Donald Trung Quoc Don](https://commons.wikimedia.org/wiki/File:Acer_Swift_3_SF314-56-52CP,_Expert_Veendam_%282020%29_01.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Swift X 14 (SFX14-71G, 2023)', 'Swift', '2023-04-18', 'Intel Core i7-13700H', 14.5, 2880, 1800, 1.50, 16, 1024, NULL, '{"Steel Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/31/Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg/960px-Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg', 'Pictured: an earlier Acer Swift 3 (SF314-56), not this exact model. Photo: [Donald Trung Quoc Don](https://commons.wikimedia.org/wiki/File:Acer_Swift_3_SF314-56-52CP,_Expert_Veendam_%282020%29_01.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Swift 14 AI (SF14-51, 2024)', 'Swift', '2024-09-03', 'Intel Core Ultra 7 258V', 14.0, 2560, 1600, 1.26, 32, 1024, NULL, '{"Steel Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a2/Acer_Swift_7_20201101a.jpg/960px-Acer_Swift_7_20201101a.jpg', 'Pictured: an Acer Swift 7, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Acer_Swift_7_20201101a.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Swift Go 14 AI (SFG14-01, 2024)', 'Swift', '2024-07-09', 'Qualcomm Snapdragon X Plus X1P-64-100', 14.5, 1920, 1200, 1.32, 16, 512, NULL, '{"Pure Silver"}', '{"Backlit","UsbC","Fingerprint"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/31/Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg/960px-Acer_Swift_3_SF314-56-52CP%2C_Expert_Veendam_%282020%29_01.jpg', 'Pictured: an earlier Acer Swift 3 (SF314-56), not this exact model. Photo: [Donald Trung Quoc Don](https://commons.wikimedia.org/wiki/File:Acer_Swift_3_SF314-56-52CP,_Expert_Veendam_%282020%29_01.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Aspire 5 (A515-57, 2022)', 'Aspire', '2022-02-15', 'Intel Core i5-1235U', 15.6, 1920, 1080, 1.76, 8, 512, NULL, '{"Steel Gray"}', '{"Backlit","UsbC","Fingerprint"}', 699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/5a/Aspire_Lite_14_2025.jpg/960px-Aspire_Lite_14_2025.jpg', 'Pictured: Acer Aspire Lite 14 (2025), not this exact model. Photo: [Rakoon](https://commons.wikimedia.org/wiki/File:Aspire_Lite_14_2025.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Acer Aspire Vero 14 (AV14-51, 2022)', 'Aspire', '2022-05-17', 'Intel Core i5-1235U', 14.0, 1920, 1080, 1.40, 8, 512, NULL, '{"Mariana Blue"}', '{"Backlit","UsbC","Fingerprint"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/99/Acer_Aspire_Vero_%2805-01-2023%29.jpg/960px-Acer_Aspire_Vero_%2805-01-2023%29.jpg', 'Photo: [PaulGorduiz106](https://commons.wikimedia.org/wiki/File:Acer_Aspire_Vero_%2805-01-2023%29.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Aspire 3 (A315-510P, 2023)', 'Aspire', '2023-03-21', 'Intel Core i3-N305', 15.6, 1920, 1080, 1.70, 8, 256, NULL, '{"Pure Silver"}', '{"UsbC"}', 399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d4/Acer_Aspire_3_Notebook.jpg/960px-Acer_Aspire_3_Notebook.jpg', 'Pictured: an earlier Acer Aspire 3, not this exact model. Photo: [Oleg Bor](https://commons.wikimedia.org/wiki/File:Acer_Aspire_3_Notebook.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Aspire Go 15 (AG15-31P, 2023)', 'Aspire', '2023-09-05', 'Intel Core i3-N305', 15.6, 1920, 1080, 1.80, 8, 128, NULL, '{"Pure Silver"}', '{"UsbC"}', 299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/5a/Aspire_Lite_14_2025.jpg/960px-Aspire_Lite_14_2025.jpg', 'Pictured: Acer Aspire Lite 14 (2025), not this exact model. Photo: [Rakoon](https://commons.wikimedia.org/wiki/File:Aspire_Lite_14_2025.jpg) · CC0 · Wikimedia Commons'),
    ('Acer Aspire 16 AI (A16-71M, 2025)', 'Aspire', '2025-04-15', 'Intel Core Ultra 5 226V', 16.0, 1920, 1200, 1.50, 16, 512, NULL, '{"Steel Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/5a/Aspire_Lite_14_2025.jpg/960px-Aspire_Lite_14_2025.jpg', 'Pictured: Acer Aspire Lite 14 (2025), not this exact model. Photo: [Rakoon](https://commons.wikimedia.org/wiki/File:Aspire_Lite_14_2025.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Acer Predator Helios Neo 16 (PHN16-71, 2023)', 'Predator', '2023-03-14', 'Intel Core i7-13700HX', 16.0, 1920, 1200, 2.60, 16, 512, NULL, '{"Abyssal Black"}', '{"Backlit","UsbC","HighRefresh"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/77/Predator_Helios_300_20221224.jpg/960px-Predator_Helios_300_20221224.jpg', 'Pictured: an Acer Predator Helios 300, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Predator_Helios_300_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Predator Helios 16 (PH16-71, 2023)', 'Predator', '2023-02-14', 'Intel Core i7-13700HX', 16.0, 2560, 1600, 2.60, 16, 1024, NULL, '{"Abyssal Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/77/Predator_Helios_300_20221224.jpg/960px-Predator_Helios_300_20221224.jpg', 'Pictured: an Acer Predator Helios 300, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Predator_Helios_300_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Acer Predator Triton 17 X (PTX17-71, 2023)', 'Predator', '2023-04-11', 'Intel Core i9-13900HX', 17.0, 2560, 1600, 3.00, 32, 2048, NULL, '{"Sparkly Silver"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/77/Predator_Helios_300_20221224.jpg/960px-Predator_Helios_300_20221224.jpg', 'Pictured: an Acer Predator Helios 300, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Predator_Helios_300_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Acer Predator Helios 18 (PH18-72, 2024)', 'Predator', '2024-03-19', 'Intel Core i9-14900HX', 18.0, 2560, 1600, 3.30, 32, 1024, NULL, '{"Abyssal Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/77/Predator_Helios_300_20221224.jpg/960px-Predator_Helios_300_20221224.jpg', 'Pictured: an Acer Predator Helios 300, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Predator_Helios_300_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Predator Helios Neo 14 (PHN14-51, 2024)', 'Predator', '2024-04-16', 'Intel Core Ultra 7 155H', 14.5, 2880, 1800, 2.00, 16, 1024, NULL, '{"Abyssal Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/77/Predator_Helios_300_20221224.jpg/960px-Predator_Helios_300_20221224.jpg', 'Pictured: an Acer Predator Helios 300, not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:Predator_Helios_300_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Nitro 5 (AN515-58, 2022)', 'Nitro', '2022-02-15', 'Intel Core i5-12500H', 15.6, 1920, 1080, 2.50, 8, 512, NULL, '{"Obsidian Black"}', '{"Backlit","UsbC","HighRefresh"}', 849, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/35/Acer_Nitro_5_%282023-06-12%29.jpg/960px-Acer_Nitro_5_%282023-06-12%29.jpg', 'Pictured: an earlier Acer Nitro 5, not this exact model. Photo: [PaulGorduiz106](https://commons.wikimedia.org/wiki/File:Acer_Nitro_5_%282023-06-12%29.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Nitro 16 (AN16-41, 2023)', 'Nitro', '2023-03-14', 'AMD Ryzen 7 7735HS', 16.0, 1920, 1200, 2.70, 16, 512, NULL, '{"Obsidian Black"}', '{"Backlit","UsbC","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/82/Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg/960px-Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg', 'Pictured: an Acer Nitro V 15, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Nitro 17 (AN17-41, 2023)', 'Nitro', '2023-03-14', 'AMD Ryzen 7 7840HS', 17.3, 1920, 1080, 3.00, 16, 1024, NULL, '{"Obsidian Black"}', '{"Backlit","UsbC","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/82/Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg/960px-Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg', 'Pictured: an Acer Nitro V 15, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Nitro V 15 (ANV15-51, 2023)', 'Nitro', '2023-06-13', 'Intel Core i5-13420H', 15.6, 1920, 1080, 2.10, 8, 512, NULL, '{"Obsidian Black"}', '{"Backlit","UsbC","HighRefresh"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/82/Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg/960px-Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg', 'Photo: [P1898](https://commons.wikimedia.org/wiki/File:Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer Nitro V 16 (ANV16-41, 2024)', 'Nitro', '2024-05-14', 'AMD Ryzen 5 8645HS', 16.0, 1920, 1200, 2.50, 16, 512, NULL, '{"Obsidian Black"}', '{"Backlit","UsbC","HighRefresh"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/82/Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg/960px-Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg', 'Pictured: an Acer Nitro V 15, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:Acer_Nitro_V_15_2026-08-15_gaming_laptop_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Acer TravelMate P4 (TMP414-52, 2022)', 'TravelMate', '2022-04-12', 'Intel Core i5-1235U', 14.0, 1920, 1080, 1.40, 8, 256, NULL, '{"Slate Blue"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e5/Acer_TravelMate_8481TG.jpg/960px-Acer_TravelMate_8481TG.jpg', 'Pictured: Acer TravelMate 8481TG (2011), not this exact model. Photo: [Bootingman](https://commons.wikimedia.org/wiki/File:Acer_TravelMate_8481TG.jpg) · CC BY-SA 3.0 · Wikimedia Commons'),  -- unverified
    ('Acer TravelMate P2 (TMP214-55, 2023)', 'TravelMate', '2023-05-09', 'Intel Core i5-1335U', 14.0, 1920, 1080, 1.50, 8, 256, NULL, '{"Shale Black"}', '{"UsbC","Fingerprint"}', 749, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e5/Acer_TravelMate_8481TG.jpg/960px-Acer_TravelMate_8481TG.jpg', 'Pictured: Acer TravelMate 8481TG (2011), not this exact model. Photo: [Bootingman](https://commons.wikimedia.org/wiki/File:Acer_TravelMate_8481TG.jpg) · CC BY-SA 3.0 · Wikimedia Commons'),  -- unverified
    ('Acer TravelMate P6 14 (TMP614-53, 2023)', 'TravelMate', '2023-03-21', 'Intel Core i7-1355U', 14.0, 1920, 1200, 1.10, 16, 512, NULL, '{"Galaxy Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e5/Acer_TravelMate_8481TG.jpg/960px-Acer_TravelMate_8481TG.jpg', 'Pictured: Acer TravelMate 8481TG (2011), not this exact model. Photo: [Bootingman](https://commons.wikimedia.org/wiki/File:Acer_TravelMate_8481TG.jpg) · CC BY-SA 3.0 · Wikimedia Commons'),  -- unverified
    ('Acer TravelMate P6 14 AI (TMP614-54, 2024)', 'TravelMate', '2024-11-12', 'Intel Core Ultra 7 258V', 14.0, 2880, 1800, 0.98, 32, 1024, NULL, '{"Galaxy Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/e/e5/Acer_TravelMate_8481TG.jpg/960px-Acer_TravelMate_8481TG.jpg', 'Pictured: Acer TravelMate 8481TG (2011), not this exact model. Photo: [Bootingman](https://commons.wikimedia.org/wiki/File:Acer_TravelMate_8481TG.jpg) · CC BY-SA 3.0 · Wikimedia Commons');  -- unverified

-- One tag per Acer line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:swift')::uuid, 'swift', 'Acer Swift'),
    (md5('tag:aspire')::uuid, 'aspire', 'Acer Aspire'),
    (md5('tag:predator')::uuid, 'predator', 'Acer Predator'),
    (md5('tag:nitro')::uuid, 'nitro', 'Acer Nitro'),
    (md5('tag:travelmate')::uuid, 'travelmate', 'Acer TravelMate')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE acer_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('acer-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(l.line) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM acer_laptops l;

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
FROM acer_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Acer')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM acer_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM acer_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
