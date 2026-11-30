-- Laptop specifications: a product with a LaptopSpecs row is a laptop. Manufacturers and Processors are seeded lookups;
-- a processor has its own manufacturer (an Apple laptop with an Intel chip). Matches ProductDbContext (EF Core
-- GenerateCreateScript).

CREATE TABLE "Manufacturers" (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "Country" character varying(100) NOT NULL,
    CONSTRAINT "PK_Manufacturers" PRIMARY KEY ("Id")
);

CREATE TABLE "Processors" (
    "Id" uuid NOT NULL,
    "ManufacturerId" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "Family" character varying(50) NOT NULL,
    "Architecture" character varying(16) NOT NULL,
    "CpuCores" integer NOT NULL,
    "ClockGhz" numeric(5,3) NOT NULL,
    CONSTRAINT "PK_Processors" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Processors_Manufacturers_ManufacturerId" FOREIGN KEY ("ManufacturerId") REFERENCES "Manufacturers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "LaptopSpecs" (
    "ProductId" uuid NOT NULL,
    "ManufacturerId" uuid NOT NULL,
    "ProcessorId" uuid NOT NULL,
    "ProductLine" character varying(32) NOT NULL,
    "ModelName" character varying(200) NOT NULL,
    "ReleaseDate" date NOT NULL,
    "DiscontinuedDate" date,
    "ScreenInches" numeric(3,1) NOT NULL,
    "ResolutionWidth" integer NOT NULL,
    "ResolutionHeight" integer NOT NULL,
    "WeightKg" numeric(4,2) NOT NULL,
    "RamMb" integer NOT NULL,
    "StorageMb" integer NOT NULL,
    "StorageType" character varying(8) NOT NULL,
    "BatteryHours" numeric(4,1),
    "Colors" text[] NOT NULL,
    "Features" integer NOT NULL,
    CONSTRAINT "PK_LaptopSpecs" PRIMARY KEY ("ProductId"),
    CONSTRAINT "FK_LaptopSpecs_Manufacturers_ManufacturerId" FOREIGN KEY ("ManufacturerId") REFERENCES "Manufacturers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_LaptopSpecs_Processors_ProcessorId" FOREIGN KEY ("ProcessorId") REFERENCES "Processors" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_LaptopSpecs_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_LaptopSpecs_ManufacturerId" ON "LaptopSpecs" ("ManufacturerId");
CREATE INDEX "IX_LaptopSpecs_ProcessorId" ON "LaptopSpecs" ("ProcessorId");
CREATE INDEX "IX_LaptopSpecs_ProductLine" ON "LaptopSpecs" ("ProductLine");
CREATE INDEX "IX_LaptopSpecs_ReleaseDate" ON "LaptopSpecs" ("ReleaseDate");
CREATE UNIQUE INDEX "IX_Manufacturers_Name" ON "Manufacturers" ("Name");
CREATE INDEX "IX_Processors_ManufacturerId" ON "Processors" ("ManufacturerId");
CREATE UNIQUE INDEX "IX_Processors_Name" ON "Processors" ("Name");
