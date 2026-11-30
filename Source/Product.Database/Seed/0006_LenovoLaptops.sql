-- Local development only (run with --seed). Recent Lenovo flagships, 2022-2026: about five each of ThinkPad, Yoga,
-- Legion, IdeaPad and ThinkBook. Base configuration of each model at its US launch price. Rows marked unverified are best
-- estimates (the 2026 models have only their announced price and date confirmed).
-- Photos are Wikimedia Commons files under CC BY, CC BY-SA or CC0. Few recent Lenovo models have a free photo, so most
-- show the nearest model of the same line and the credit names it. No semicolons in comments: DbUp splits on them.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Lenovo')::uuid, 'Lenovo', 'China')
ON CONFLICT ("Name") DO NOTHING;

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Intel Core Ultra 5 226V', 'Intel', 'Core Ultra 5', 'X86_64', 8, 2.100),
    ('Intel Core i7-1360P', 'Intel', 'Core i7', 'X86_64', 12, 2.200),
    ('Intel Core i7-1355U', 'Intel', 'Core i7', 'X86_64', 10, 1.700),
    ('Intel Core i9-13900HX', 'Intel', 'Core i9', 'X86_64', 24, 2.200),
    ('Intel Core i9-14900HX', 'Intel', 'Core i9', 'X86_64', 24, 2.200),
    ('AMD Ryzen 7 PRO 7840U', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.300),
    ('AMD Ryzen 7 6800H', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.200),
    ('AMD Ryzen 7 7840HS', 'AMD', 'Ryzen 7', 'X86_64', 8, 3.800),
    ('AMD Ryzen 5 8645HS', 'AMD', 'Ryzen 5', 'X86_64', 6, 4.300),
    ('Qualcomm Snapdragon X Elite X1E-78-100', 'Qualcomm', 'Snapdragon X', 'Arm64', 12, 3.400),
    ('Qualcomm Snapdragon X Plus X1P-42-100', 'Qualcomm', 'Snapdragon X', 'Arm64', 8, 3.200)
) AS p(name, maker, family, arch, cores, ghz)
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE lenovo_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_gb int, storage_gb int, battery numeric, colors text[], features text[], price numeric, image text, credit text
) ON COMMIT DROP;

INSERT INTO lenovo_laptops VALUES
    ('Lenovo ThinkPad X1 Carbon Gen 10', 'ThinkPad', '2022-03-01', 'Intel Core i5-1240P', 14.0, 1920, 1200, 1.12, 16, 256, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1789, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo ThinkPad X1 Carbon Gen 11', 'ThinkPad', '2023-02-14', 'Intel Core i5-1335U', 14.0, 1920, 1200, 1.12, 16, 256, NULL, '{"Deep Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1659, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo ThinkPad X13 Gen 4', 'ThinkPad', '2023-03-14', 'Intel Core i5-1335U', 13.3, 1920, 1200, 1.08, 16, 256, NULL, '{"Deep Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1329, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ac/ThinkPad_T14.jpg/960px-ThinkPad_T14.jpg', 'Pictured: ThinkPad T14 (Gen 1), not this exact model. Photo: [Edvard10](https://commons.wikimedia.org/wiki/File:ThinkPad_T14.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkPad P16s Gen 2 AMD', 'ThinkPad', '2023-06-06', 'AMD Ryzen 7 PRO 7840U', 16.0, 1920, 1200, 1.77, 16, 512, NULL, '{"Villi Black"}', '{"Backlit","UsbC","Fingerprint"}', 1459, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo ThinkPad X1 Carbon Gen 12', 'ThinkPad', '2024-03-05', 'Intel Core Ultra 5 125U', 14.0, 1920, 1200, 1.09, 16, 256, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1849, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo ThinkPad T14 Gen 5', 'ThinkPad', '2024-04-02', 'Intel Core Ultra 5 125U', 14.0, 1920, 1200, 1.32, 16, 256, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1219, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ac/ThinkPad_T14.jpg/960px-ThinkPad_T14.jpg', 'Pictured: ThinkPad T14 (Gen 1), not this exact model. Photo: [Edvard10](https://commons.wikimedia.org/wiki/File:ThinkPad_T14.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkPad P1 Gen 7', 'ThinkPad', '2024-05-07', 'Intel Core Ultra 7 155H', 16.0, 1920, 1200, 1.82, 16, 512, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 2519, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo ThinkPad T14s Gen 6 Snapdragon', 'ThinkPad', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-78-100', 14.0, 1920, 1200, 1.24, 16, 256, NULL, '{"Black"}', '{"Backlit","UsbC","Fingerprint"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ac/ThinkPad_T14.jpg/960px-ThinkPad_T14.jpg', 'Pictured: ThinkPad T14 (Gen 1), not this exact model. Photo: [Edvard10](https://commons.wikimedia.org/wiki/File:ThinkPad_T14.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkPad X1 Carbon Gen 13 Aura Edition', 'ThinkPad', '2024-10-15', 'Intel Core Ultra 5 226V', 14.0, 1920, 1200, 0.99, 16, 512, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Lenovo ThinkPad X1 Carbon Gen 14 Aura Edition', 'ThinkPad', '2026-03-10', 'Intel Core Ultra 7 355', 14.0, 1920, 1200, 1.00, 16, 512, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Lenovo ThinkPad X1 2-in-1 Gen 11 Aura Edition', 'ThinkPad', '2026-03-10', 'Intel Core Ultra 7 355', 14.0, 1920, 1200, 1.30, 16, 512, NULL, '{"Black"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen"}', 2149, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ae/Lenovo_ThinkPad_T14_Gen_2_AMD.jpg/960px-Lenovo_ThinkPad_T14_Gen_2_AMD.jpg', 'Pictured: ThinkPad T14 Gen 2 AMD, not this exact model. Photo: [ThinhproVN](https://commons.wikimedia.org/wiki/File:Lenovo_ThinkPad_T14_Gen_2_AMD.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Lenovo ThinkPad X9 15p Aura Edition', 'ThinkPad', '2026-03-10', 'Intel Core Ultra 7 355', 15.3, 2880, 1800, 1.60, 16, 512, NULL, '{"Graphite"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ac/ThinkPad_T14.jpg/960px-ThinkPad_T14.jpg', 'Pictured: ThinkPad T14 (Gen 1), not this exact model. Photo: [Edvard10](https://commons.wikimedia.org/wiki/File:ThinkPad_T14.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Lenovo Yoga 9i 2-in-1 Gen 8', 'Yoga', '2023-03-07', 'Intel Core i7-1360P', 14.0, 2880, 1800, 1.40, 16, 512, NULL, '{"Storm Grey","Oatmeal"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen","Oled"}', 1399, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/4/47/Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg/960px-Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg', 'Pictured: Lenovo Yoga 530, not this exact model. Photo: [VulcanSphere](https://commons.wikimedia.org/wiki/File:Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped,_perspective_corrected%29.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Lenovo Yoga Book 9i Gen 8', 'Yoga', '2023-06-01', 'Intel Core i7-1355U', 13.3, 2880, 1800, 1.38, 16, 512, NULL, '{"Tidal Teal"}', '{"Thunderbolt","UsbC","Touchscreen","Oled"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/4/47/Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg/960px-Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg', 'Pictured: Lenovo Yoga 530, not this exact model. Photo: [VulcanSphere](https://commons.wikimedia.org/wiki/File:Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped,_perspective_corrected%29.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Lenovo Yoga Pro 9i Gen 9', 'Yoga', '2024-04-02', 'Intel Core Ultra 7 155H', 16.0, 3200, 2000, 2.24, 32, 1024, NULL, '{"Luna Grey"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 1749, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/4/47/Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg/960px-Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg', 'Pictured: Lenovo Yoga 530, not this exact model. Photo: [VulcanSphere](https://commons.wikimedia.org/wiki/File:Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped,_perspective_corrected%29.jpg) · CC BY 4.0 · Wikimedia Commons'),
    ('Lenovo Yoga Slim 7x', 'Yoga', '2024-06-18', 'Qualcomm Snapdragon X Elite X1E-78-100', 14.5, 2944, 1840, 1.28, 16, 512, NULL, '{"Cosmic Blue"}', '{"Backlit","UsbC","Oled","HighRefresh"}', 1199, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/c/ce/Yoga_Slim_7x.jpg/960px-Yoga_Slim_7x.jpg', 'Photo: [Fumikas Sagisavas](https://commons.wikimedia.org/wiki/File:Yoga_Slim_7x.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo Yoga Slim 7i Ultra Aura Edition', 'Yoga', '2026-05-12', 'Intel Core Ultra 7 355', 14.0, 2880, 1800, 1.10, 16, 512, NULL, '{"Luna Grey"}', '{"Backlit","Thunderbolt","UsbC","Oled"}', 1500, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/4/47/Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg/960px-Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped%2C_perspective_corrected%29.jpg', 'Pictured: Lenovo Yoga 530, not this exact model. Photo: [VulcanSphere](https://commons.wikimedia.org/wiki/File:Lenovo_Yoga_530_Opening_English_Wikipedia_%28cropped,_perspective_corrected%29.jpg) · CC BY 4.0 · Wikimedia Commons'),  -- unverified
    ('Lenovo Legion 5 Pro Gen 7', 'Legion', '2022-05-03', 'AMD Ryzen 7 6800H', 16.0, 2560, 1600, 2.49, 16, 512, NULL, '{"Storm Grey"}', '{"Backlit","UsbC","HighRefresh"}', 1529, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7d/Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg/960px-Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg', 'Pictured: Lenovo Legion Y7000P, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo Legion Pro 7i Gen 8', 'Legion', '2023-03-14', 'Intel Core i9-13900HX', 16.0, 2560, 1600, 2.80, 32, 1024, NULL, '{"Onyx Grey"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 2449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7d/Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg/960px-Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg', 'Pictured: Lenovo Legion Y7000P, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo Legion Slim 5 Gen 8', 'Legion', '2023-05-16', 'AMD Ryzen 7 7840HS', 16.0, 2560, 1600, 2.40, 16, 512, NULL, '{"Misty Grey"}', '{"Backlit","UsbC","HighRefresh"}', 1279, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7d/Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg/960px-Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg', 'Pictured: Lenovo Legion Y7000P, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo Legion 9i Gen 9', 'Legion', '2024-01-08', 'Intel Core i9-14900HX', 16.0, 3200, 2000, 2.56, 32, 2048, NULL, '{"Carbon Black"}', '{"Backlit","Thunderbolt","UsbC","HighRefresh"}', 3999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7d/Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg/960px-Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg', 'Pictured: Lenovo Legion Y7000P, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Lenovo Legion Pro 5 Gen 9', 'Legion', '2024-03-05', 'Intel Core i7-14650HX', 16.0, 2560, 1600, 2.50, 16, 1024, NULL, '{"Onyx Grey"}', '{"Backlit","UsbC","HighRefresh"}', 1599, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7d/Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg/960px-Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg', 'Pictured: Lenovo Legion Y7000P, not this exact model. Photo: [HuangWending18072009](https://commons.wikimedia.org/wiki/File:Lenovo_Legion_Y7000P_Eclipse_Gray_Laptop.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo IdeaPad Slim 3i Gen 8', 'IdeaPad', '2023-05-09', 'Intel Core i3-1215U', 15.6, 1920, 1080, 1.62, 8, 256, NULL, '{"Arctic Grey"}', '{}', 449, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Lenovo_Ideapad_3_20240401_121836.jpg/960px-Lenovo_Ideapad_3_20240401_121836.jpg', 'Pictured: Lenovo IdeaPad 3, not this exact model. Photo: [Nasenber3](https://commons.wikimedia.org/wiki/File:Lenovo_Ideapad_3_20240401_121836.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo IdeaPad Flex 5i Gen 8', 'IdeaPad', '2023-04-11', 'Intel Core i5-1335U', 14.0, 1920, 1200, 1.55, 8, 512, NULL, '{"Arctic Grey"}', '{"Backlit","UsbC","Fingerprint","Touchscreen"}', 699, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Lenovo_Ideapad_3_20240401_121836.jpg/960px-Lenovo_Ideapad_3_20240401_121836.jpg', 'Pictured: Lenovo IdeaPad 3, not this exact model. Photo: [Nasenber3](https://commons.wikimedia.org/wiki/File:Lenovo_Ideapad_3_20240401_121836.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo IdeaPad Slim 5 Gen 9', 'IdeaPad', '2024-03-05', 'AMD Ryzen 5 8645HS', 14.0, 1920, 1200, 1.46, 16, 512, NULL, '{"Cloud Grey"}', '{"Backlit","UsbC","Fingerprint","Oled"}', 749, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Lenovo_Ideapad_3_20240401_121836.jpg/960px-Lenovo_Ideapad_3_20240401_121836.jpg', 'Pictured: Lenovo IdeaPad 3, not this exact model. Photo: [Nasenber3](https://commons.wikimedia.org/wiki/File:Lenovo_Ideapad_3_20240401_121836.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo IdeaPad Pro 5i Gen 9', 'IdeaPad', '2024-04-02', 'Intel Core Ultra 5 125H', 14.0, 2880, 1800, 1.46, 16, 512, NULL, '{"Arctic Grey"}', '{"Backlit","Thunderbolt","UsbC","Oled","HighRefresh"}', 999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Lenovo_Ideapad_3_20240401_121836.jpg/960px-Lenovo_Ideapad_3_20240401_121836.jpg', 'Pictured: Lenovo IdeaPad 3, not this exact model. Photo: [Nasenber3](https://commons.wikimedia.org/wiki/File:Lenovo_Ideapad_3_20240401_121836.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),
    ('Lenovo IdeaPad 5x 2-in-1', 'IdeaPad', '2024-09-03', 'Qualcomm Snapdragon X Plus X1P-42-100', 14.0, 1920, 1200, 1.49, 16, 512, NULL, '{"Luna Grey"}', '{"Backlit","UsbC","Touchscreen","Oled"}', 799, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/7/7b/Lenovo_Ideapad_3_20240401_121836.jpg/960px-Lenovo_Ideapad_3_20240401_121836.jpg', 'Pictured: Lenovo IdeaPad 3, not this exact model. Photo: [Nasenber3](https://commons.wikimedia.org/wiki/File:Lenovo_Ideapad_3_20240401_121836.jpg) · CC BY-SA 4.0 · Wikimedia Commons'),  -- unverified
    ('Lenovo ThinkBook 14 G6', 'ThinkBook', '2023-08-01', 'AMD Ryzen 5 7530U', 14.0, 1920, 1200, 1.38, 8, 256, NULL, '{"Arctic Grey"}', '{"UsbC","Fingerprint"}', 649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9e/ThinkBook_14s_-_1.jpg/960px-ThinkBook_14s_-_1.jpg', 'Pictured: Lenovo ThinkBook 14s, not this exact model. Photo: [Mx. Granger](https://commons.wikimedia.org/wiki/File:ThinkBook_14s_-_1.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkBook Plus Gen 4', 'ThinkBook', '2023-04-11', 'Intel Core i7-1355U', 13.3, 2880, 1800, 1.24, 16, 512, NULL, '{"Storm Grey"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Oled"}', 1999, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9e/ThinkBook_14s_-_1.jpg/960px-ThinkBook_14s_-_1.jpg', 'Pictured: Lenovo ThinkBook 14s, not this exact model. Photo: [Mx. Granger](https://commons.wikimedia.org/wiki/File:ThinkBook_14s_-_1.jpg) · CC0 · Wikimedia Commons'),  -- unverified
    ('Lenovo ThinkBook 13x Gen 4', 'ThinkBook', '2024-04-02', 'Intel Core Ultra 5 125H', 13.5, 2880, 1920, 1.17, 16, 512, NULL, '{"Luna Grey"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 1349, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9e/ThinkBook_14s_-_1.jpg/960px-ThinkBook_14s_-_1.jpg', 'Pictured: Lenovo ThinkBook 14s, not this exact model. Photo: [Mx. Granger](https://commons.wikimedia.org/wiki/File:ThinkBook_14s_-_1.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkBook 16 G7', 'ThinkBook', '2024-06-04', 'Intel Core Ultra 5 125U', 16.0, 1920, 1200, 1.70, 16, 512, NULL, '{"Arctic Grey"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint"}', 899, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9e/ThinkBook_14s_-_1.jpg/960px-ThinkBook_14s_-_1.jpg', 'Pictured: Lenovo ThinkBook 14s, not this exact model. Photo: [Mx. Granger](https://commons.wikimedia.org/wiki/File:ThinkBook_14s_-_1.jpg) · CC0 · Wikimedia Commons'),
    ('Lenovo ThinkBook Plus Gen 7 Auto Twist', 'ThinkBook', '2026-06-09', 'Intel Core Ultra 7 355', 14.0, 2880, 1800, 1.60, 32, 1024, NULL, '{"Luna Grey"}', '{"Backlit","Thunderbolt","UsbC","Fingerprint","Touchscreen","Oled"}', 1649, 'https://thumb.wikimedia.org/wikipedia/commons/thumb/9/9e/ThinkBook_14s_-_1.jpg/960px-ThinkBook_14s_-_1.jpg', 'Pictured: Lenovo ThinkBook 14s, not this exact model. Photo: [Mx. Granger](https://commons.wikimedia.org/wiki/File:ThinkBook_14s_-_1.jpg) · CC0 · Wikimedia Commons');  -- unverified

-- One tag per Lenovo line (each a category page), next to the shared laptop tag.
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:thinkpad')::uuid, 'thinkpad', 'Lenovo ThinkPad'),
    (md5('tag:yoga')::uuid, 'yoga', 'Lenovo Yoga'),
    (md5('tag:legion')::uuid, 'legion', 'Lenovo Legion'),
    (md5('tag:ideapad')::uuid, 'ideapad', 'Lenovo IdeaPad'),
    (md5('tag:thinkbook')::uuid, 'thinkbook', 'Lenovo ThinkBook')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE lenovo_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       md5('lenovo-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       lower(l.line) AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32), ('TouchBar', 64),
                     ('ProMotion', 128), ('Touchscreen', 256), ('Oled', 512), ('Fingerprint', 1024), ('HighRefresh', 2048)) AS b(name, bit)
            ON b.name = f.name) AS feature_bits
FROM lenovo_laptops l;

INSERT INTO "Products" ("Id", "FriendlyUrl", "Name", "ShortDescription", "ProductImage", "ImageCredit", "Description", "ProductSize",
                        "Price", "PriceDiscounted", "PricePartner", "Published", "PublishedBy", "PublishedOn", "CreatedBy", "CreatedOn")
SELECT r.id,
       r.url,
       r.model,
       -- e.g. Intel Core Ultra 5 125U · 14.0-inch · 16 GB · 256 GB SSD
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
FROM lenovo_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Lenovo')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_gb * 1024, r.storage_gb * 1024, 'Ssd', r.battery, r.colors, r.feature_bits
FROM lenovo_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM lenovo_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
