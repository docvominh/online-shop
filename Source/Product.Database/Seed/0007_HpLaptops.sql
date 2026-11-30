-- Local development only (run with --seed). Recent HP flagships, 2022-2026: about five each of Spectre, Envy,
-- Pavilion, Omen, EliteBook, ZBook and OmniBook. HP moved its consumer laptops to the OmniBook name in 2025, so Spectre,
-- Envy and Pavilion stop at 2024. Base configuration of each model at its US launch price. Rows marked unverified are
-- best estimates (the 2026 OmniBooks have only their announced price and month confirmed).
-- Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Few recent HP models have a free photo, so most
-- show the nearest model of the same line and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:HP')::uuid, 'HP', 'United States')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Intel Core i7-1255U', 'Intel', 'Core i7', 'X86_64', 10, 1.700),
    ('Intel Core i5-1235U', 'Intel', 'Core i5', 'X86_64', 10, 1.300),
    ('Intel Core i7-1365U', 'Intel', 'Core i7', 'X86_64', 10, 1.800),
    ('Intel Core i7-13700HX', 'Intel', 'Core i7', 'X86_64', 16, 2.100),
    ('Intel Core Ultra 9 275HX', 'Intel', 'Core Ultra 9', 'X86_64', 24, 2.700),
    ('AMD Ryzen 7 7730U', 'AMD', 'Ryzen 7', 'X86_64', 8, 2.000),
    ('AMD Ryzen 7 7735U', 'AMD', 'Ryzen 7', 'X86_64', 8, 2.700),
    ('AMD Ryzen 7 8840HS', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.300),
    ('AMD Ryzen AI 7 PRO 360', 'AMD', 'Ryzen AI 7', 'X86_64', 8, 2.000),
    ('AMD Ryzen AI 9 HX 375', 'AMD', 'Ryzen AI 9', 'X86_64', 12, 2.000),
    ('AMD Ryzen AI Max+ PRO 395', 'AMD', 'Ryzen AI Max', 'X86_64', 16, 3.000)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE hp_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO hp_laptops VALUES
    ('HP Spectre x360 13.5 (2022)', 'Spectre', '2022-03-01', 'Intel Core i7-1255U', 13.5, 1920, 1280, 1.36, 16, 512, NULL, '{"Nightfall Black","Natural Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 1249, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/Hp_Spectre_x360.jpg/960px-Hp_Spectre_x360.jpg', 'Pictured: an earlier HP Spectre x360, not this exact model. Photo: [Lokeish](https://commons.wikimedia.org/wiki/File:Hp_Spectre_x360.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Spectre x360 16 (2022)', 'Spectre', '2022-03-01', 'Intel Core i7-12700H', 16.0, 3072, 1920, 2.01, 16, 512, NULL, '{"Nightfall Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 1649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/Hp_Spectre_x360.jpg/960px-Hp_Spectre_x360.jpg', 'Pictured: an earlier HP Spectre x360, not this exact model. Photo: [Lokeish](https://commons.wikimedia.org/wiki/File:Hp_Spectre_x360.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Spectre x360 13.5 (2023)', 'Spectre', '2023-04-11', 'Intel Core i7-1355U', 13.5, 1920, 1280, 1.36, 16, 512, NULL, '{"Nightfall Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 1349, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/Hp_Spectre_x360.jpg/960px-Hp_Spectre_x360.jpg', 'Pictured: an earlier HP Spectre x360, not this exact model. Photo: [Lokeish](https://commons.wikimedia.org/wiki/File:Hp_Spectre_x360.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP Spectre x360 14 (2024)', 'Spectre', '2024-02-20', 'Intel Core Ultra 7 155H', 14.0, 2880, 1800, 1.44, 16, 512, NULL, '{"Nightfall Black","Slate Blue"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen","Oled","HighRefresh"}', 1449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/Hp_Spectre_x360.jpg/960px-Hp_Spectre_x360.jpg', 'Pictured: an earlier HP Spectre x360, not this exact model. Photo: [Lokeish](https://commons.wikimedia.org/wiki/File:Hp_Spectre_x360.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Spectre x360 16 (2024)', 'Spectre', '2024-02-20', 'Intel Core Ultra 7 155H', 16.0, 2880, 1800, 1.95, 16, 1024, NULL, '{"Nightfall Black"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen","Oled","HighRefresh"}', 1649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/5/57/Hp_Spectre_x360.jpg/960px-Hp_Spectre_x360.jpg', 'Pictured: an earlier HP Spectre x360, not this exact model. Photo: [Lokeish](https://commons.wikimedia.org/wiki/File:Hp_Spectre_x360.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Envy x360 13 (2022)', 'Envy', '2022-03-15', 'Intel Core i5-1230U', 13.3, 2880, 1800, 1.34, 8, 512, NULL, '{"Natural Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen","Oled"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3d/HP_ENVY_14_eb0001nx_Laptop.jpg/960px-HP_ENVY_14_eb0001nx_Laptop.jpg', 'Pictured: HP Envy 14 (2021), not this exact model. Photo: [Kskhh](https://commons.wikimedia.org/wiki/File:HP_ENVY_14_eb0001nx_Laptop.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Envy 16 (2022)', 'Envy', '2022-05-10', 'Intel Core i7-12700H', 16.0, 2560, 1600, 2.32, 16, 512, NULL, '{"Natural Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","HighRefresh"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3d/HP_ENVY_14_eb0001nx_Laptop.jpg/960px-HP_ENVY_14_eb0001nx_Laptop.jpg', 'Pictured: HP Envy 14 (2021), not this exact model. Photo: [Kskhh](https://commons.wikimedia.org/wiki/File:HP_ENVY_14_eb0001nx_Laptop.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Envy x360 15 (2023)', 'Envy', '2023-04-11', 'AMD Ryzen 7 7730U', 15.6, 1920, 1080, 1.74, 16, 512, NULL, '{"Natural Silver","Nightfall Black"}', '{"Backlit","UsbC","Fingerprint","Touchscreen"}', 849, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3d/HP_ENVY_14_eb0001nx_Laptop.jpg/960px-HP_ENVY_14_eb0001nx_Laptop.jpg', 'Pictured: HP Envy 14 (2021), not this exact model. Photo: [Kskhh](https://commons.wikimedia.org/wiki/File:HP_ENVY_14_eb0001nx_Laptop.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Envy x360 14 (2024)', 'Envy', '2024-02-20', 'AMD Ryzen 7 8840HS', 14.0, 1920, 1200, 1.39, 16, 512, NULL, '{"Meteor Silver","Atmospheric Blue"}', '{"Backlit","UsbC","Touchscreen"}', 949, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3d/HP_ENVY_14_eb0001nx_Laptop.jpg/960px-HP_ENVY_14_eb0001nx_Laptop.jpg', 'Pictured: HP Envy 14 (2021), not this exact model. Photo: [Kskhh](https://commons.wikimedia.org/wiki/File:HP_ENVY_14_eb0001nx_Laptop.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Envy x360 16 (2024)', 'Envy', '2024-02-20', 'Intel Core Ultra 5 125U', 16.0, 2880, 1800, 1.85, 16, 1024, NULL, '{"Meteor Silver"}', '{"Backlit","UsbC","Touchscreen","Oled","HighRefresh"}', 1099, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/3d/HP_ENVY_14_eb0001nx_Laptop.jpg/960px-HP_ENVY_14_eb0001nx_Laptop.jpg', 'Pictured: HP Envy 14 (2021), not this exact model. Photo: [Kskhh](https://commons.wikimedia.org/wiki/File:HP_ENVY_14_eb0001nx_Laptop.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP Pavilion 15 (2022)', 'Pavilion', '2022-03-15', 'Intel Core i5-1235U', 15.6, 1920, 1080, 1.75, 8, 512, NULL, '{"Natural Silver"}', '{"Backlit","UsbC","Fingerprint"}', 699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/34/HP_Pavilion_15_cs3095nr.jpg/960px-HP_Pavilion_15_cs3095nr.jpg', 'Pictured: HP Pavilion 15 (2020), not this exact model. Photo: [Dienthoaiquangcao62](https://commons.wikimedia.org/wiki/File:HP_Pavilion_15_cs3095nr.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Pavilion Plus 14 (2022)', 'Pavilion', '2022-05-03', 'Intel Core i5-12500H', 14.0, 2880, 1800, 1.40, 16, 512, NULL, '{"Natural Silver","Warm Gold"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/34/HP_Pavilion_15_cs3095nr.jpg/960px-HP_Pavilion_15_cs3095nr.jpg', 'Pictured: HP Pavilion 15 (2020), not this exact model. Photo: [Dienthoaiquangcao62](https://commons.wikimedia.org/wiki/File:HP_Pavilion_15_cs3095nr.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Pavilion Aero 13 (2023)', 'Pavilion', '2023-03-07', 'AMD Ryzen 7 7735U', 13.3, 1920, 1200, 0.99, 16, 512, NULL, '{"Natural Silver","Pale Rose Gold"}', '{"Backlit","UsbC","Fingerprint"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/34/HP_Pavilion_15_cs3095nr.jpg/960px-HP_Pavilion_15_cs3095nr.jpg', 'Pictured: HP Pavilion 15 (2020), not this exact model. Photo: [Dienthoaiquangcao62](https://commons.wikimedia.org/wiki/File:HP_Pavilion_15_cs3095nr.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Pavilion x360 14 (2023)', 'Pavilion', '2023-04-11', 'Intel Core i5-1335U', 14.0, 1920, 1080, 1.51, 8, 512, NULL, '{"Natural Silver","Space Blue"}', '{"Backlit","UsbC","Fingerprint","Touchscreen"}', 679, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/34/HP_Pavilion_15_cs3095nr.jpg/960px-HP_Pavilion_15_cs3095nr.jpg', 'Pictured: HP Pavilion 15 (2020), not this exact model. Photo: [Dienthoaiquangcao62](https://commons.wikimedia.org/wiki/File:HP_Pavilion_15_cs3095nr.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Pavilion Plus 16 (2023)', 'Pavilion', '2023-05-16', 'Intel Core i7-13700H', 16.0, 2560, 1600, 1.89, 16, 512, NULL, '{"Natural Silver"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/3/34/HP_Pavilion_15_cs3095nr.jpg/960px-HP_Pavilion_15_cs3095nr.jpg', 'Pictured: HP Pavilion 15 (2020), not this exact model. Photo: [Dienthoaiquangcao62](https://commons.wikimedia.org/wiki/File:HP_Pavilion_15_cs3095nr.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP Omen 16 (2022)', 'Omen', '2022-03-15', 'AMD Ryzen 7 6800H', 16.1, 1920, 1080, 2.32, 16, 512, NULL, '{"Shadow Black"}', '{"Backlit","UsbC","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/93/HP_Victus_laptop_2.jpg/960px-HP_Victus_laptop_2.jpg', 'Pictured: HP Victus 15 (HP gaming line), not this exact model. Photo: [OhanaUnitedTalk page](https://commons.wikimedia.org/wiki/File:HP_Victus_laptop_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Omen 17 (2023)', 'Omen', '2023-03-01', 'Intel Core i9-13900HX', 17.3, 2560, 1440, 2.78, 32, 1024, NULL, '{"Shadow Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/93/HP_Victus_laptop_2.jpg/960px-HP_Victus_laptop_2.jpg', 'Pictured: HP Victus 15 (HP gaming line), not this exact model. Photo: [OhanaUnitedTalk page](https://commons.wikimedia.org/wiki/File:HP_Victus_laptop_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Omen Transcend 16 (2023)', 'Omen', '2023-05-16', 'Intel Core i7-13700HX', 16.1, 2560, 1600, 2.12, 16, 1024, NULL, '{"Ceramic White"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/93/HP_Victus_laptop_2.jpg/960px-HP_Victus_laptop_2.jpg', 'Pictured: HP Victus 15 (HP gaming line), not this exact model. Photo: [OhanaUnitedTalk page](https://commons.wikimedia.org/wiki/File:HP_Victus_laptop_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP Omen Transcend 14 (2024)', 'Omen', '2024-02-20', 'Intel Core Ultra 7 155H', 14.0, 2880, 1800, 1.63, 16, 1024, NULL, '{"Ceramic White","Shadow Black"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/93/HP_Victus_laptop_2.jpg/960px-HP_Victus_laptop_2.jpg', 'Pictured: HP Victus 15 (HP gaming line), not this exact model. Photo: [OhanaUnitedTalk page](https://commons.wikimedia.org/wiki/File:HP_Victus_laptop_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP Omen Max 16 (2025)', 'Omen', '2025-04-01', 'Intel Core Ultra 9 275HX', 16.0, 2560, 1600, 2.68, 32, 1024, NULL, '{"Shadow Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/93/HP_Victus_laptop_2.jpg/960px-HP_Victus_laptop_2.jpg', 'Pictured: HP Victus 15 (HP gaming line), not this exact model. Photo: [OhanaUnitedTalk page](https://commons.wikimedia.org/wiki/File:HP_Victus_laptop_2.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP EliteBook 840 G9', 'EliteBook', '2022-03-01', 'Intel Core i5-1235U', 14.0, 1920, 1200, 1.36, 16, 256, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP EliteBook 840 G10', 'EliteBook', '2023-04-01', 'Intel Core i5-1335U', 14.0, 1920, 1200, 1.36, 16, 256, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP EliteBook 840 G11', 'EliteBook', '2024-04-02', 'Intel Core Ultra 5 125U', 14.0, 1920, 1200, 1.36, 16, 512, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP EliteBook Ultra G1q', 'EliteBook', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-78-100', 14.0, 2240, 1400, 1.34, 16, 512, NULL, '{"Atmosphere Blue"}', '{"Backlit","UsbC","Fingerprint"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('HP EliteBook X G1a', 'EliteBook', '2025-04-15', 'AMD Ryzen AI 7 PRO 360', 14.0, 1920, 1200, 1.19, 32, 512, NULL, '{"Glacier Silver"}', '{"Backlit","UsbC","Fingerprint"}', 1899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP EliteBook X G2i', 'EliteBook', '2026-02-17', 'Intel Core Ultra 7 355', 14.0, 1920, 1200, 1.20, 32, 512, NULL, '{"Glacier Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9a/HP_EliteBook_840_G8.png/960px-HP_EliteBook_840_G8.png', 'Pictured: HP EliteBook 840 G8, not this exact model. Photo: [Infinatious](https://commons.wikimedia.org/wiki/File:HP_EliteBook_840_G8.png) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('HP ZBook Firefly 14 G10', 'ZBook', '2023-04-11', 'Intel Core i7-1365U', 14.0, 1920, 1200, 1.44, 16, 512, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1849, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg/960px-HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg', 'Pictured: HP ZBook 15 G3, not this exact model. Photo: [ありわかだ．．．](https://commons.wikimedia.org/wiki/File:HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg) · CC BY-SA 2.0 · Wikimedia Commons'),  -- unverified
    ('HP ZBook Studio 16 G10', 'ZBook', '2023-04-11', 'Intel Core i7-13700H', 16.0, 1920, 1200, 1.73, 16, 512, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 2499, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg/960px-HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg', 'Pictured: HP ZBook 15 G3, not this exact model. Photo: [ありわかだ．．．](https://commons.wikimedia.org/wiki/File:HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg) · CC BY-SA 2.0 · Wikimedia Commons'),
    ('HP ZBook Firefly 14 G11', 'ZBook', '2024-04-02', 'Intel Core Ultra 5 125U', 14.0, 1920, 1200, 1.41, 16, 512, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1749, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg/960px-HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg', 'Pictured: HP ZBook 15 G3, not this exact model. Photo: [ありわかだ．．．](https://commons.wikimedia.org/wiki/File:HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg) · CC BY-SA 2.0 · Wikimedia Commons'),
    ('HP ZBook Power 16 G11', 'ZBook', '2024-04-02', 'Intel Core Ultra 7 155H', 16.0, 1920, 1200, 2.02, 16, 512, NULL, '{"Silver"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg/960px-HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg', 'Pictured: HP ZBook 15 G3, not this exact model. Photo: [ありわかだ．．．](https://commons.wikimedia.org/wiki/File:HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg) · CC BY-SA 2.0 · Wikimedia Commons'),
    ('HP ZBook Ultra G1a', 'ZBook', '2025-05-13', 'AMD Ryzen AI Max+ PRO 395', 14.0, 1920, 1200, 1.57, 64, 1024, NULL, '{"Silver"}', '{"Backlit","UsbC","Fingerprint"}', 2999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/6/64/HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg/960px-HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg', 'Pictured: HP ZBook 15 G3, not this exact model. Photo: [ありわかだ．．．](https://commons.wikimedia.org/wiki/File:HP_ZBook_15_G3_with_AKiTiO_Node_%2835030980124%29.jpg) · CC BY-SA 2.0 · Wikimedia Commons'),  -- unverified
    ('HP OmniBook X 14 (2024)', 'OmniBook', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-78-100', 14.0, 2240, 1400, 1.34, 16, 512, NULL, '{"Meteor Silver"}', '{"Backlit","UsbC","Touchscreen"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),
    ('HP OmniBook Ultra Flip 14 (2024)', 'OmniBook', '2024-09-03', 'Intel Core Ultra 7 256V', 14.0, 2880, 1800, 1.34, 16, 1024, NULL, '{"Eclipse Gray"}', '{"Backlit","Thunderbolt","UsbC","Touchscreen","Oled","HighRefresh"}', 1449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),
    ('HP OmniBook 5 14 (2024)', 'OmniBook', '2024-10-01', 'Qualcomm Snapdragon X Plus X1P-42-100', 14.0, 1920, 1200, 1.29, 16, 512, NULL, '{"Glacier Silver"}', '{"Backlit","UsbC","Oled"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),
    ('HP OmniBook Ultra 14 (2025)', 'OmniBook', '2025-01-21', 'AMD Ryzen AI 9 HX 375', 14.0, 2240, 1400, 1.59, 32, 1024, NULL, '{"Eclipse Gray"}', '{"Backlit","UsbC"}', 1449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),  -- unverified
    ('HP OmniBook Ultra 14 (2026)', 'OmniBook', '2026-01-20', 'Intel Core Ultra 7 355', 14.0, 2880, 1800, 1.30, 32, 1024, NULL, '{"Eclipse Gray"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 1549.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),  -- unverified
    ('HP OmniBook 5 (2026)', 'OmniBook', '2026-02-17', 'Qualcomm Snapdragon X Plus X1P-42-100', 14.0, 1920, 1200, 1.30, 16, 512, NULL, '{"Glacier Silver"}', '{"Backlit","UsbC","Oled"}', 849.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons'),  -- unverified
    ('HP OmniBook 3 (2026)', 'OmniBook', '2026-02-17', 'AMD Ryzen 5 7530U', 15.6, 1920, 1080, 1.59, 8, 256, NULL, '{"Natural Silver"}', '{}', 499.99, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/8/81/HP_OmniBook_X.jpg/960px-HP_OmniBook_X.jpg', 'Pictured: HP OmniBook X 14 (2024), not this exact model. Photo: [Booredatwork.com](https://commons.wikimedia.org/wiki/File:HP_OmniBook_X.jpg) · CC BY 3.0 · Wikimedia Commons');  -- unverified

-- One tag per HP line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:spectre')::uuid, 'spectre', 'HP Spectre'),
    (md5('tag:envy')::uuid, 'envy', 'HP Envy'),
    (md5('tag:pavilion')::uuid, 'pavilion', 'HP Pavilion'),
    (md5('tag:omen')::uuid, 'omen', 'HP Omen'),
    (md5('tag:elitebook')::uuid, 'elitebook', 'HP EliteBook'),
    (md5('tag:zbook')::uuid, 'zbook', 'HP ZBook'),
    (md5('tag:omnibook')::uuid, 'omnibook', 'HP OmniBook')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE hp_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('hp-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(l.line) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM hp_laptops l;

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
FROM hp_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:HP')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM hp_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM hp_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
