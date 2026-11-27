# Encrypting customer information at rest

Status: **implemented in Order.Api**, verified end to end in local development (Key Vault `online-shop-kv-local`).
Prod loads its keys from Key Vault through the Key Vault loader; connecting the cluster and the follow-ups below are
still to do.

## Goal

Customer personal data must be unreadable to anyone who gets the database (a `pg_dump`, a backup, a leaked connection
string, a DBA account, SQL injection), unless they also get Order.Api's key.

Order.Api encrypts the fields **before** EF Core writes them. Postgres only ever stores ciphertext. The key that
encrypts them is itself protected by a key in **Azure Key Vault**, which Order.Api reaches with its Azure identity
(workload identity in Kubernetes, your `az login` locally), so no secret is needed in config.

Storage-level encryption (Azure Postgres and Blob encrypting their disks) stays on as the base layer, see
[Layer 1](#layer-1-storage-encryption-infra-only). It doesn't help against the threats above, which is why this
document is mostly about Layer 2.

## Decisions to confirm

| # | Decision | Proposal |
|---|---|---|
| D1 | Admin order search can't do "contains" on encrypted fields | **Exact match** on email, phone and full name (blind index). Order number, suburb, state and post code keep partial search. ✅ |
| D2 | Which fields to encrypt | First name, last name, phone, email, street address. Suburb, state, country and post code stay plain (not identifying on their own, and needed for search and reporting). |
| D3 | Identity's `AspNetUsers` (email, name, phone) | **Out of scope** for now. Login looks users up by email, which needs a deterministic lookup scheme (`[ProtectedPersonalData]` + `ILookupProtector`). Protected by Layer 1 only. Separate follow-up. |
| D4 | Local development | **Key Vault too**: `online-shop-kv-local`, signed in with your `az login`, the same code path as prod. No raw-key mode. ✅ |
| D5 | The duplicated `Orders.CustomerEmail` column | **Drop it**; it's a copy of `Customer_Email`. One less place to protect. ✅ |

## What's in scope

Customer data the Order service stores today:

| Where | Column(s) | Action |
|---|---|---|
| `Orders` (owned `ShippingAddress`, `Order.Api/OrderDbContext.cs`) | `Customer_FirstName`, `Customer_LastName`, `Customer_Phone`, `Customer_Email`, `Customer_Address` | Encrypt |
| `Orders` | `Customer_Location`, `Customer_State`, `Customer_Country`, `Customer_PostCode` | Plain (D2) |
| `Orders` | `CustomerEmail` | Drop (D5); `OrderService` publishes `order.Customer.Email` instead |
| `OrderStates` (saga, `Order.Api/Saga/OrderState.cs`) | `CustomerEmail` | Encrypt |
| `Orders` (new) | `Customer_EmailHash`, `Customer_PhoneHash`, `Customer_NameHash` | Blind index for search (D1) |

Payment.Api only passes the email on to Stripe and stores no customer data. Inventory and Product hold none.

## Design

```
                       Azure Key Vault
     key: order-pii-kek (RSA 3072)     secrets: Order--Encryption--* (the wrapped keys)
                  ▲                              │
                  │ ② UnwrapKey, once per        │ ① prod: AddKeyVaultSecrets loads them at startup
                  │   wrapped key, at startup    │   (local: appsettings.Local.json instead)
                  │                              ▼
 Order.Api ─ DataKeyRing ◀────────── Encryption section in configuration
      │        keeps the plain data keys in memory only
      │
      ├─ IsEncrypted() (EF value converter, FieldEncryptor)
      │     write: "Jane" → "enc:v1:<base64(nonce | ciphertext | tag)>"   AES-256-GCM
      │     read : reverse; the "v1" picks the data key
      │
      └─ OrderDbContext.SaveChanges + BlindIndex
            write: Customer_EmailHash = HMAC-SHA256(index key, "jane@example.com")
                                                                         │
                                                                         ▼
                                                                 PostgreSQL (ciphertext + hashes only)
```

### Keys ("envelope encryption")

| Key | What it is | Where it lives | Used for |
|---|---|---|---|
| **KEK** `order-pii-kek` | RSA 3072 key in Key Vault | Never leaves Key Vault | Wrapping and unwrapping the two keys below |
| **Data key** `v1`, `v2`, … | 32 random bytes (AES-256) | Config, **wrapped** by the KEK | Encrypting the fields |
| **Index key** | 32 random bytes | Config, **wrapped** by the KEK | HMAC for the blind index. Never the same as a data key. |

- **One KEK per service** (`order-pii-kek`; later `identity-pii-kek` etc.), not per table or database. With one
  identity per service, each can unwrap only its own KEK, so a compromised Payment.Api can't read Order's data. Today
  every service shares the app identity (and so every secret); split it before that matters
  (`Source/infrastructure/README.md`).
- A wrapped key is useless without the KEK, so it is safe in config, git-ignored or not. It is still kept out of the repo,
  per environment.
- Key Vault Standard tier is enough. There's one call per wrapped key at startup and none per request.
- Key Vault settings: **soft-delete and purge protection on**. Losing the KEK means losing every order's customer data.

### Configuration (Order.Api)

```json
"Encryption": {
  "ActiveVersion": "v1",
  "Keys": {
    "v1": {
      "KeyId": "https://<vault>.vault.azure.net/keys/order-pii-kek/<kek-version>",
      "WrappedKey": "<base64>"
    }
  },
  "IndexKey": {
    "KeyId": "https://<vault>.vault.azure.net/keys/order-pii-kek/<kek-version>",
    "WrappedKey": "<base64>"
  }
}
```

- `KeyId` includes the KEK **version**, because unwrapping must use the version that wrapped the key.
- `shop keys new [local|prod]` stores the section in Key Vault `online-shop-kv-<env>` as one secret per setting:
  `Order--Encryption--ActiveVersion`, `Order--Encryption--Keys--v1--KeyId`, `…--WrappedKey`,
  `Order--Encryption--IndexKey--KeyId` and `…--WrappedKey`. Local also writes it to `Order.Api/appsettings.Local.json`
  (git-ignored).
- Startup fails (`AddFieldEncryptionAsync`, before the app is built) when: a setting is missing, `ActiveVersion` isn't
  in `Keys`, a key can't be unwrapped (no `az login`, no access to the KEK) or isn't 32 bytes.

#### Where the section comes from: the Key Vault loader

| | Local | Prod |
|---|---|---|
| Source of `Encryption` | `Order.Api/appsettings.Local.json` | Key Vault secrets `Order--Encryption--*` |
| Switched by | `KeyVault:Uri` unset | `KeyVault__Uri=https://online-shop-kv-prod.vault.azure.net/` on the Deployment |
| Signs in as | your `az login` (unwrapping only) | workload identity (secrets and unwrapping) |

`builder.Configuration.AddKeyVaultSecrets(builder.Environment.ApplicationName)` (`Shared.Configuration`) runs first in
every `*.Api` and in the `*.Database` migration runners:
- Nothing happens without `KeyVault:Uri`, so local development is unchanged.
- With it, the service loads `Shared--*`, then its own prefix, which wins. The prefix is the first part of the
  application name: `Order.Api` and `Order.Database` read `Order--*`. The prefix is removed and `--` becomes `:`, so
  `Order--Encryption--Keys--v1--WrappedKey` is `Encryption:Keys:v1:WrappedKey`.
- Added last, the vault overrides appsettings and environment variables. Change a value in the vault, then restart.
- An empty secret (or `CHANGE_ME` from `seed-keyvault.ps1`) replaces the setting; it doesn't fall back to appsettings.

The pipeline never handles secret values: it creates the keys (`shop keys new prod`) and deploys. Loading in the app,
rather than injecting secrets into Kubernetes Secrets, keeps them out of etcd and limits read access to the app's
identity, which needs Key Vault access anyway to unwrap.

### Ciphertext format

`enc:v1:` + base64(`nonce` 12 bytes | `ciphertext` | `tag` 16 bytes)

- **AES-256-GCM** (`System.Security.Cryptography.AesGcm`) with a random nonce on every write. The same value gives
  different ciphertext each time, so nothing can be learned by comparing rows.
- **Associated data** = `<class>.<property>` (for example `ShippingAddress.Email`). Renaming that class or property
  makes existing values undecryptable. A value copied into another column (for example a
  name into the email column) fails to decrypt instead of showing up in the wrong place.
- GCM's tag detects tampering. A modified value throws on read instead of returning garbage.
- `null` stays `null` (EF Core doesn't pass nulls to converters).
- Length: about `4/3 × (plaintext + 28) + 7` characters. Encrypted columns become `text`.

### Blind index (search, D1)

- `hash = base64(HMAC-SHA256(index key, normalize(value)))`. It's deterministic, so equal values give equal hashes and
  can be compared with `=` and indexed.
- Normalizing:
  - **Email**: trim, then lower-case.
  - **Phone**: digits only.
  - **Name**: `"{first} {last}"`, trimmed, lower-case, with repeated spaces collapsed.
- A term without digits compares `PhoneHash` with `""`, never `null`: SQL would turn `= null` into `IS NULL` and match
  every row without a hash.
- `OrderDbContext.SaveChanges`/`SaveChangesAsync` set the hashes as EF **shadow properties** on `ShippingAddress`
  whenever an order is added or its address changes. The domain entity doesn't know they exist.
- Search (`ManagerOrderService.SearchAsync`) hashes the search term once per kind and matches on:
  `OrderNumber = n OR EmailHash = h(email) OR PhoneHash = h(phone) OR NameHash = h(name) OR Location/State/PostCode ILIKE`.
- What it reveals: someone with database access can see that two orders share an email (equal hashes), but can't learn
  the email without the index key. That's the accepted trade-off.

### Code layout

New project **`Shared.Encryption`**, referenced only by services that encrypt (Order.Api for now).

| File | Responsibility |
|---|---|
| `EncryptionOptions.cs` | Options record + validation |
| `DataKeyRing.cs` | Singleton. Unwraps every configured key at startup (`CryptographyClient.UnwrapKeyAsync`, `RSA-OAEP-256`, `DefaultAzureCredential`). Exposes `Active`, `TryGet(version)` and `IndexKey`. |
| `FieldEncryptor.cs` | `Encrypt(plain, column)` / `Decrypt(stored, column)` (AES-GCM + format) |
| `BlindIndex.cs` | `Hash(kind, value)` with the normalization rules above |
| `EncryptionExtensions.cs` | `await services.AddFieldEncryptionAsync(configuration)` (unwraps at startup), and `property.IsEncrypted(encryptor)`: the EF value converter |

Packages (latest): `Azure.Security.KeyVault.Keys`, `Azure.Identity`.

New project **`Shared.Configuration`**, referenced through `Shared.Database`, so every `*.Api` and `*.Database` has it:

| File | Responsibility |
|---|---|
| `KeyVaultConfiguration.cs` | `configuration.AddKeyVaultSecrets(applicationName)`: adds `Shared--*` and `<Service>--*` when `KeyVault:Uri` is set. `PrefixSecretManager` picks the secrets by prefix (any case) and maps names to config keys. |

Packages (latest): `Azure.Extensions.AspNetCore.Configuration.Secrets`, `Azure.Identity`.

Order.Api changes:
- `OrderDbContext`: gets `FieldEncryptor` and `BlindIndex` from its constructor. Marks the D2 fields and
  `OrderState.CustomerEmail` `IsEncrypted()`, adds the 3 hash shadow properties, and sets them on save.
- `Order`: remove `CustomerEmail` (D5). `OrderService` publishes `order.Customer.Email`.
- `ManagerOrderService.SearchAsync`: search through the blind index (above).
- `Program.cs`: `builder.Configuration.AddKeyVaultSecrets(...)` right after `CreateBuilder` (every service), then
  `await builder.Services.AddFieldEncryptionAsync(builder.Configuration)`.

Rule from now on: **never filter or sort on an encrypted column in a query.** A random nonce means `Where(x => x.Email ==
…)` never matches. Use the hash columns.

### Migration and existing rows

`Order.Database/Migrations/0005_EncryptCustomer.sql`:
- Changes the encrypted columns to `text`.
- Adds `Customer_EmailHash`, `Customer_PhoneHash`, `Customer_NameHash` with indexes.
- Drops `Orders.CustomerEmail`.

SQL can't encrypt existing rows (the key isn't, and shouldn't be, in the database), and Order.Api refuses to read a value
that isn't encrypted. There is **no backfill**: no environment with real orders exists yet, so local plain-text orders
are deleted instead (see the local setup below). If an environment ever has real orders before this ships there, add a
one-off backfill: load each order, mark the fields modified, save.

### Local setup

1. `az login` as someone with **Key Vault Crypto Officer** on `online-shop-kv-local` (the vault's deployer has it).
2. `scripts/shop keys new`: makes the data key and index key in memory, has Key Vault wrap them with `order-pii-kek`,
   and writes the `Encryption` section to the vault's secrets and `Order.Api/appsettings.Local.json`. It never replaces
   existing keys, because new keys would make the existing orders unreadable: when both copies exist it does nothing,
   and when only one does (a fresh clone, or keys made before the vault copy existed) it copies it to the other.
3. Remove the plain-text orders from before this change, then `scripts/shop migrate`.
4. `scripts/shop up`. Order.Api stops at startup with a message naming the missing setting if a step was skipped.

### Prod setup

1. Fill in every secret in `online-shop-kv-prod` that `seed-keyvault.ps1` created (`Source/infrastructure/README.md`).
2. Pipeline, signed in (`az login`) as an identity with **Key Vault Crypto User** on `order-pii-kek` and **Key Vault
   Secrets Officer** on the vault: `pwsh scripts/shop.ps1 keys new prod`. It creates the keys once and does nothing on
   later runs.
3. Run the migrations (`*.Database`) and deploy, with `KeyVault__Uri` set on every Deployment and on the migration job,
   and the pods signed in as the app identity (workload identity).

### Key rotation

| What | How | Re-encrypts data? |
|---|---|---|
| KEK (new version in Key Vault) | Create the version (portal), then `shop keys rewrap [local\|prod]`: unwraps each key with the version in its `KeyId`, wraps it with the latest, updates `KeyId` / `WrappedKey`. Restart Order.Api, then disable the old version once no config uses it. | No |
| Data key | Add `v2`, set `ActiveVersion: v2`, keep `v1`. New writes use v2. A re-encrypt job (not built yet) rewrites rows `NOT LIKE 'enc:v2:%'`, then remove `v1`. | Yes |
| Index key | New key + recompute every hash (a job, not built yet) | Hashes only |
| Suspected leak of a data key | Rotate the data key immediately, then rotate the KEK | Yes |

Key commands (`scripts/shop.ps1`), as your `az login` or a pipeline's:

| Command | Does |
|---|---|
| `shop keys new` / `shop keys new prod` | Creates the keys only if there are none, so a pipeline can run it on every deploy |
| `shop keys rewrap` / `shop keys rewrap prod` | Re-wraps with the latest KEK version. Local takes the keys from `appsettings.Local.json`; prod from the vault |

Each secret is written separately. If a rewrap stops halfway, a `KeyId` can point at a different version than its
`WrappedKey`; restore the previous secret version in the portal and run it again.

### Azure setup (per environment)

1. Key Vault (Standard), RBAC mode, soft-delete + purge protection.
2. Key `order-pii-kek`: RSA 3072, operations `wrapKey`, `unwrapKey`.
3. The app identity (`online-shop-app-<env>`, workload identity) gets **Key Vault Crypto Service Encryption User** on
   that key only (get, wrap, unwrap), and **Key Vault Secrets User** on the vault for the loader.
   Whoever runs `shop keys` (you, or the prod pipeline's identity) needs **Key Vault Crypto User** on it and
   **Key Vault Secrets Officer** on the vault.
4. Key Vault diagnostic logs on, to see every unwrap.

### Layer 1: storage encryption (infra only)

- Azure Database for PostgreSQL Flexible Server and Blob Storage already encrypt at rest (AES-256, platform keys).
- Optional: switch both to customer-managed keys in the same Key Vault. That's one key per server, chosen at the server
  level. No code change.

## Residual exposure (not covered here; follow-ups)

| Where | Exposure | Follow-up |
|---|---|---|
| MassTransit outbox (`OutboxMessage.Body`) and RabbitMQ durable queues | `OrderSubmitted`, `CreatePaymentSession` carry the email in plain text until delivered | MassTransit message encryption, or send only the order id and let consumers look the email up |
| Loki logs | `LogEmailSender` logs email bodies (name, address) at Debug | Make sure Debug is never on in production, or stop logging bodies |
| Identity `AspNetUsers` | Email, name, phone in plain text | D3 follow-up |
| Stripe | Has the email | Stripe's responsibility |

## Tests

- `Shared.UnitTests/Encryption`: `FieldEncryptorTests` (round-trip, random nonce, older versions, tampering, wrong
  purpose, unknown version, plain text rejected without leaking it), `BlindIndexTests` (normalization, kinds, keys),
  `DataKeyRingTests` (unwrap through a mocked `CryptographyClient`, missing or wrong-size keys).
- `Shared.UnitTests/Configuration`: `KeyVaultConfigurationTests` (which secret names a service loads, how they become
  config keys, nothing added without `KeyVault:Uri`). Loading from a real vault was checked by hand against
  `online-shop-kv-local`: the loaded `Encryption` section matches `appsettings.Local.json`.
- `Order.UnitTests`: `OrderDbContextTests` (which fields are encrypted, hashes on add and on address change), and
  `ManagerOrderServiceTests` (exact email, phone and name; part of an encrypted field doesn't match; a changed address
  is found by its new email; an order without hashes isn't matched by a term without digits).

## Still to do

1. Prod: connect the cluster to the app identity (`Source/infrastructure/README.md`), then follow
   [Prod setup](#prod-setup).
2. The residual exposure and Identity (D3) above.
