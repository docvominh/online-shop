// Deploy with --mode Incremental only: Complete mode deletes everything not declared here.
// Secrets someone enters are not declared here (a redeploy would overwrite their values); seed-keyvault.ps1 creates
// their names. Only secrets derived from these resources (the blob connection string) are.
// See README.md for deploy commands.

@allowed(['local', 'prod'])
param environmentName string

@description('Public service account issuer URL of the self-hosted Kubernetes cluster (prod). Empty until it exists: the app identity is created without a federated credential.')
param kubernetesOidcIssuer string = ''

@description('Namespace and service account the services run as; the app identity trusts only this account.')
param kubernetesNamespace string = 'online-shop'
param kubernetesServiceAccount string = 'online-shop'

param location string = resourceGroup().location

var isProd = environmentName == 'prod'

var keyVaultSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var keyVaultSecretsOfficerRoleId = 'b86a8fe4-44ce-4948-aee5-eccb2c155cd7'
var keyVaultCryptoOfficerRoleId = '14b46e9e-c2b7-41b4-b07b-48a6ebf60603'
// get, wrapKey and unwrapKey only.
var keyVaultCryptoServiceEncryptionUserRoleId = 'e147488a-f6f5-4113-8e2d-b22465e65bf6'

// Key Vault
resource keyVault 'Microsoft.KeyVault/vaults@2026-05-15' = {
  name: 'online-shop-kv-${environmentName}'
  location: location
  properties: {
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 90
    // Prod only: once on it can't be turned off, and a deleted vault's name stays taken for 90 days.
    // Losing the KEK means losing every order's customer data.
    enablePurgeProtection: isProd ? true : null
    publicNetworkAccess: 'Enabled'
    sku: {
      family: 'A'
      name: 'standard'
    }
    tenantId: subscription().tenantId
  }
}

// Wraps Order.Api's data keys (docs/EncryptAtRest.md). Created once: a redeploy returns the existing key and never
// adds a version.
resource orderPiiKek 'Microsoft.KeyVault/vaults/keys@2026-05-15' = {
  parent: keyVault
  name: 'order-pii-kek'
  properties: {
    kty: 'RSA'
    keySize: 3072
    keyOps: ['wrapKey', 'unwrapKey']
  }
}

// Whoever deploys manages secrets and keys. Locally, the services use these same rights through `az login`.
resource deployerSecretsOfficer 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, deployer().objectId, keyVaultSecretsOfficerRoleId)
  properties: {
    principalId: deployer().objectId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsOfficerRoleId)
  }
}

resource deployerCryptoOfficer 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: keyVault
  name: guid(keyVault.id, deployer().objectId, keyVaultCryptoOfficerRoleId)
  properties: {
    principalId: deployer().objectId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultCryptoOfficerRoleId)
  }
}

// App identity (prod): the pods sign in as it through Kubernetes workload identity, so no secret is stored.
resource appIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' = if (isProd) {
  name: 'online-shop-app-${environmentName}'
  location: location
}

resource appFederatedCredential 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2024-11-30' = if (isProd && !empty(kubernetesOidcIssuer)) {
  parent: appIdentity
  name: 'kubernetes'
  properties: {
    issuer: kubernetesOidcIssuer
    subject: 'system:serviceaccount:${kubernetesNamespace}:${kubernetesServiceAccount}'
    audiences: ['api://AzureADTokenExchange']
  }
}

resource appSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (isProd) {
  scope: keyVault
  name: guid(keyVault.id, 'online-shop-app', keyVaultSecretsUserRoleId)
  properties: {
    principalId: appIdentity!.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleId)
  }
}

// Scoped to the KEK only, not the whole vault.
resource appKekUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (isProd) {
  scope: orderPiiKek
  name: guid(orderPiiKek.id, 'online-shop-app', keyVaultCryptoServiceEncryptionUserRoleId)
  properties: {
    principalId: appIdentity!.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultCryptoServiceEncryptionUserRoleId)
  }
}

// Storage (prod only; local uses azurite from compose.yaml)
resource storage 'Microsoft.Storage/storageAccounts@2026-06-01' = if (isProd) {
  // Storage account names can't contain hyphens.
  name: 'onlineshop${environmentName}'
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    accessTier: 'Hot'
    // Only containers that ask for it (product) are public.
    allowBlobPublicAccess: true
    allowCrossTenantReplication: false
    // Product.Api connects with a connection string (ConnectionStrings:BlobStorage).
    allowSharedKeyAccess: true
    minimumTlsVersion: 'TLS1_2'
    publicNetworkAccess: 'Enabled'
    supportsHttpsTrafficOnly: true
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2026-06-01' = if (isProd) {
  parent: storage
  name: 'default'
  properties: {
    containerDeleteRetentionPolicy: {
      days: 7
      enabled: true
    }
    deleteRetentionPolicy: {
      allowPermanentDelete: false
      days: 7
      enabled: true
    }
  }
}

// Product images and PDFs, readable by anyone so the Store can show them (BlobFileStorage.Container).
resource productContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2026-06-01' = if (isProd) {
  parent: blobService
  name: 'product'
  properties: {
    publicAccess: 'Blob'
  }
}

// Derived from the account key, so redeploying writes the same value (or the new one after a key rotation).
resource blobConnectionString 'Microsoft.KeyVault/vaults/secrets@2026-05-15' = if (isProd) {
  parent: keyVault
  name: 'Product--ConnectionStrings--BlobStorage'
  properties: {
    value: isProd
      ? 'DefaultEndpointsProtocol=https;AccountName=${storage.name};AccountKey=${storage!.listKeys().keys[0].value};EndpointSuffix=${environment().suffixes.storage}'
      : ''
  }
}

output keyVaultUri string = keyVault.properties.vaultUri
output orderPiiKekId string = orderPiiKek.properties.keyUriWithVersion
output appIdentityClientId string = isProd ? appIdentity!.properties.clientId : ''
// Product.Api's Storage:PublicUrl (no trailing slash).
output storagePublicUrl string = isProd ? 'https://${storage!.name}.blob.${environment().suffixes.storage}' : ''
