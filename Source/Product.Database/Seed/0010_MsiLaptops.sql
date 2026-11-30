-- Local development only (run with --seed). Recent MSI laptops, 2022-2026: Titan, Raider, Stealth, Katana (with the
-- budget Sword, Cyborg and Thin models), Prestige and Modern. Base configuration of each model at its US launch price.
-- Of MSI's CES 2026 models only the Prestige 16 and Prestige 16 Flip had US prices, so the other 2026 models are left
-- out. Rows marked unverified are estimates. Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Commons
-- has few MSI photos, so most show an earlier MSI model and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:MSI')::uuid, 'MSI', 'Taiwan')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Intel Core i9-12900HX', 'Intel', 'Core i9', 'X86_64', 16, 2.300),
    ('Intel Core i5-12450H', 'Intel', 'Core i5', 'X86_64', 8, 2.000),
    ('Intel Core Ultra 9 185H', 'Intel', 'Core Ultra 9', 'X86_64', 16, 2.300),
    ('Intel Core Ultra X7 358H', 'Intel', 'Core Ultra X7', 'X86_64', 16, 1.900)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE msi_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO msi_laptops VALUES
    ('MSI Titan GT77 (12UHS, 2022)', 'Titan', '2022-05-10', 'Intel Core i9-12900HX', 17.3, 1920, 1080, 3.30, 32, 1024, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8c/MSI_GT76_Titan_20190601.jpg/960px-MSI_GT76_Titan_20190601.jpg', 'Pictured: MSI GT76 Titan (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GT76_Titan_20190601.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Titan GT77 HX (13VI, 2023)', 'Titan', '2023-02-14', 'Intel Core i9-13980HX', 17.3, 3840, 2160, 3.30, 64, 2048, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 4199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8c/MSI_GT76_Titan_20190601.jpg/960px-MSI_GT76_Titan_20190601.jpg', 'Pictured: MSI GT76 Titan (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GT76_Titan_20190601.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Titan 18 HX (A14V, 2024)', 'Titan', '2024-02-20', 'Intel Core i9-14900HX', 18.0, 3840, 2400, 3.60, 128, 4096, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 4999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/8c/MSI_GT76_Titan_20190601.jpg/960px-MSI_GT76_Titan_20190601.jpg', 'Pictured: MSI GT76 Titan (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GT76_Titan_20190601.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('MSI Raider GE76 (12UH, 2022)', 'Raider', '2022-02-01', 'Intel Core i7-12700H', 17.3, 1920, 1080, 2.90, 16, 1024, NULL, '{"Titanium Blue"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c9/MSI_Gaming_Laptop_on_wood_floor.jpg/960px-MSI_Gaming_Laptop_on_wood_floor.jpg', 'Pictured: an earlier MSI gaming laptop, not this exact model. Photo: [Kurt Kaiser](https://commons.wikimedia.org/wiki/File:MSI_Gaming_Laptop_on_wood_floor.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('MSI Raider GE78 HX (13V, 2023)', 'Raider', '2023-02-14', 'Intel Core i9-13980HX', 17.0, 2560, 1600, 3.10, 32, 2048, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c9/MSI_Gaming_Laptop_on_wood_floor.jpg/960px-MSI_Gaming_Laptop_on_wood_floor.jpg', 'Pictured: an earlier MSI gaming laptop, not this exact model. Photo: [Kurt Kaiser](https://commons.wikimedia.org/wiki/File:MSI_Gaming_Laptop_on_wood_floor.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('MSI Raider GE68 HX (14V, 2024)', 'Raider', '2024-02-20', 'Intel Core i9-14900HX', 16.0, 2560, 1600, 2.70, 32, 1024, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c9/MSI_Gaming_Laptop_on_wood_floor.jpg/960px-MSI_Gaming_Laptop_on_wood_floor.jpg', 'Pictured: an earlier MSI gaming laptop, not this exact model. Photo: [Kurt Kaiser](https://commons.wikimedia.org/wiki/File:MSI_Gaming_Laptop_on_wood_floor.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('MSI Raider 18 HX AI (A2X, 2025)', 'Raider', '2025-03-04', 'Intel Core Ultra 9 275HX', 18.0, 3840, 2400, 3.60, 64, 2048, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c9/MSI_Gaming_Laptop_on_wood_floor.jpg/960px-MSI_Gaming_Laptop_on_wood_floor.jpg', 'Pictured: an earlier MSI gaming laptop, not this exact model. Photo: [Kurt Kaiser](https://commons.wikimedia.org/wiki/File:MSI_Gaming_Laptop_on_wood_floor.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('MSI Stealth GS77 (12U, 2022)', 'Stealth', '2022-02-01', 'Intel Core i7-12700H', 17.3, 1920, 1080, 2.90, 32, 1024, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Stealth 14 Studio (A13V, 2023)', 'Stealth', '2023-02-14', 'Intel Core i7-13620H', 14.0, 2560, 1600, 1.70, 16, 1024, NULL, '{"Star Blue","Pure White"}', '{"Backlit","UsbC","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Stealth 16 Studio (A13V, 2023)', 'Stealth', '2023-02-14', 'Intel Core i7-13700H', 16.0, 2560, 1600, 1.99, 16, 1024, NULL, '{"Star Blue","Pure White"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Stealth 16 AI Studio (A1V, 2024)', 'Stealth', '2024-02-20', 'Intel Core Ultra 7 155H', 16.0, 2560, 1600, 1.99, 32, 1024, NULL, '{"Star Blue"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Stealth 18 AI Studio (A1V, 2024)', 'Stealth', '2024-02-20', 'Intel Core Ultra 9 185H', 18.0, 3840, 2400, 2.80, 32, 2048, NULL, '{"Core Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Thin GF63 (12UC, 2022)', 'Katana', '2022-06-14', 'Intel Core i5-12450H', 15.6, 1920, 1080, 1.86, 8, 512, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Katana GF66 (12U, 2022)', 'Katana', '2022-02-01', 'Intel Core i7-12700H', 15.6, 1920, 1080, 2.25, 16, 512, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Cyborg 15 (A12V, 2023)', 'Katana', '2023-01-17', 'Intel Core i5-12450H', 15.6, 1920, 1080, 1.98, 8, 512, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Katana 15 (B13V, 2023)', 'Katana', '2023-02-14', 'Intel Core i7-13620H', 15.6, 1920, 1080, 2.25, 16, 1024, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Sword 16 HX (B14V, 2024)', 'Katana', '2024-02-20', 'Intel Core i7-14650HX', 16.0, 1920, 1200, 2.30, 16, 1024, NULL, '{"Cosmos Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Katana A15 AI (B8V, 2024)', 'Katana', '2024-05-14', 'AMD Ryzen 9 8945HS', 15.6, 2560, 1440, 2.30, 16, 1024, NULL, '{"Black"}', '{"Backlit","UsbC","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Prestige 14 Evo (A12M, 2022)', 'Prestige', '2022-03-15', 'Intel Core i7-1260P', 14.0, 1920, 1080, 1.29, 16, 512, NULL, '{"Stellar Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Prestige 16 Studio (A13V, 2023)', 'Prestige', '2023-03-14', 'Intel Core i7-13700H', 16.0, 2560, 1600, 1.90, 32, 1024, NULL, '{"Stellar Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Prestige 13 AI Evo (A1M, 2024)', 'Prestige', '2024-02-20', 'Intel Core Ultra 7 155H', 13.3, 2880, 1800, 0.99, 32, 1024, NULL, '{"Stellar Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Prestige 16 (2026)', 'Prestige', '2026-01-27', 'Intel Core Ultra 7 355', 16.0, 2560, 1600, 1.50, 32, 1024, NULL, '{"Stellar Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1400, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Prestige 16 Flip (2026)', 'Prestige', '2026-01-27', 'Intel Core Ultra X7 358H', 16.0, 2560, 1600, 1.60, 32, 1024, NULL, '{"Stellar Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen","Oled"}', 1630, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/2c/MSI_GS75_Stealth_on_the_table_20221224.jpg/960px-MSI_GS75_Stealth_on_the_table_20221224.jpg', 'Pictured: MSI GS75 Stealth (2019), not this exact model. Photo: [Solomon203](https://commons.wikimedia.org/wiki/File:MSI_GS75_Stealth_on_the_table_20221224.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Modern 14 (C12M, 2022)', 'Modern', '2022-03-15', 'Intel Core i5-1235U', 14.0, 1920, 1080, 1.40, 8, 512, NULL, '{"Classic Black"}', '{"Backlit","UsbC"}', 649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Modern 15 (B13M, 2023)', 'Modern', '2023-03-14', 'Intel Core i5-1335U', 15.6, 1920, 1080, 1.70, 8, 512, NULL, '{"Classic Black"}', '{"Backlit","UsbC"}', 649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Modern 14 H (D13M, 2023)', 'Modern', '2023-05-16', 'Intel Core i7-13620H', 14.0, 1920, 1200, 1.60, 16, 1024, NULL, '{"Classic Black"}', '{"Backlit","UsbC","Fingerprint"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('MSI Modern 15 H AI (C1M, 2024)', 'Modern', '2024-04-16', 'Intel Core Ultra 7 155H', 15.6, 1920, 1080, 1.90, 16, 1024, NULL, '{"Classic Black"}', '{"Backlit","UsbC","Fingerprint"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/2/25/MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png/960px-MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png', 'Pictured: MSI Thin GF63 (12UC, 2022), not this exact model. Photo: [PantheraLeo1359531](https://commons.wikimedia.org/wiki/File:MSI_Thin_GF63_12UC-667_HOF2149-HDR_RAW-Export.png) · CC BY 4.0 · Wikimedia Commons');  -- unverified

-- One tag per MSI line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:titan')::uuid, 'titan', 'MSI Titan'),
    (md5('tag:raider')::uuid, 'raider', 'MSI Raider'),
    (md5('tag:stealth')::uuid, 'stealth', 'MSI Stealth'),
    (md5('tag:katana')::uuid, 'katana', 'MSI Katana'),
    (md5('tag:prestige')::uuid, 'prestige', 'MSI Prestige'),
    (md5('tag:modern')::uuid, 'modern', 'MSI Modern')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE msi_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('msi-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(l.line) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM msi_laptops l;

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
FROM msi_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:MSI')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM msi_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM msi_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
