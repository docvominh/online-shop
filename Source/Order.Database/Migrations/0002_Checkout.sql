-- Checkout from custom-electrical: shipping address, GST and shipping totals, and the product details the cart shows.
-- Matches OrderDbContext (EF Core GenerateCreateScript). Defaults only fill existing rows and are dropped afterwards.

ALTER TABLE "Products"
    ADD "FriendlyUrl" character varying(200) NOT NULL DEFAULT '',
    ADD "ProductImage" character varying(500) NOT NULL DEFAULT '',
    ADD "LargeItem" boolean NOT NULL DEFAULT false,
    -- Products copied before this script were all buyable.
    ADD "Published" boolean NOT NULL DEFAULT true;

ALTER TABLE "Products"
    ALTER "FriendlyUrl" DROP DEFAULT,
    ALTER "ProductImage" DROP DEFAULT,
    ALTER "LargeItem" DROP DEFAULT,
    ALTER "Published" DROP DEFAULT;

ALTER TABLE "Orders"
    ADD "Customer_FirstName" character varying(100) NOT NULL DEFAULT '',
    ADD "Customer_LastName" character varying(100) NOT NULL DEFAULT '',
    ADD "Customer_Phone" character varying(30) NOT NULL DEFAULT '',
    ADD "Customer_Email" character varying(320) NOT NULL DEFAULT '',
    ADD "Customer_Address" character varying(200) NOT NULL DEFAULT '',
    ADD "Customer_Location" character varying(100) NOT NULL DEFAULT '',
    ADD "Customer_Country" character varying(2) NOT NULL DEFAULT '',
    ADD "Customer_State" character varying(10) NOT NULL DEFAULT '',
    ADD "Customer_PostCode" character varying(10) NOT NULL DEFAULT '',
    ADD "Subtotal" numeric(18,2) NOT NULL DEFAULT 0,
    ADD "GstTax" numeric(18,2) NOT NULL DEFAULT 0,
    ADD "ShippingFee" numeric(18,2) NOT NULL DEFAULT 0;

-- Earlier orders were charged the item sum only.
UPDATE "Orders" SET "Subtotal" = "Total", "Customer_Email" = "CustomerEmail";

ALTER TABLE "Orders"
    ALTER "Customer_FirstName" DROP DEFAULT,
    ALTER "Customer_LastName" DROP DEFAULT,
    ALTER "Customer_Phone" DROP DEFAULT,
    ALTER "Customer_Email" DROP DEFAULT,
    ALTER "Customer_Address" DROP DEFAULT,
    ALTER "Customer_Location" DROP DEFAULT,
    ALTER "Customer_Country" DROP DEFAULT,
    ALTER "Customer_State" DROP DEFAULT,
    ALTER "Customer_PostCode" DROP DEFAULT,
    ALTER "Subtotal" DROP DEFAULT,
    ALTER "GstTax" DROP DEFAULT,
    ALTER "ShippingFee" DROP DEFAULT;

ALTER TABLE "OrderLines"
    ADD "FriendlyUrl" character varying(200) NOT NULL DEFAULT '',
    ADD "ProductImage" character varying(500) NOT NULL DEFAULT '',
    ADD "LargeItem" boolean NOT NULL DEFAULT false;

ALTER TABLE "OrderLines"
    ALTER "FriendlyUrl" DROP DEFAULT,
    ALTER "ProductImage" DROP DEFAULT,
    ALTER "LargeItem" DROP DEFAULT;
