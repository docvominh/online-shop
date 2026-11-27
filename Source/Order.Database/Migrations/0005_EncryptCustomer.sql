-- Customer details are stored encrypted by Order.Api ("enc:v1:..."; docs/EncryptAtRest.md), which is longer than the
-- plain values, so the columns become text. Admin search matches the blind index hashes instead. The database can't
-- encrypt existing rows (it doesn't have the key): plain-text orders must be removed before Order.Api reads them.
-- Orders.CustomerEmail was a copy of Customer_Email.

ALTER TABLE "Orders"
    ALTER "Customer_FirstName" TYPE text,
    ALTER "Customer_LastName" TYPE text,
    ALTER "Customer_Phone" TYPE text,
    ALTER "Customer_Email" TYPE text,
    ALTER "Customer_Address" TYPE text,
    ADD "Customer_EmailHash" text,
    ADD "Customer_PhoneHash" text,
    ADD "Customer_NameHash" text,
    DROP COLUMN "CustomerEmail";

CREATE INDEX "IX_Orders_Customer_EmailHash" ON "Orders" ("Customer_EmailHash");
CREATE INDEX "IX_Orders_Customer_PhoneHash" ON "Orders" ("Customer_PhoneHash");
CREATE INDEX "IX_Orders_Customer_NameHash" ON "Orders" ("Customer_NameHash");

ALTER TABLE "OrderStates"
    ALTER "CustomerEmail" TYPE text;
