# Infrastructure

The services run on a self-hosted Kubernetes cluster (Proxmox). Azure only provides Key Vault (secrets, and the key
that protects customer data, see [EncryptAtRest.md](../../docs/EncryptAtRest.md)) and, in prod, Blob Storage.

| Environment | Resource group | Param file | Key Vault | Blob storage |
|---|---|---|---|---|
| local | `online-shop-local` | `local.bicepparam` | `online-shop-kv-local` | azurite (`compose.yaml`) |
| prod | `online-shop-prod` | `prod.bicepparam` | `online-shop-kv-prod` | `onlineshopprod` |

Run commands from `Source/infrastructure`. Preview first by replacing `create` with `what-if`.

```sh
az deployment group create -g online-shop-local --mode Incremental --parameters local.bicepparam
az deployment group create -g online-shop-prod --mode Incremental --parameters prod.bicepparam
```

- Always use Incremental mode. Complete mode deletes everything the template leaves out.
- Whoever deploys gets **Key Vault Secrets Officer** and **Key Vault Crypto Officer** on the vault.
- what-if always shows `Modify` on `order-pii-kek`, the role assignments and the app identity. That's noise (values it
  can't resolve ahead of time and defaults Azure reports back). A redeploy doesn't add a key version.

## Prod setup, in order

The pipeline never handles secret values: it creates Order.Api's encryption keys and deploys. Each pod loads its own
secrets from `online-shop-kv-prod` and unwraps the keys as the app identity.

1. **Deploy the template** (above) with `prod.bicepparam`.
2. **Connect the cluster**: public OIDC issuer, `kubernetesOidcIssuer` set and deployed again, the webhook, and the
   `online-shop` service account. See [Kubernetes](#kubernetes-prod-self-hosted).
3. **Fill in the secrets**: `./seed-keyvault.ps1 -VaultName online-shop-kv-prod`, then set every value. An empty value
   or `CHANGE_ME` replaces the setting; it doesn't fall back to appsettings. See [Secrets](#secrets).
4. **Create the encryption keys** in the pipeline: `pwsh scripts/shop.ps1 keys new prod` (from `Source`). It writes the
   `Order--Encryption--*` secrets once and does nothing on later runs, so it can run on every deploy.
5. **Migrate, then deploy**: the `*.Database` migration jobs first, then the `*.Api` Deployments. All of them run as
   the `online-shop` service account with:

   ```yaml
   metadata:
     labels:
       azure.workload.identity/use: "true"
   spec:
     serviceAccountName: online-shop
     containers:
       - env:
           - name: KeyVault__Uri
             value: https://online-shop-kv-prod.vault.azure.net/
   ```

   Product.Api also gets `Storage__PublicUrl` (below). Each API container also gets health probes (port 8080 is the
   .NET container default; use the container's port):

   ```yaml
   startupProbe:            # up to 150 s for the first start (Key Vault, database, broker)
     httpGet: { path: /health/ready, port: 8080 }
     periodSeconds: 5
     failureThreshold: 30
   readinessProbe:          # out of the Service while the database is down; Degraded (broker down) stays in
     httpGet: { path: /health/ready, port: 8080 }
     periodSeconds: 10
     timeoutSeconds: 5
   livenessProbe:           # restarted only when the process stops answering, never for a dependency
     httpGet: { path: /health/live, port: 8080 }
     periodSeconds: 10
     timeoutSeconds: 5
   ```

   The Admin app's Health tab calls `/api/health/<identity|product|inventory|order|payment>`; route each to that
   service's `/health/ready` in the API gateway, like the dev proxy (`UI/Admin/proxy.conf.mjs`).

Who needs which role:

| Who | On `order-pii-kek` | On the vault's secrets | Why | Assigned by |
|---|---|---|---|---|
| App identity `online-shop-app-prod` | Key Vault Crypto Service Encryption User | Key Vault Secrets User | Loads the secrets and unwraps the keys at startup | the template |
| Pipeline identity | Key Vault Crypto User | Key Vault Secrets Officer | `shop keys new prod`: wraps the new keys and writes them | you, by hand |
| You | Key Vault Crypto Officer | Key Vault Secrets Officer | Fills in the secrets, creates key versions, runs `shop keys rewrap prod` | the template (deployer) |

To rotate `order-pii-kek`: create a new version in the portal, run `shop keys rewrap prod`, restart Order.Api, then
disable the old version. See [EncryptAtRest.md](../../docs/EncryptAtRest.md#key-rotation).

## What the template creates

| Resource | local | prod |
|---|---|---|
| Key Vault (RBAC, soft-delete 90 days) | yes | yes, plus **purge protection** (can't be turned off) |
| Key `order-pii-kek` (RSA 3072, wrap/unwrap only) | yes | yes |
| App identity `online-shop-app-prod` | no: locally the services use your `az login` | yes |
| Federated credential (Kubernetes workload identity) | no | when `kubernetesOidcIssuer` is set |
| Storage account, public container `product` (7-day soft delete) | no | yes |
| Secret `Product--ConnectionStrings--BlobStorage` | set by hand to `UseDevelopmentStorage=true` | written by the template from the account key |

The app identity can read secrets (**Key Vault Secrets User**) and wrap/unwrap with `order-pii-kek` only
(**Key Vault Crypto Service Encryption User**, scoped to that key).

Product.Api in prod also needs `Storage__PublicUrl=https://onlineshopprod.blob.core.windows.net` (the deployment output
`storagePublicUrl`). It isn't secret, so it goes in the Kubernetes config, not the vault.

## Secrets

Secrets someone enters aren't declared in the template, so a redeploy never changes them. After the first deploy,
create the names, then fill in the values in the portal or with `az keyvault secret set`:

```powershell
./seed-keyvault.ps1 -VaultName online-shop-kv-local
```

It only creates missing names, so it's safe to run again. It may need a few minutes after the first deploy for the role
to apply.

One vault holds every service's secrets, so names start with the service: `<Service>--<config key>`, with `--` for `:`.
`Shared--` secrets go to every service.

| Secret | Config key in the service |
|---|---|
| `Shared--ConnectionStrings--RabbitMQ` | `ConnectionStrings:RabbitMQ` |
| `Identity--ConnectionStrings--Database` | `ConnectionStrings:Database` |
| `Identity--Jwt--SigningKey` | `Jwt:SigningKey` (PEM private key) |
| `Product--ConnectionStrings--Database` | `ConnectionStrings:Database` |
| `Product--ConnectionStrings--BlobStorage` | `ConnectionStrings:BlobStorage` (prod: from the template) |
| `Inventory--ConnectionStrings--Database` | `ConnectionStrings:Database` |
| `Order--ConnectionStrings--Database` | `ConnectionStrings:Database` |
| `Payment--ConnectionStrings--Database` | `ConnectionStrings:Database` |
| `Payment--Stripe--SecretKey` | `Stripe:SecretKey` |
| `Payment--Stripe--WebhookSecret` | `Stripe:WebhookSecret` |
| `Order--Encryption--*` | `Encryption:*`, Order.Api's wrapped data keys: written by `scripts/shop keys new\|rewrap [local\|prod]`, not by hand (`docs/EncryptAtRest.md`) |

Every `*.Api` and `*.Database` loads these at startup when `KeyVault:Uri` is set (`KeyVaultConfiguration` in
`Shared.Configuration`): `Shared--*`, then its own prefix (the first part of its name: `Order.Api` and `Order.Database`
read `Order--*`), which wins. The vault overrides appsettings and environment variables. In Kubernetes set
`KeyVault__Uri=https://online-shop-kv-prod.vault.azure.net/`; local development leaves it unset and uses
`appsettings.Local.json`.

Fill in every secret `seed-keyvault.ps1` created before pointing a service at the vault: an empty value or `CHANGE_ME`
replaces the setting, it doesn't fall back to appsettings.

## Kubernetes (prod, self-hosted)

The pods sign in to Azure as `online-shop-app-prod` through **workload identity federation**: Entra ID trusts tokens
the cluster issues to the `online-shop` service account, so no Azure secret is stored in the cluster. For that, Entra
ID must be able to fetch the cluster's OIDC discovery document and signing keys from a **public HTTPS URL**.

**Decide this before installing the cluster.** Changing the service account issuer later invalidates every existing
service account token.

1. Pick a public issuer URL. A common option is a public blob container, for example
   `https://onlineshopprod.blob.core.windows.net/oidc/` (not in the template yet).
2. Install the cluster with that issuer and your own key pair. For k3s:

   ```yaml
   # /etc/rancher/k3s/config.yaml
   kube-apiserver-arg:
     - service-account-issuer=https://onlineshopprod.blob.core.windows.net/oidc/
     - service-account-key-file=/etc/kubernetes/sa.pub
     - service-account-signing-key-file=/etc/kubernetes/sa.key
   ```

3. Publish `<issuer>/.well-known/openid-configuration` and the JWKS built from `sa.pub` (the
   [azwi](https://azure.github.io/azure-workload-identity/docs/installation/azwi.html) CLI generates them:
   `azwi jwks --public-keys sa.pub`).
4. Install the azure-workload-identity webhook (Helm chart `workload-identity-webhook`) with your tenant id.
5. Set `kubernetesOidcIssuer` in `prod.bicepparam` to the issuer URL and deploy again.
6. Create the service account the federated credential trusts (`online-shop` in namespace `online-shop`), annotated
   with the identity's client id (the deployment output `appIdentityClientId`):

   ```yaml
   apiVersion: v1
   kind: ServiceAccount
   metadata:
     name: online-shop
     namespace: online-shop
     annotations:
       azure.workload.identity/client-id: <appIdentityClientId>
   ```

7. Pods use that service account and the label `azure.workload.identity/use: "true"`. `DefaultAzureCredential` then
   signs in as the app identity with no secret.

The simpler alternative is an app registration with a client secret or certificate stored as a Kubernetes Secret
(`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`). It needs no public issuer, but the secret lives in the
cluster and expires, so it has to be rotated.

All services share one identity, so each can read every secret in the vault. Split it into one identity per service
(each with its own service account) if that's not acceptable.
