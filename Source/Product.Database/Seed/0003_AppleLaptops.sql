-- Local development only (run with --seed). Apple's laptops from the 1989 Macintosh Portable to 2026: one product per
-- model in its base configuration, priced at its US launch price, for exercising the laptop finder's queries.
-- Not in Order/Inventory: these show as out of stock and can't be checked out.
-- Specs are from public records as best known; the 2026 models (marked "unverified") use announced figures where known
-- and the previous generation's otherwise. DiscontinuedDate is approximated as the next model's release in the same
-- line and screen size.

INSERT INTO "Manufacturers" ("Id", "Name", "Country") VALUES
    (md5('manufacturer:Apple')::uuid, 'Apple', 'United States'),
    (md5('manufacturer:Motorola')::uuid, 'Motorola', 'United States'),
    (md5('manufacturer:IBM')::uuid, 'IBM', 'United States'),
    (md5('manufacturer:Intel')::uuid, 'Intel', 'United States');

INSERT INTO "Processors" ("Id", "ManufacturerId", "Name", "Family", "Architecture", "CpuCores", "ClockGhz")
SELECT md5('processor:' || p.name)::uuid, md5('manufacturer:' || p.maker)::uuid, p.name, p.family, p.arch, p.cores, p.ghz
FROM (VALUES
    ('Motorola 68000 16 MHz', 'Motorola', '68000', 'M68k', 1, 0.016),
    ('Motorola 68030 16 MHz', 'Motorola', '68030', 'M68k', 1, 0.016),
    ('Motorola 68030 25 MHz', 'Motorola', '68030', 'M68k', 1, 0.025),
    ('Motorola 68030 33 MHz', 'Motorola', '68030', 'M68k', 1, 0.033),
    ('Motorola 68LC040 25 MHz', 'Motorola', '68040', 'M68k', 1, 0.025),
    ('Motorola 68LC040 33 MHz', 'Motorola', '68040', 'M68k', 1, 0.033),
    ('PowerPC 603e 100 MHz', 'Motorola', '603e', 'PowerPC', 1, 0.100),
    ('PowerPC 603e 117 MHz', 'Motorola', '603e', 'PowerPC', 1, 0.117),
    ('PowerPC 603e 180 MHz', 'Motorola', '603e', 'PowerPC', 1, 0.180),
    ('PowerPC G3 233 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.233),
    ('PowerPC G3 250 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.250),
    ('PowerPC G3 300 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.300),
    ('PowerPC G3 333 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.333),
    ('PowerPC G3 366 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.366),
    ('PowerPC G3 400 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.400),
    ('PowerPC G3 500 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.500),
    ('PowerPC G3 600 MHz', 'IBM', 'G3', 'PowerPC', 1, 0.600),
    ('PowerPC G4 400 MHz', 'Motorola', 'G4', 'PowerPC', 1, 0.400),
    ('PowerPC G4 800 MHz', 'Motorola', 'G4', 'PowerPC', 1, 0.800),
    ('PowerPC G4 867 MHz', 'Motorola', 'G4', 'PowerPC', 1, 0.867),
    ('PowerPC G4 1.0 GHz', 'Motorola', 'G4', 'PowerPC', 1, 1.000),
    ('PowerPC G4 1.33 GHz', 'Motorola', 'G4', 'PowerPC', 1, 1.330),
    ('PowerPC G4 1.42 GHz', 'Motorola', 'G4', 'PowerPC', 1, 1.420),
    ('PowerPC G4 1.5 GHz', 'Motorola', 'G4', 'PowerPC', 1, 1.500),
    ('PowerPC G4 1.67 GHz', 'Motorola', 'G4', 'PowerPC', 1, 1.670),
    ('Intel Core Duo T2400', 'Intel', 'Core Duo', 'X86', 2, 1.830),
    ('Intel Core Duo T2600', 'Intel', 'Core Duo', 'X86', 2, 2.160),
    ('Intel Core 2 Duo T5600', 'Intel', 'Core 2 Duo', 'X86_64', 2, 1.830),
    ('Intel Core 2 Duo T7300', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.000),
    ('Intel Core 2 Duo T7400', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.160),
    ('Intel Core 2 Duo T7500', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.200),
    ('Intel Core 2 Duo P7500', 'Intel', 'Core 2 Duo', 'X86_64', 2, 1.600),
    ('Intel Core 2 Duo T8100', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.100),
    ('Intel Core 2 Duo T8300', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.400),
    ('Intel Core 2 Duo P7350', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.000),
    ('Intel Core 2 Duo P8600', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.400),
    ('Intel Core 2 Duo SL9300', 'Intel', 'Core 2 Duo', 'X86_64', 2, 1.600),
    ('Intel Core 2 Duo SL9400', 'Intel', 'Core 2 Duo', 'X86_64', 2, 1.860),
    ('Intel Core 2 Duo SU9400', 'Intel', 'Core 2 Duo', 'X86_64', 2, 1.400),
    ('Intel Core 2 Duo T9550', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.660),
    ('Intel Core 2 Duo P7550', 'Intel', 'Core 2 Duo', 'X86_64', 2, 2.260),
    ('Intel Core i5-520M', 'Intel', 'Core i5', 'X86_64', 2, 2.400),
    ('Intel Core i5-2415M', 'Intel', 'Core i5', 'X86_64', 2, 2.300),
    ('Intel Core i5-2467M', 'Intel', 'Core i5', 'X86_64', 2, 1.600),
    ('Intel Core i5-2557M', 'Intel', 'Core i5', 'X86_64', 2, 1.700),
    ('Intel Core i7-2635QM', 'Intel', 'Core i7', 'X86_64', 4, 2.000),
    ('Intel Core i7-2720QM', 'Intel', 'Core i7', 'X86_64', 4, 2.200),
    ('Intel Core i5-3210M', 'Intel', 'Core i5', 'X86_64', 2, 2.500),
    ('Intel Core i5-3317U', 'Intel', 'Core i5', 'X86_64', 2, 1.700),
    ('Intel Core i5-3427U', 'Intel', 'Core i5', 'X86_64', 2, 1.800),
    ('Intel Core i7-3615QM', 'Intel', 'Core i7', 'X86_64', 4, 2.300),
    ('Intel Core i5-4250U', 'Intel', 'Core i5', 'X86_64', 2, 1.300),
    ('Intel Core i5-4258U', 'Intel', 'Core i5', 'X86_64', 2, 2.400),
    ('Intel Core i5-4260U', 'Intel', 'Core i5', 'X86_64', 2, 1.400),
    ('Intel Core i7-4750HQ', 'Intel', 'Core i7', 'X86_64', 4, 2.000),
    ('Intel Core i7-4770HQ', 'Intel', 'Core i7', 'X86_64', 4, 2.200),
    ('Intel Core i5-5250U', 'Intel', 'Core i5', 'X86_64', 2, 1.600),
    ('Intel Core i5-5257U', 'Intel', 'Core i5', 'X86_64', 2, 2.700),
    ('Intel Core i5-5350U', 'Intel', 'Core i5', 'X86_64', 2, 1.800),
    ('Intel Core M-5Y31', 'Intel', 'Core M', 'X86_64', 2, 1.100),
    ('Intel Core m3-6Y30', 'Intel', 'Core m3', 'X86_64', 2, 1.100),
    ('Intel Core m3-7Y32', 'Intel', 'Core m3', 'X86_64', 2, 1.200),
    ('Intel Core i5-6360U', 'Intel', 'Core i5', 'X86_64', 2, 2.000),
    ('Intel Core i5-6267U', 'Intel', 'Core i5', 'X86_64', 2, 2.900),
    ('Intel Core i7-6700HQ', 'Intel', 'Core i7', 'X86_64', 4, 2.600),
    ('Intel Core i5-7360U', 'Intel', 'Core i5', 'X86_64', 2, 2.300),
    ('Intel Core i5-7267U', 'Intel', 'Core i5', 'X86_64', 2, 3.100),
    ('Intel Core i7-7700HQ', 'Intel', 'Core i7', 'X86_64', 4, 2.800),
    ('Intel Core i5-8259U', 'Intel', 'Core i5', 'X86_64', 4, 2.300),
    ('Intel Core i7-8750H', 'Intel', 'Core i7', 'X86_64', 6, 2.200),
    ('Intel Core i5-8210Y', 'Intel', 'Core i5', 'X86_64', 2, 1.600),
    ('Intel Core i5-8257U', 'Intel', 'Core i5', 'X86_64', 4, 1.400),
    ('Intel Core i7-9750H', 'Intel', 'Core i7', 'X86_64', 6, 2.600),
    ('Intel Core i3-1000NG4', 'Intel', 'Core i3', 'X86_64', 2, 1.100),
    ('Intel Core i5-1038NG7', 'Intel', 'Core i5', 'X86_64', 4, 2.000),
    ('Apple M1 (8-core)', 'Apple', 'M1', 'Arm64', 8, 3.200),
    ('Apple M1 Pro (8-core)', 'Apple', 'M1', 'Arm64', 8, 3.200),
    ('Apple M1 Pro (10-core)', 'Apple', 'M1', 'Arm64', 10, 3.200),
    ('Apple M2 (8-core)', 'Apple', 'M2', 'Arm64', 8, 3.500),
    ('Apple M2 Pro (10-core)', 'Apple', 'M2', 'Arm64', 10, 3.500),
    ('Apple M2 Pro (12-core)', 'Apple', 'M2', 'Arm64', 12, 3.500),
    ('Apple M3 (8-core)', 'Apple', 'M3', 'Arm64', 8, 4.050),
    ('Apple M3 Pro (11-core)', 'Apple', 'M3', 'Arm64', 11, 4.050),
    ('Apple M3 Pro (12-core)', 'Apple', 'M3', 'Arm64', 12, 4.050),
    ('Apple M4 (10-core)', 'Apple', 'M4', 'Arm64', 10, 4.400),
    ('Apple M4 Pro (12-core)', 'Apple', 'M4', 'Arm64', 12, 4.500),
    ('Apple M4 Pro (14-core)', 'Apple', 'M4', 'Arm64', 14, 4.500),
    ('Apple M5 (10-core)', 'Apple', 'M5', 'Arm64', 10, 4.600),
    ('Apple M5 Pro', 'Apple', 'M5', 'Arm64', 15, 4.600),        -- unverified core count and clock
    ('Apple A18 Pro (6-core)', 'Apple', 'A18', 'Arm64', 6, 4.040)
) AS p(name, maker, family, arch, cores, ghz);

-- RAM is in KB here so the 1 MB Macintosh Portable and a 24 GB MacBook Pro are both whole numbers; storage is in MB.
-- Features: Backlit, Retina, MagSafe, Thunderbolt, UsbC, TouchId, TouchBar, ProMotion (LaptopFeatures flags).
CREATE TEMP TABLE apple_laptops (
    model text, line text, released date, processor text, screen numeric, width int, height int, kg numeric,
    ram_kb int, storage_mb int, storage text, battery numeric, colors text[], features text[], price numeric
) ON COMMIT DROP;

INSERT INTO apple_laptops VALUES
    ('Macintosh Portable', 'MacintoshPortable', '1989-09-20', 'Motorola 68000 16 MHz', 9.8, 640, 400, 7.20, 1024, 40, 'Hdd', NULL, '{Beige}', '{}', 6500),
    ('PowerBook 100', 'PowerBook', '1991-10-21', 'Motorola 68000 16 MHz', 9.0, 640, 400, 2.30, 2048, 20, 'Hdd', NULL, '{Gray}', '{}', 2300),
    ('PowerBook 140', 'PowerBook', '1991-10-21', 'Motorola 68030 16 MHz', 10.0, 640, 400, 3.10, 2048, 20, 'Hdd', NULL, '{Gray}', '{}', 2900),
    ('PowerBook 170', 'PowerBook', '1991-10-21', 'Motorola 68030 25 MHz', 10.0, 640, 400, 3.10, 4096, 40, 'Hdd', NULL, '{Gray}', '{}', 4600),
    ('PowerBook 145', 'PowerBook', '1992-08-03', 'Motorola 68030 25 MHz', 10.0, 640, 400, 3.10, 4096, 40, 'Hdd', NULL, '{Gray}', '{}', 2150),
    ('PowerBook 160', 'PowerBook', '1992-10-19', 'Motorola 68030 25 MHz', 10.0, 640, 400, 3.10, 4096, 40, 'Hdd', NULL, '{Gray}', '{}', 2600),
    ('PowerBook 180', 'PowerBook', '1992-10-19', 'Motorola 68030 33 MHz', 10.0, 640, 400, 3.10, 4096, 80, 'Hdd', NULL, '{Gray}', '{}', 4100),
    ('PowerBook Duo 210', 'PowerBookDuo', '1992-10-19', 'Motorola 68030 25 MHz', 9.1, 640, 400, 1.90, 4096, 80, 'Hdd', NULL, '{Gray}', '{}', 2250),
    ('PowerBook Duo 230', 'PowerBookDuo', '1992-10-19', 'Motorola 68030 33 MHz', 9.1, 640, 400, 1.90, 4096, 120, 'Hdd', NULL, '{Gray}', '{}', 2610),
    ('PowerBook 165c', 'PowerBook', '1993-02-10', 'Motorola 68030 33 MHz', 8.9, 640, 400, 3.10, 4096, 80, 'Hdd', NULL, '{Gray}', '{}', 3400),
    ('PowerBook 180c', 'PowerBook', '1993-06-07', 'Motorola 68030 33 MHz', 8.4, 640, 480, 3.10, 4096, 80, 'Hdd', NULL, '{Gray}', '{}', 4000),
    ('PowerBook 520', 'PowerBook', '1994-05-16', 'Motorola 68LC040 25 MHz', 9.5, 640, 480, 2.90, 4096, 160, 'Hdd', NULL, '{Gray}', '{}', 2270),
    ('PowerBook 540c', 'PowerBook', '1994-05-16', 'Motorola 68LC040 33 MHz', 9.5, 640, 480, 3.20, 4096, 240, 'Hdd', NULL, '{Gray}', '{}', 3800),
    ('PowerBook Duo 280', 'PowerBookDuo', '1994-05-16', 'Motorola 68LC040 33 MHz', 9.1, 640, 480, 1.90, 4096, 240, 'Hdd', NULL, '{Gray}', '{}', 2500),
    ('PowerBook 5300', 'PowerBook', '1995-08-25', 'PowerPC 603e 100 MHz', 9.5, 640, 480, 2.70, 8192, 500, 'Hdd', NULL, '{Gray}', '{}', 2300),
    ('PowerBook Duo 2300c', 'PowerBookDuo', '1995-08-25', 'PowerPC 603e 100 MHz', 10.4, 640, 480, 2.00, 20480, 750, 'Hdd', NULL, '{Gray}', '{}', 3500),
    ('PowerBook 1400', 'PowerBook', '1996-10-01', 'PowerPC 603e 117 MHz', 11.3, 800, 600, 3.00, 12288, 750, 'Hdd', NULL, '{Gray}', '{}', 2500),
    ('PowerBook 3400c', 'PowerBook', '1997-02-17', 'PowerPC 603e 180 MHz', 12.1, 800, 600, 3.20, 16384, 1300, 'Hdd', NULL, '{Gray}', '{}', 4500),
    ('PowerBook 2400c', 'PowerBook', '1997-05-01', 'PowerPC 603e 180 MHz', 10.4, 800, 600, 2.00, 16384, 1300, 'Hdd', NULL, '{Gray}', '{}', 3500),
    ('PowerBook G3', 'PowerBook', '1997-11-10', 'PowerPC G3 250 MHz', 12.1, 800, 600, 3.60, 32768, 5120, 'Hdd', NULL, '{Black}', '{}', 5700),
    ('PowerBook G3 Series (Wallstreet)', 'PowerBook', '1998-05-06', 'PowerPC G3 233 MHz', 13.3, 1024, 768, 3.50, 32768, 2048, 'Hdd', NULL, '{Black}', '{}', 2300),
    ('PowerBook G3 (Bronze Keyboard)', 'PowerBook', '1999-05-10', 'PowerPC G3 333 MHz', 14.1, 1024, 768, 2.70, 65536, 4096, 'Hdd', NULL, '{Black}', '{}', 2500),
    ('iBook (Original)', 'IBook', '1999-07-21', 'PowerPC G3 300 MHz', 12.1, 800, 600, 3.00, 32768, 3200, 'Hdd', 6, '{Tangerine,Blueberry}', '{}', 1599),
    ('PowerBook G3 (FireWire)', 'PowerBook', '2000-02-16', 'PowerPC G3 400 MHz', 14.1, 1024, 768, 2.70, 65536, 6144, 'Hdd', 5, '{Black}', '{}', 2500),
    ('iBook (FireWire)', 'IBook', '2000-09-13', 'PowerPC G3 366 MHz', 12.1, 800, 600, 3.00, 65536, 10240, 'Hdd', 6, '{Indigo,Graphite,"Key Lime"}', '{}', 1499),
    ('PowerBook G4 (Titanium)', 'PowerBook', '2001-01-09', 'PowerPC G4 400 MHz', 15.2, 1152, 768, 2.40, 131072, 10240, 'Hdd', 5, '{Titanium}', '{}', 2599),
    ('iBook (Dual USB)', 'IBook', '2001-05-01', 'PowerPC G3 500 MHz', 12.1, 1024, 768, 2.20, 65536, 10240, 'Hdd', 5, '{White}', '{}', 1299),
    ('iBook (14.1 LCD)', 'IBook', '2002-01-07', 'PowerPC G3 600 MHz', 14.1, 1024, 768, 2.70, 131072, 20480, 'Hdd', 5, '{White}', '{}', 1799),
    ('PowerBook G4 (Titanium DVI)', 'PowerBook', '2002-11-06', 'PowerPC G4 867 MHz', 15.2, 1280, 854, 2.40, 262144, 40960, 'Hdd', 5, '{Titanium}', '{}', 2299),
    ('PowerBook G4 (12-inch)', 'PowerBook', '2003-01-07', 'PowerPC G4 867 MHz', 12.1, 1024, 768, 2.10, 262144, 40960, 'Hdd', 5, '{Aluminum}', '{}', 1799),
    ('PowerBook G4 (17-inch)', 'PowerBook', '2003-01-07', 'PowerPC G4 1.0 GHz', 17.0, 1440, 900, 3.10, 524288, 61440, 'Hdd', 4.5, '{Aluminum}', '{Backlit}', 3299),
    ('PowerBook G4 (15-inch FW800)', 'PowerBook', '2003-09-16', 'PowerPC G4 1.0 GHz', 15.2, 1280, 854, 2.50, 524288, 61440, 'Hdd', 4.5, '{Aluminum}', '{Backlit}', 2599),
    ('iBook G4', 'IBook', '2003-10-22', 'PowerPC G4 800 MHz', 12.1, 1024, 768, 2.20, 262144, 30720, 'Hdd', 5, '{White}', '{}', 1099),
    ('PowerBook G4 (12-inch, 1.5 GHz)', 'PowerBook', '2005-01-31', 'PowerPC G4 1.5 GHz', 12.1, 1024, 768, 2.10, 524288, 61440, 'Hdd', 5, '{Aluminum}', '{}', 1499),
    ('iBook G4 (12-inch, Mid 2005)', 'IBook', '2005-07-26', 'PowerPC G4 1.33 GHz', 12.1, 1024, 768, 2.20, 524288, 40960, 'Hdd', 6, '{White}', '{}', 999),
    ('iBook G4 (14-inch, Mid 2005)', 'IBook', '2005-07-26', 'PowerPC G4 1.42 GHz', 14.1, 1024, 768, 2.70, 524288, 61440, 'Hdd', 6, '{White}', '{}', 1299),
    ('PowerBook G4 (15-inch, Double-Layer SD)', 'PowerBook', '2005-10-19', 'PowerPC G4 1.67 GHz', 15.2, 1440, 960, 2.50, 524288, 81920, 'Hdd', 5.5, '{Aluminum}', '{Backlit}', 1999),
    ('PowerBook G4 (17-inch, Double-Layer SD)', 'PowerBook', '2005-10-19', 'PowerPC G4 1.67 GHz', 17.0, 1680, 1050, 3.10, 524288, 122880, 'Hdd', 5.5, '{Aluminum}', '{Backlit}', 2499),
    ('MacBook Pro (15-inch, Early 2006)', 'MacBookPro', '2006-02-14', 'Intel Core Duo T2400', 15.4, 1440, 900, 2.54, 524288, 81920, 'Hdd', 4.5, '{Silver}', '{Backlit,MagSafe}', 1999),
    ('MacBook Pro (17-inch, Early 2006)', 'MacBookPro', '2006-04-24', 'Intel Core Duo T2600', 17.0, 1680, 1050, 3.10, 1048576, 122880, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 2799),
    ('MacBook (13-inch, Early 2006)', 'MacBook', '2006-05-16', 'Intel Core Duo T2400', 13.3, 1280, 800, 2.36, 524288, 61440, 'Hdd', 6, '{White,Black}', '{MagSafe}', 1099),
    ('MacBook Pro (15-inch, Late 2006)', 'MacBookPro', '2006-10-24', 'Intel Core 2 Duo T7400', 15.4, 1440, 900, 2.54, 1048576, 122880, 'Hdd', 4.5, '{Silver}', '{Backlit,MagSafe}', 1999),
    ('MacBook (13-inch, Late 2006)', 'MacBook', '2006-11-08', 'Intel Core 2 Duo T5600', 13.3, 1280, 800, 2.36, 524288, 61440, 'Hdd', 6, '{White,Black}', '{MagSafe}', 1099),
    ('MacBook Pro (15-inch, Mid 2007)', 'MacBookPro', '2007-06-05', 'Intel Core 2 Duo T7500', 15.4, 1440, 900, 2.45, 2097152, 122880, 'Hdd', 6, '{Silver}', '{Backlit,MagSafe}', 1999),
    ('MacBook (13-inch, Late 2007)', 'MacBook', '2007-11-01', 'Intel Core 2 Duo T7300', 13.3, 1280, 800, 2.27, 1048576, 81920, 'Hdd', 6, '{White,Black}', '{MagSafe}', 1099),
    ('MacBook Air (Original)', 'MacBookAir', '2008-01-29', 'Intel Core 2 Duo P7500', 13.3, 1280, 800, 1.36, 2097152, 81920, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 1799),
    ('MacBook Pro (15-inch, Early 2008)', 'MacBookPro', '2008-02-26', 'Intel Core 2 Duo T8300', 15.4, 1440, 900, 2.45, 2097152, 204800, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 1999),
    ('MacBook (13-inch, Early 2008)', 'MacBook', '2008-02-26', 'Intel Core 2 Duo T8100', 13.3, 1280, 800, 2.27, 1048576, 122880, 'Hdd', 5, '{White,Black}', '{MagSafe}', 1099),
    ('MacBook (13-inch, Aluminum, Late 2008)', 'MacBook', '2008-10-14', 'Intel Core 2 Duo P7350', 13.3, 1280, 800, 2.04, 2097152, 163840, 'Hdd', 5, '{Silver}', '{MagSafe}', 1299),
    ('MacBook Pro (15-inch, Late 2008)', 'MacBookPro', '2008-10-14', 'Intel Core 2 Duo P8600', 15.4, 1440, 900, 2.49, 2097152, 256000, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 1999),
    ('MacBook Air (Late 2008)', 'MacBookAir', '2008-10-14', 'Intel Core 2 Duo SL9300', 13.3, 1280, 800, 1.36, 2097152, 122880, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 1799),
    ('MacBook Pro (17-inch, Early 2009)', 'MacBookPro', '2009-01-06', 'Intel Core 2 Duo T9550', 17.0, 1920, 1200, 2.99, 4194304, 327680, 'Hdd', 8, '{Silver}', '{Backlit,MagSafe}', 2799),
    ('MacBook Pro (13-inch, Mid 2009)', 'MacBookPro', '2009-06-08', 'Intel Core 2 Duo P7550', 13.3, 1280, 800, 2.04, 2097152, 163840, 'Hdd', 7, '{Silver}', '{Backlit,MagSafe}', 1199),
    ('MacBook Air (Mid 2009)', 'MacBookAir', '2009-06-08', 'Intel Core 2 Duo SL9400', 13.3, 1280, 800, 1.36, 2097152, 122880, 'Hdd', 5, '{Silver}', '{Backlit,MagSafe}', 1499),
    ('MacBook (13-inch, Late 2009)', 'MacBook', '2009-10-20', 'Intel Core 2 Duo P7550', 13.3, 1280, 800, 2.13, 2097152, 256000, 'Hdd', 7, '{White}', '{MagSafe}', 999),
    ('MacBook Pro (15-inch, Mid 2010)', 'MacBookPro', '2010-04-13', 'Intel Core i5-520M', 15.4, 1440, 900, 2.54, 4194304, 327680, 'Hdd', 8, '{Silver}', '{Backlit,MagSafe}', 1799),
    ('MacBook Pro (13-inch, Mid 2010)', 'MacBookPro', '2010-04-13', 'Intel Core 2 Duo P8600', 13.3, 1280, 800, 2.04, 4194304, 256000, 'Hdd', 10, '{Silver}', '{Backlit,MagSafe}', 1199),
    ('MacBook (13-inch, Mid 2010)', 'MacBook', '2010-05-18', 'Intel Core 2 Duo P8600', 13.3, 1280, 800, 2.13, 2097152, 256000, 'Hdd', 10, '{White}', '{MagSafe}', 999),
    ('MacBook Air (11-inch, Late 2010)', 'MacBookAir', '2010-10-20', 'Intel Core 2 Duo SU9400', 11.6, 1366, 768, 1.06, 2097152, 65536, 'Ssd', 5, '{Silver}', '{MagSafe}', 999),
    ('MacBook Air (13-inch, Late 2010)', 'MacBookAir', '2010-10-20', 'Intel Core 2 Duo SL9400', 13.3, 1440, 900, 1.32, 2097152, 131072, 'Ssd', 7, '{Silver}', '{MagSafe}', 1299),
    ('MacBook Pro (13-inch, Early 2011)', 'MacBookPro', '2011-02-24', 'Intel Core i5-2415M', 13.3, 1280, 800, 2.04, 4194304, 327680, 'Hdd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1199),
    ('MacBook Pro (15-inch, Early 2011)', 'MacBookPro', '2011-02-24', 'Intel Core i7-2635QM', 15.4, 1440, 900, 2.54, 4194304, 512000, 'Hdd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1799),
    ('MacBook Pro (17-inch, Early 2011)', 'MacBookPro', '2011-02-24', 'Intel Core i7-2720QM', 17.0, 1920, 1200, 2.99, 4194304, 768000, 'Hdd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 2499),
    ('MacBook Air (11-inch, Mid 2011)', 'MacBookAir', '2011-07-20', 'Intel Core i5-2467M', 11.6, 1366, 768, 1.08, 2097152, 65536, 'Ssd', 5, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Air (13-inch, Mid 2011)', 'MacBookAir', '2011-07-20', 'Intel Core i5-2557M', 13.3, 1440, 900, 1.35, 4194304, 131072, 'Ssd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1299),
    ('MacBook Pro (13-inch, Mid 2012)', 'MacBookPro', '2012-06-11', 'Intel Core i5-3210M', 13.3, 1280, 800, 2.06, 4194304, 512000, 'Hdd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1199),
    ('MacBook Pro (Retina, 15-inch, Mid 2012)', 'MacBookPro', '2012-06-11', 'Intel Core i7-3615QM', 15.4, 2880, 1800, 2.02, 8388608, 262144, 'Ssd', 7, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 2199),
    ('MacBook Air (11-inch, Mid 2012)', 'MacBookAir', '2012-06-11', 'Intel Core i5-3317U', 11.6, 1366, 768, 1.08, 4194304, 65536, 'Ssd', 5, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Air (13-inch, Mid 2012)', 'MacBookAir', '2012-06-11', 'Intel Core i5-3427U', 13.3, 1440, 900, 1.35, 4194304, 131072, 'Ssd', 7, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1199),
    ('MacBook Pro (Retina, 13-inch, Late 2012)', 'MacBookPro', '2012-10-23', 'Intel Core i5-3210M', 13.3, 2560, 1600, 1.62, 8388608, 131072, 'Ssd', 7, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1699),
    ('MacBook Air (11-inch, Mid 2013)', 'MacBookAir', '2013-06-10', 'Intel Core i5-4250U', 11.6, 1366, 768, 1.08, 4194304, 131072, 'Ssd', 9, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Air (13-inch, Mid 2013)', 'MacBookAir', '2013-06-10', 'Intel Core i5-4250U', 13.3, 1440, 900, 1.35, 4194304, 131072, 'Ssd', 12, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 1099),
    ('MacBook Pro (Retina, 13-inch, Late 2013)', 'MacBookPro', '2013-10-22', 'Intel Core i5-4258U', 13.3, 2560, 1600, 1.57, 4194304, 131072, 'Ssd', 9, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1299),
    ('MacBook Pro (Retina, 15-inch, Late 2013)', 'MacBookPro', '2013-10-22', 'Intel Core i7-4750HQ', 15.4, 2880, 1800, 2.02, 8388608, 262144, 'Ssd', 8, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1999),
    ('MacBook Air (13-inch, Early 2014)', 'MacBookAir', '2014-04-29', 'Intel Core i5-4260U', 13.3, 1440, 900, 1.35, 4194304, 131072, 'Ssd', 12, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Pro (Retina, 15-inch, Mid 2014)', 'MacBookPro', '2014-07-29', 'Intel Core i7-4770HQ', 15.4, 2880, 1800, 2.02, 16777216, 262144, 'Ssd', 8, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1999),
    ('MacBook Air (13-inch, Early 2015)', 'MacBookAir', '2015-03-09', 'Intel Core i5-5250U', 13.3, 1440, 900, 1.35, 4194304, 131072, 'Ssd', 12, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Pro (Retina, 13-inch, Early 2015)', 'MacBookPro', '2015-03-09', 'Intel Core i5-5257U', 13.3, 2560, 1600, 1.58, 8388608, 131072, 'Ssd', 10, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1299),
    ('MacBook (Retina, 12-inch, Early 2015)', 'MacBook', '2015-04-10', 'Intel Core M-5Y31', 12.0, 2304, 1440, 0.92, 8388608, 262144, 'Ssd', 9, '{Silver,"Space Gray",Gold}', '{Backlit,Retina,UsbC}', 1299),
    ('MacBook Pro (Retina, 15-inch, Mid 2015)', 'MacBookPro', '2015-05-19', 'Intel Core i7-4770HQ', 15.4, 2880, 1800, 2.04, 16777216, 262144, 'Ssd', 9, '{Silver}', '{Backlit,Retina,MagSafe,Thunderbolt}', 1999),
    ('MacBook (Retina, 12-inch, Early 2016)', 'MacBook', '2016-04-19', 'Intel Core m3-6Y30', 12.0, 2304, 1440, 0.92, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray",Gold,"Rose Gold"}', '{Backlit,Retina,UsbC}', 1299),
    ('MacBook Pro (13-inch, 2016, Two Thunderbolt 3 ports)', 'MacBookPro', '2016-10-27', 'Intel Core i5-6360U', 13.3, 2560, 1600, 1.37, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC}', 1499),
    ('MacBook Pro (13-inch, 2016, Four Thunderbolt 3 ports)', 'MacBookPro', '2016-11-15', 'Intel Core i5-6267U', 13.3, 2560, 1600, 1.37, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1799),
    ('MacBook Pro (15-inch, 2016)', 'MacBookPro', '2016-11-15', 'Intel Core i7-6700HQ', 15.4, 2880, 1800, 1.83, 16777216, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 2399),
    ('MacBook (Retina, 12-inch, 2017)', 'MacBook', '2017-06-05', 'Intel Core m3-7Y32', 12.0, 2304, 1440, 0.92, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray",Gold,"Rose Gold"}', '{Backlit,Retina,UsbC}', 1299),
    ('MacBook Air (13-inch, 2017)', 'MacBookAir', '2017-06-05', 'Intel Core i5-5350U', 13.3, 1440, 900, 1.35, 8388608, 131072, 'Ssd', 12, '{Silver}', '{Backlit,MagSafe,Thunderbolt}', 999),
    ('MacBook Pro (13-inch, 2017, Two Thunderbolt 3 ports)', 'MacBookPro', '2017-06-05', 'Intel Core i5-7360U', 13.3, 2560, 1600, 1.37, 8388608, 131072, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC}', 1299),
    ('MacBook Pro (13-inch, 2017, Four Thunderbolt 3 ports)', 'MacBookPro', '2017-06-05', 'Intel Core i5-7267U', 13.3, 2560, 1600, 1.37, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1799),
    ('MacBook Pro (15-inch, 2017)', 'MacBookPro', '2017-06-05', 'Intel Core i7-7700HQ', 15.4, 2880, 1800, 1.83, 16777216, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 2399),
    ('MacBook Pro (13-inch, 2018, Four Thunderbolt 3 ports)', 'MacBookPro', '2018-07-12', 'Intel Core i5-8259U', 13.3, 2560, 1600, 1.37, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1799),
    ('MacBook Pro (15-inch, 2018)', 'MacBookPro', '2018-07-12', 'Intel Core i7-8750H', 15.4, 2880, 1800, 1.83, 16777216, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 2399),
    ('MacBook Air (Retina, 13-inch, 2018)', 'MacBookAir', '2018-11-07', 'Intel Core i5-8210Y', 13.3, 2560, 1600, 1.25, 8388608, 131072, 'Ssd', 12, '{Silver,"Space Gray",Gold}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId}', 1199),
    ('MacBook Pro (15-inch, 2019)', 'MacBookPro', '2019-05-21', 'Intel Core i7-9750H', 15.4, 2880, 1800, 1.83, 16777216, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 2399),
    ('MacBook Air (Retina, 13-inch, 2019)', 'MacBookAir', '2019-07-09', 'Intel Core i5-8210Y', 13.3, 2560, 1600, 1.25, 8388608, 131072, 'Ssd', 12, '{Silver,"Space Gray",Gold}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId}', 1099),
    ('MacBook Pro (13-inch, 2019, Two Thunderbolt 3 ports)', 'MacBookPro', '2019-07-09', 'Intel Core i5-8257U', 13.3, 2560, 1600, 1.37, 8388608, 131072, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1299),
    ('MacBook Pro (16-inch, 2019)', 'MacBookPro', '2019-11-13', 'Intel Core i7-9750H', 16.0, 3072, 1920, 2.00, 16777216, 524288, 'Ssd', 11, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 2399),
    ('MacBook Air (Retina, 13-inch, 2020)', 'MacBookAir', '2020-03-18', 'Intel Core i3-1000NG4', 13.3, 2560, 1600, 1.29, 8388608, 262144, 'Ssd', 11, '{Silver,"Space Gray",Gold}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId}', 999),
    ('MacBook Pro (13-inch, 2020, Two Thunderbolt 3 ports)', 'MacBookPro', '2020-05-04', 'Intel Core i5-8257U', 13.3, 2560, 1600, 1.40, 8388608, 262144, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1299),
    ('MacBook Pro (13-inch, 2020, Four Thunderbolt 3 ports)', 'MacBookPro', '2020-05-04', 'Intel Core i5-1038NG7', 13.3, 2560, 1600, 1.40, 16777216, 524288, 'Ssd', 10, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1799),
    ('MacBook Air (M1, 2020)', 'MacBookAir', '2020-11-17', 'Apple M1 (8-core)', 13.3, 2560, 1600, 1.29, 8388608, 262144, 'Ssd', 18, '{Silver,"Space Gray",Gold}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId}', 999),
    ('MacBook Pro (13-inch, M1, 2020)', 'MacBookPro', '2020-11-17', 'Apple M1 (8-core)', 13.3, 2560, 1600, 1.40, 8388608, 262144, 'Ssd', 20, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1299),
    ('MacBook Pro (14-inch, 2021)', 'MacBookPro', '2021-10-26', 'Apple M1 Pro (8-core)', 14.2, 3024, 1964, 1.60, 16777216, 524288, 'Ssd', 17, '{Silver,"Space Gray"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1999),
    ('MacBook Pro (16-inch, 2021)', 'MacBookPro', '2021-10-26', 'Apple M1 Pro (10-core)', 16.2, 3456, 2234, 2.10, 16777216, 524288, 'Ssd', 21, '{Silver,"Space Gray"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2499),
    ('MacBook Pro (13-inch, M2, 2022)', 'MacBookPro', '2022-06-24', 'Apple M2 (8-core)', 13.3, 2560, 1600, 1.40, 8388608, 262144, 'Ssd', 20, '{Silver,"Space Gray"}', '{Backlit,Retina,Thunderbolt,UsbC,TouchId,TouchBar}', 1299),
    ('MacBook Air (M2, 2022)', 'MacBookAir', '2022-07-15', 'Apple M2 (8-core)', 13.6, 2560, 1664, 1.24, 8388608, 262144, 'Ssd', 18, '{Silver,"Space Gray",Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1199),
    ('MacBook Pro (14-inch, 2023)', 'MacBookPro', '2023-01-24', 'Apple M2 Pro (10-core)', 14.2, 3024, 1964, 1.60, 16777216, 524288, 'Ssd', 18, '{Silver,"Space Gray"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1999),
    ('MacBook Pro (16-inch, 2023)', 'MacBookPro', '2023-01-24', 'Apple M2 Pro (12-core)', 16.2, 3456, 2234, 2.15, 16777216, 524288, 'Ssd', 22, '{Silver,"Space Gray"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2499),
    ('MacBook Air (15-inch, M2, 2023)', 'MacBookAir', '2023-06-13', 'Apple M2 (8-core)', 15.3, 2880, 1864, 1.51, 8388608, 262144, 'Ssd', 18, '{Silver,"Space Gray",Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1299),
    ('MacBook Pro (14-inch, M3, Nov 2023)', 'MacBookPro', '2023-11-07', 'Apple M3 (8-core)', 14.2, 3024, 1964, 1.55, 8388608, 524288, 'Ssd', 22, '{Silver,"Space Gray"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1599),
    ('MacBook Pro (14-inch, M3 Pro or M3 Max, Nov 2023)', 'MacBookPro', '2023-11-07', 'Apple M3 Pro (11-core)', 14.2, 3024, 1964, 1.61, 18874368, 524288, 'Ssd', 18, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1999),
    ('MacBook Pro (16-inch, Nov 2023)', 'MacBookPro', '2023-11-07', 'Apple M3 Pro (12-core)', 16.2, 3456, 2234, 2.14, 18874368, 524288, 'Ssd', 22, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2499),
    ('MacBook Air (13-inch, M3, 2024)', 'MacBookAir', '2024-03-08', 'Apple M3 (8-core)', 13.6, 2560, 1664, 1.24, 8388608, 262144, 'Ssd', 18, '{Silver,"Space Gray",Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1099),
    ('MacBook Air (15-inch, M3, 2024)', 'MacBookAir', '2024-03-08', 'Apple M3 (8-core)', 15.3, 2880, 1864, 1.51, 8388608, 262144, 'Ssd', 18, '{Silver,"Space Gray",Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1299),
    ('MacBook Pro (14-inch, M4, 2024)', 'MacBookPro', '2024-11-08', 'Apple M4 (10-core)', 14.2, 3024, 1964, 1.55, 16777216, 524288, 'Ssd', 24, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1599),
    ('MacBook Pro (14-inch, M4 Pro or M4 Max, 2024)', 'MacBookPro', '2024-11-08', 'Apple M4 Pro (12-core)', 14.2, 3024, 1964, 1.60, 25165824, 524288, 'Ssd', 22, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1999),
    ('MacBook Pro (16-inch, 2024)', 'MacBookPro', '2024-11-08', 'Apple M4 Pro (14-core)', 16.2, 3456, 2234, 2.14, 25165824, 524288, 'Ssd', 24, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2499),
    ('MacBook Air (13-inch, M4, 2025)', 'MacBookAir', '2025-03-12', 'Apple M4 (10-core)', 13.6, 2560, 1664, 1.24, 16777216, 262144, 'Ssd', 18, '{"Sky Blue",Silver,Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 999),
    ('MacBook Air (15-inch, M4, 2025)', 'MacBookAir', '2025-03-12', 'Apple M4 (10-core)', 15.3, 2880, 1864, 1.51, 16777216, 262144, 'Ssd', 18, '{"Sky Blue",Silver,Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1199),
    ('MacBook Pro (14-inch, M5, 2025)', 'MacBookPro', '2025-10-22', 'Apple M5 (10-core)', 14.2, 3024, 1964, 1.55, 16777216, 524288, 'Ssd', 24, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 1599),
    -- 2026, unverified: weights, resolutions, battery and colours carried over from the previous generation where not announced.
    ('MacBook Neo (2026)', 'MacBookNeo', '2026-03-11', 'Apple A18 Pro (6-core)', 13.0, 2408, 1506, 1.23, 8388608, 262144, 'Ssd', 16, '{Silver}', '{Retina,UsbC}', 599),
    ('MacBook Air (13-inch, M5, 2026)', 'MacBookAir', '2026-03-11', 'Apple M5 (10-core)', 13.6, 2560, 1664, 1.24, 16777216, 524288, 'Ssd', 18, '{"Sky Blue",Silver,Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1099),
    ('MacBook Air (15-inch, M5, 2026)', 'MacBookAir', '2026-03-11', 'Apple M5 (10-core)', 15.3, 2880, 1864, 1.51, 16777216, 524288, 'Ssd', 18, '{"Sky Blue",Silver,Starlight,Midnight}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId}', 1299),
    ('MacBook Pro (14-inch, M5 Pro or M5 Max, 2026)', 'MacBookPro', '2026-03-11', 'Apple M5 Pro', 14.2, 3024, 1964, 1.60, 25165824, 1048576, 'Ssd', 22, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2199),
    ('MacBook Pro (16-inch, M5 Pro or M5 Max, 2026)', 'MacBookPro', '2026-03-11', 'Apple M5 Pro', 16.2, 3456, 2234, 2.14, 25165824, 1048576, 'Ssd', 24, '{Silver,"Space Black"}', '{Backlit,Retina,MagSafe,Thunderbolt,UsbC,TouchId,ProMotion}', 2699);

-- One tag for every laptop, and one per product line (each a category page).
INSERT INTO "Tags" ("Id", "Name", "Description") VALUES
    (md5('tag:laptop')::uuid, 'laptop', 'Laptops'),
    (md5('tag:macintosh-portable')::uuid, 'macintosh-portable', 'Macintosh Portable'),
    (md5('tag:powerbook')::uuid, 'powerbook', 'PowerBook'),
    (md5('tag:powerbook-duo')::uuid, 'powerbook-duo', 'PowerBook Duo'),
    (md5('tag:ibook')::uuid, 'ibook', 'iBook'),
    (md5('tag:macbook')::uuid, 'macbook', 'MacBook'),
    (md5('tag:macbook-air')::uuid, 'macbook-air', 'MacBook Air'),
    (md5('tag:macbook-pro')::uuid, 'macbook-pro', 'MacBook Pro'),
    (md5('tag:macbook-neo')::uuid, 'macbook-neo', 'MacBook Neo')
ON CONFLICT ("Name") DO NOTHING;

CREATE TEMP TABLE apple_laptop_rows ON COMMIT DROP AS
SELECT l.*,
       l.ram_kb / 1024 AS ram_mb,
       md5('apple-laptop:' || l.model)::uuid AS id,
       trim(BOTH '-' FROM regexp_replace(lower(l.model), '[^a-z0-9]+', '-', 'g')) AS url,
       -- e.g. MacBookAir -> macbook-air.
       CASE l.line
           WHEN 'MacintoshPortable' THEN 'macintosh-portable'
           WHEN 'PowerBook' THEN 'powerbook'
           WHEN 'PowerBookDuo' THEN 'powerbook-duo'
           WHEN 'IBook' THEN 'ibook'
           WHEN 'MacBook' THEN 'macbook'
           WHEN 'MacBookAir' THEN 'macbook-air'
           WHEN 'MacBookPro' THEN 'macbook-pro'
           ELSE 'macbook-neo'
       END AS line_tag,
       lead(l.released) OVER (PARTITION BY l.line, l.screen ORDER BY l.released, l.model) AS discontinued,
       (SELECT coalesce(sum(bit), 0)
        FROM unnest(l.features) AS f(name)
        JOIN (VALUES ('Backlit', 1), ('Retina', 2), ('MagSafe', 4), ('Thunderbolt', 8), ('UsbC', 16), ('TouchId', 32),
                     ('TouchBar', 64), ('ProMotion', 128)) AS b(name, bit) ON b.name = f.name) AS feature_bits
FROM apple_laptops l;

INSERT INTO "Products" ("Id", "FriendlyUrl", "Name", "ShortDescription", "ProductImage", "Description", "ProductSize",
                        "Price", "PriceDiscounted", "PricePartner", "Published", "PublishedBy", "PublishedOn", "CreatedBy", "CreatedOn")
SELECT r.id,
       r.url,
       r.model,
       -- e.g. Apple M3 (8-core) · 14.2-inch · 8 GB · 512 GB SSD
       concat_ws(' · ', r.processor, r.screen || '-inch',
                 CASE WHEN r.ram_mb >= 1024 THEN r.ram_mb / 1024 || ' GB' ELSE r.ram_mb || ' MB' END,
                 CASE WHEN r.storage_mb >= 1048576 THEN r.storage_mb / 1048576 || ' TB'
                      WHEN r.storage_mb >= 1024 THEN trim_scale(round(r.storage_mb / 1024.0, 1)) || ' GB'
                      ELSE r.storage_mb || ' MB' END || ' ' || upper(r.storage)),
       'https://placehold.co/600x400?text=' || replace(r.model, ' ', '+'),
       NULL,
       CASE WHEN r.screen >= 17 OR r.kg >= 3.5 THEN 'Large' WHEN r.screen >= 14 THEN 'Medium' ELSE 'Small' END,
       r.price,
       -- 10% off the 2023-2024 models, so price filters and sorts meet both prices.
       CASE WHEN extract(YEAR FROM r.released) BETWEEN 2023 AND 2024 THEN round(r.price * 0.9) END,
       round(r.price * 0.8),
       true, 'seed', r.released::timestamptz, 'seed', now()
FROM apple_laptop_rows r;

INSERT INTO "LaptopSpecs" ("ProductId", "ManufacturerId", "ProcessorId", "ProductLine", "ModelName", "ReleaseDate", "DiscontinuedDate",
                           "ScreenInches", "ResolutionWidth", "ResolutionHeight", "WeightKg", "RamMb", "StorageMb", "StorageType",
                           "BatteryHours", "Colors", "Features")
SELECT r.id, md5('manufacturer:Apple')::uuid, md5('processor:' || r.processor)::uuid, r.line, r.model, r.released, r.discontinued,
       r.screen, r.width, r.height, r.kg, r.ram_mb, r.storage_mb, r.storage, r.battery, r.colors, r.feature_bits
FROM apple_laptop_rows r;

INSERT INTO "ProductTags" ("ProductId", "TagId")
SELECT r.id, t."Id" FROM apple_laptop_rows r JOIN "Tags" t ON t."Name" IN ('laptop', r.line_tag);
