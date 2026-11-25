-- Copy of Inventory's available units per product (StockChanged), so the store shows it without calling Inventory.
-- Matches ProductDbContext (EF Core GenerateCreateScript).

CREATE TABLE "ProductStocks" (
    "ProductId" uuid NOT NULL,
    "Available" integer NOT NULL,
    "ChangedOn" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ProductStocks" PRIMARY KEY ("ProductId")
);
