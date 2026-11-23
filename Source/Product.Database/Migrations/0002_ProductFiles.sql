-- Product images and documents uploaded from the Admin app; the bytes live in Blob storage (container "product").
-- Matches ProductDbContext (EF Core GenerateCreateScript). ProductId is null until a product being created is saved.

CREATE TABLE "ProductFiles" (
    "Id" uuid NOT NULL,
    "ProductId" uuid,
    "Name" character varying(255) NOT NULL,
    "BlobName" character varying(300) NOT NULL,
    "Url" character varying(500) NOT NULL,
    "ContentType" character varying(100) NOT NULL,
    "Size" bigint NOT NULL,
    "CreatedOn" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ProductFiles" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_ProductFiles_ProductId" ON "ProductFiles" ("ProductId");
