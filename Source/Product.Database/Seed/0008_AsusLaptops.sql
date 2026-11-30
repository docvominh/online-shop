-- Local development only (run with --seed). Recent Asus flagships, 2022-2025: about five each of Zenbook, Vivobook,
-- ROG (Zephyrus, Strix, Flow), TUF Gaming, ProArt and ExpertBook. Base configuration of each model at its US launch price.
-- Asus announced its 2026 models at CES 2026 without prices, so they are left out. Rows marked unverified are estimates.
-- Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Few recent Asus models have a free photo, so most
-- show the nearest model of the same line and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Asus')::uuid, 'Asus', 'Taiwan')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('AMD Ryzen 7 6800U', 'AMD', 'Ryzen 7', 'X86_64', 8, 2.700),
    ('AMD Ryzen 9 6900HS', 'AMD', 'Ryzen 9', 'X86_64', 8, 3.300),
    ('AMD Ryzen 7 7735HS', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.200),
    ('AMD Ryzen 9 8945HS', 'AMD', 'Ryzen 9', 'X86_64', 8, 4.000),
    ('AMD Ryzen AI 9 HX 370', 'AMD', 'Ryzen AI 9', 'X86_64', 12, 2.000),
    ('AMD Ryzen AI Max 390', 'AMD', 'Ryzen AI Max', 'X86_64', 12, 3.200),
    ('Intel Core i7-13650HX', 'Intel', 'Core i7', 'X86_64', 14, 2.600),
    ('Intel Core i9-13980HX', 'Intel', 'Core i9', 'X86_64', 24, 2.200),
    ('Intel Core Ultra 7 258V', 'Intel', 'Core Ultra 7', 'X86_64', 8, 2.200),
    ('Intel Core Ultra 7 255H', 'Intel', 'Core Ultra 7', 'X86_64', 16, 2.000)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE asus_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO asus_laptops VALUES
    ('Asus Zenbook 14 OLED (UX3402, 2022)', 'Zenbook', '2022-03-15', 'Intel Core i5-1240P', 14.0, 2880, 1800, 1.39, 8, 512, NULL, '{"Ponder Blue","Aqua Celadon"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus Zenbook S 13 OLED (UM5302, 2022)', 'Zenbook', '2022-06-14', 'AMD Ryzen 7 6800U', 13.3, 2880, 1800, 1.10, 16, 512, NULL, '{"Ponder Blue"}', '{"Backlit","UsbC","Oled"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus Zenbook 14 OLED (UX3405, 2024)', 'Zenbook', '2024-01-08', 'Intel Core Ultra 5 125H', 14.0, 1920, 1200, 1.20, 16, 512, NULL, '{"Ponder Blue","Foggy Silver"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus Zenbook Duo (UX8406, 2024)', 'Zenbook', '2024-03-05', 'Intel Core Ultra 7 155H', 14.0, 1920, 1200, 1.65, 16, 1024, NULL, '{"Inkwell Gray"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen","Oled"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a8/ASUS_ZenBook_Duo_UX481FL.jpg/960px-ASUS_ZenBook_Duo_UX481FL.jpg', 'Pictured: Asus ZenBook Duo (UX481, 2019), not this exact model. Photo: [KKPCW](https://commons.wikimedia.org/wiki/File:ASUS_ZenBook_Duo_UX481FL.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Asus Zenbook S 16 (UM5606, 2024)', 'Zenbook', '2024-07-16', 'AMD Ryzen AI 9 HX 370', 16.0, 2880, 1800, 1.50, 32, 1024, NULL, '{"Zumaia Gray"}', '{"Backlit","UsbC","Touchscreen","Oled","HighRefresh"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Asus Zenbook S 14 (UX5406, 2024)', 'Zenbook', '2024-09-03', 'Intel Core Ultra 7 258V', 14.0, 2880, 1800, 1.20, 32, 1024, NULL, '{"Zumaia Gray","Scandinavian White"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus Zenbook A14 (UX3407, 2025)', 'Zenbook', '2025-03-04', 'Qualcomm Snapdragon X Elite X1E-78-100', 14.0, 1920, 1200, 0.98, 16, 512, NULL, '{"Iceland Gray"}', '{"Backlit","UsbC","Oled"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Asus Vivobook 15 (X1502, 2022)', 'Vivobook', '2022-04-12', 'Intel Core i5-1240P', 15.6, 1920, 1080, 1.70, 8, 512, NULL, '{"Quiet Blue"}', '{"UsbC","Fingerprint"}', 599, 'https://upload.wikimedia.org/wikipedia/commons/0/05/Vivobook_S16.jpg', 'Pictured: Asus Vivobook S 16 (2025), not this exact model. Photo: [Tech Savvy User](https://commons.wikimedia.org/wiki/File:Vivobook_S16.jpg) · CC0 · Wikimedia Commons'),
    ('Asus Vivobook Pro 15 OLED (K6502, 2022)', 'Vivobook', '2022-05-10', 'Intel Core i7-12700H', 15.6, 2880, 1620, 1.80, 16, 512, NULL, '{"Quiet Blue"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 1099, 'https://upload.wikimedia.org/wikipedia/commons/0/05/Vivobook_S16.jpg', 'Pictured: Asus Vivobook S 16 (2025), not this exact model. Photo: [Tech Savvy User](https://commons.wikimedia.org/wiki/File:Vivobook_S16.jpg) · CC0 · Wikimedia Commons'),
    ('Asus Vivobook S 15 OLED (K5504, 2023)', 'Vivobook', '2023-04-11', 'Intel Core i7-13700H', 15.6, 2880, 1620, 1.60, 16, 512, NULL, '{"Midnight Black"}', '{"Backlit","UsbC","Fingerprint","Oled","HighRefresh"}', 899, 'https://upload.wikimedia.org/wikipedia/commons/0/05/Vivobook_S16.jpg', 'Pictured: Asus Vivobook S 16 (2025), not this exact model. Photo: [Tech Savvy User](https://commons.wikimedia.org/wiki/File:Vivobook_S16.jpg) · CC0 · Wikimedia Commons'),
    ('Asus Vivobook S 15 (S5507, 2024)', 'Vivobook', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-78-100', 15.6, 2880, 1620, 1.42, 16, 1024, NULL, '{"Cool Silver"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 1299, 'https://upload.wikimedia.org/wikipedia/commons/0/05/Vivobook_S16.jpg', 'Pictured: Asus Vivobook S 16 (2025), not this exact model. Photo: [Tech Savvy User](https://commons.wikimedia.org/wiki/File:Vivobook_S16.jpg) · CC0 · Wikimedia Commons'),
    ('Asus Vivobook S 16 (S5606CA, 2025)', 'Vivobook', '2025-04-15', 'Intel Core Ultra 7 255H', 16.0, 1920, 1200, 1.50, 16, 1024, NULL, '{"Mist Blue"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 999, 'https://upload.wikimedia.org/wikipedia/commons/0/05/Vivobook_S16.jpg', 'Photo: [Tech Savvy User](https://commons.wikimedia.org/wiki/File:Vivobook_S16.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Asus ROG Flow Z13 (GZ301, 2022)', 'Rog', '2022-02-15', 'Intel Core i7-12700H', 13.4, 1920, 1200, 1.18, 16, 512, NULL, '{"Off Black"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c8/Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg/960px-Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg', 'Pictured: a ROG Flow laptop, not this exact model. Photo: [RuinDig/Yuki Uchida](https://commons.wikimedia.org/wiki/File:Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ROG Zephyrus G14 (GA402, 2022)', 'Rog', '2022-03-01', 'AMD Ryzen 9 6900HS', 14.0, 1920, 1200, 1.72, 16, 512, NULL, '{"Moonlight White","Eclipse Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c6/ASUS_ROG_Zephyrus_2026-08-15_G14.jpg/960px-ASUS_ROG_Zephyrus_2026-08-15_G14.jpg', 'Pictured: ROG Zephyrus G14 (GA403), not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_ROG_Zephyrus_2026-08-15_G14.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ROG Strix G16 (G614, 2023)', 'Rog', '2023-02-14', 'Intel Core i7-13650HX', 16.0, 1920, 1200, 2.50, 16, 512, NULL, '{"Eclipse Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9f/ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg/960px-ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg', 'Pictured: ROG Strix G15 (2021), not this exact model. Photo: [D-Kuru](https://commons.wikimedia.org/wiki/File:ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Asus ROG Strix Scar 18 (G834, 2023)', 'Rog', '2023-02-14', 'Intel Core i9-13980HX', 18.0, 2560, 1600, 3.10, 32, 1024, NULL, '{"Off Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9f/ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg/960px-ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg', 'Pictured: ROG Strix G15 (2021), not this exact model. Photo: [D-Kuru](https://commons.wikimedia.org/wiki/File:ASUS_ROG_Strix_G15_%28G513QY-HQ012T%29-front_oblique_PNr%C2%B00884.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Asus ROG Zephyrus G14 (GA403, 2024)', 'Rog', '2024-02-20', 'AMD Ryzen 9 8945HS', 14.0, 2880, 1800, 1.50, 16, 1024, NULL, '{"Eclipse Gray","Platinum White"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c6/ASUS_ROG_Zephyrus_2026-08-15_G14.jpg/960px-ASUS_ROG_Zephyrus_2026-08-15_G14.jpg', 'Pictured: ROG Zephyrus G14 (GA403), not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_ROG_Zephyrus_2026-08-15_G14.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ROG Zephyrus G16 (GU605, 2024)', 'Rog', '2024-02-20', 'Intel Core Ultra 7 155H', 16.0, 2560, 1600, 1.85, 16, 1024, NULL, '{"Eclipse Gray","Platinum White"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c6/ASUS_ROG_Zephyrus_2026-08-15_G14.jpg/960px-ASUS_ROG_Zephyrus_2026-08-15_G14.jpg', 'Pictured: ROG Zephyrus G14 (GA403), not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_ROG_Zephyrus_2026-08-15_G14.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ROG Flow Z13 (GZ302, 2025)', 'Rog', '2025-02-25', 'AMD Ryzen AI Max 390', 13.4, 2560, 1600, 1.20, 32, 1024, NULL, '{"Off Black"}', '{"Backlit","UsbC","Touchscreen","HighRefresh"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c8/Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg/960px-Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg', 'Pictured: a ROG Flow laptop, not this exact model. Photo: [RuinDig/Yuki Uchida](https://commons.wikimedia.org/wiki/File:Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Asus TUF Gaming F15 (FX507, 2022)', 'Tuf', '2022-02-08', 'Intel Core i7-12700H', 15.6, 1920, 1080, 2.20, 16, 512, NULL, '{"Mecha Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/ASUS_TUF_Gaming_5_Pro_Laptop.jpg/960px-ASUS_TUF_Gaming_5_Pro_Laptop.jpg', 'Pictured: Asus TUF Gaming 5 Pro, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:ASUS_TUF_Gaming_5_Pro_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Asus TUF Gaming A15 (FA507, 2023)', 'Tuf', '2023-02-14', 'AMD Ryzen 7 7735HS', 15.6, 1920, 1080, 2.20, 16, 512, NULL, '{"Mecha Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/ASUS_TUF_Gaming_5_Pro_Laptop.jpg/960px-ASUS_TUF_Gaming_5_Pro_Laptop.jpg', 'Pictured: Asus TUF Gaming 5 Pro, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:ASUS_TUF_Gaming_5_Pro_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Asus TUF Gaming F17 (FX707, 2023)', 'Tuf', '2023-03-07', 'Intel Core i7-13620H', 17.3, 1920, 1080, 2.60, 16, 1024, NULL, '{"Mecha Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/ASUS_TUF_Gaming_5_Pro_Laptop.jpg/960px-ASUS_TUF_Gaming_5_Pro_Laptop.jpg', 'Pictured: Asus TUF Gaming 5 Pro, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:ASUS_TUF_Gaming_5_Pro_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Asus TUF Gaming A16 (FA607, 2024)', 'Tuf', '2024-05-14', 'AMD Ryzen 7 7840HS', 16.0, 1920, 1200, 2.20, 16, 512, NULL, '{"Jaeger Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/ASUS_TUF_Gaming_5_Pro_Laptop.jpg/960px-ASUS_TUF_Gaming_5_Pro_Laptop.jpg', 'Pictured: Asus TUF Gaming 5 Pro, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:ASUS_TUF_Gaming_5_Pro_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Asus TUF Gaming A14 (FA401, 2024)', 'Tuf', '2024-06-18', 'AMD Ryzen AI 9 HX 370', 14.0, 2560, 1600, 1.46, 16, 512, NULL, '{"Jaeger Gray"}', '{"Backlit","UsbC","HighRefresh"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/ASUS_TUF_Gaming_5_Pro_Laptop.jpg/960px-ASUS_TUF_Gaming_5_Pro_Laptop.jpg', 'Pictured: Asus TUF Gaming 5 Pro, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:ASUS_TUF_Gaming_5_Pro_Laptop.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Asus ProArt Studiobook 16 OLED (H7600, 2022)', 'ProArt', '2022-01-18', 'Intel Core i7-12700H', 16.0, 3840, 2400, 2.40, 32, 1024, NULL, '{"Star Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 2299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Asus ProArt Studiobook Pro 16 OLED (W7604, 2023)', 'ProArt', '2023-05-16', 'Intel Core i9-13980HX', 16.0, 3200, 2000, 2.40, 32, 1024, NULL, '{"Mineral Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen","Oled"}', 3299, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Asus ProArt P16 (H7606, 2024)', 'ProArt', '2024-07-16', 'AMD Ryzen AI 9 HX 370', 16.0, 3840, 2400, 1.85, 32, 1024, NULL, '{"Nano Black"}', '{"Backlit","UsbC","Touchscreen","Oled"}', 2499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/70/ASUS_2026-08-15_products_01.jpg/960px-ASUS_2026-08-15_products_01.jpg', 'Pictured: an Asus Zenbook S, not this exact model. Photo: [P1898](https://commons.wikimedia.org/wiki/File:ASUS_2026-08-15_products_01.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ProArt PX13 (HN7306, 2024)', 'ProArt', '2024-07-16', 'AMD Ryzen AI 9 HX 370', 13.3, 2880, 1800, 1.38, 32, 1024, NULL, '{"Nano Black"}', '{"Backlit","UsbC","Touchscreen","Oled"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/c8/Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg/960px-Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg', 'Pictured: a ROG Flow laptop, not this exact model. Photo: [RuinDig/Yuki Uchida](https://commons.wikimedia.org/wiki/File:Tokyo-Game-Show-2024-Day4---2024-09-29_232.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Asus ExpertBook B1 (B1502, 2023)', 'ExpertBook', '2023-01-17', 'Intel Core i5-1235U', 15.6, 1920, 1080, 1.73, 8, 256, NULL, '{"Star Black"}', '{"UsbC","Fingerprint"}', 599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d3/Asus_Vivobook_15.jpg/960px-Asus_Vivobook_15.jpg', 'Pictured: Asus Vivobook 15, not this exact model. Photo: [LeopardWin](https://commons.wikimedia.org/wiki/File:Asus_Vivobook_15.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Asus ExpertBook B9 OLED (B9403, 2023)', 'ExpertBook', '2023-03-14', 'Intel Core i7-1355U', 14.0, 2880, 1800, 0.99, 16, 1024, NULL, '{"Star Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d3/Asus_Vivobook_15.jpg/960px-Asus_Vivobook_15.jpg', 'Pictured: Asus Vivobook 15, not this exact model. Photo: [LeopardWin](https://commons.wikimedia.org/wiki/File:Asus_Vivobook_15.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Asus ExpertBook B5 (B5404, 2024)', 'ExpertBook', '2024-05-14', 'Intel Core Ultra 5 125U', 14.0, 1920, 1200, 1.30, 16, 512, NULL, '{"Star Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d3/Asus_Vivobook_15.jpg/960px-Asus_Vivobook_15.jpg', 'Pictured: Asus Vivobook 15, not this exact model. Photo: [LeopardWin](https://commons.wikimedia.org/wiki/File:Asus_Vivobook_15.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Asus ExpertBook P5 (P5405, 2024)', 'ExpertBook', '2024-10-15', 'Intel Core Ultra 5 226V', 14.0, 2560, 1600, 1.27, 16, 512, NULL, '{"Misty Gray"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/d/d3/Asus_Vivobook_15.jpg/960px-Asus_Vivobook_15.jpg', 'Pictured: Asus Vivobook 15, not this exact model. Photo: [LeopardWin](https://commons.wikimedia.org/wiki/File:Asus_Vivobook_15.jpg) · CC0 · Wikimedia Commons');  -- unverified

-- One tag per Asus line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:zenbook')::uuid, 'zenbook', 'Asus Zenbook'),
    (md5('tag:vivobook')::uuid, 'vivobook', 'Asus Vivobook'),
    (md5('tag:rog')::uuid, 'rog', 'Asus ROG'),
    (md5('tag:tuf')::uuid, 'tuf', 'Asus TUF Gaming'),
    (md5('tag:proart')::uuid, 'proart', 'Asus ProArt'),
    (md5('tag:expertbook')::uuid, 'expertbook', 'Asus ExpertBook')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE asus_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('asus-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(l.line) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM asus_laptops l;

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
FROM asus_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Asus')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM asus_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM asus_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
