-- Local development only (run with --seed). Confirmed accounts to sign in with:
--   admin@shop.test    / Admin123!     Admin role: the store's manager pages
--   customer@shop.test / Customer123!  no role
INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp") VALUES
    ('a0000000-0000-0000-0000-000000000001', 'Admin', 'ADMIN', gen_random_uuid()::text);

INSERT INTO "AspNetUsers" ("Id", "FirstName", "LastName", "DisplayName", "CreatedOn", "UserName", "NormalizedUserName", "Email",
                           "NormalizedEmail", "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
                           "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount") VALUES
    ('c0000000-0000-0000-0000-000000000001', 'Shop', 'Admin', 'Shop Admin', now(), 'admin@shop.test', 'ADMIN@SHOP.TEST',
     'admin@shop.test', 'ADMIN@SHOP.TEST', true,
     'AQAAAAIAAYagAAAAELgxcwo0L1Dx9aA3/1ZWO3mGrXVTq9GL1QoIjOEcmMbyU/P91NeMLUeXEUe6IrboaA==', gen_random_uuid()::text, gen_random_uuid()::text, false, false, true, 0),
    ('c0000000-0000-0000-0000-000000000002', 'Sam', 'Customer', 'Sam Customer', now(), 'customer@shop.test', 'CUSTOMER@SHOP.TEST',
     'customer@shop.test', 'CUSTOMER@SHOP.TEST', true,
     'AQAAAAIAAYagAAAAEPq6HbpEmp8TBdGeDnsr651HI5dIQgekznmXH5agKIyowpwdspot8/UyyAusIjpCug==', gen_random_uuid()::text, gen_random_uuid()::text, false, false, true, 0);

INSERT INTO "AspNetUserRoles" ("UserId", "RoleId") VALUES
    ('c0000000-0000-0000-0000-000000000001', 'a0000000-0000-0000-0000-000000000001');
