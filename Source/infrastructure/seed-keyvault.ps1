# Creates any missing secret names with an empty value. Existing secrets are never overwritten.
param(
    [Parameter(Mandatory)]
    [string]$VaultName
)

$ErrorActionPreference = 'Stop'

# <Service>--<config key>, with -- in place of : (Key Vault names allow only letters, digits and -).
# Each service loads the secrets under its own prefix plus Shared--, with the prefix removed, so
# Order--ConnectionStrings--Database becomes ConnectionStrings:Database in Order.Api only.
$names = @(
    'Shared--ConnectionStrings--RabbitMQ'
    'Identity--ConnectionStrings--Database'
    'Identity--Jwt--SigningKey'
    'Product--ConnectionStrings--Database'
    'Product--ConnectionStrings--BlobStorage'
    'Inventory--ConnectionStrings--Database'
    'Order--ConnectionStrings--Database'
    'Payment--ConnectionStrings--Database'
    'Payment--Stripe--SecretKey'
    'Payment--Stripe--WebhookSecret'
)

# Stop if this fails: an empty list would make every secret look missing.
$existing = @(az keyvault secret list --vault-name $VaultName --query '[].name' -o tsv)
if ($LASTEXITCODE -ne 0) {
    throw "Could not list secrets in $VaultName. If the vault was just deployed, wait a few minutes for the role to apply and retry."
}

function Set-Secret([string]$Name, [string]$Value) {
    # A body file is used because PowerShell 5.1 drops empty arguments passed to az.
    $body = New-TemporaryFile
    try {
        [IO.File]::WriteAllText($body.FullName, (@{ value = $Value } | ConvertTo-Json -Compress))
        az rest --method put `
            --url "https://$VaultName.vault.azure.net/secrets/${Name}?api-version=7.4" `
            --resource 'https://vault.azure.net' `
            --headers 'Content-Type=application/json' `
            --body "@$($body.FullName)" `
            --output none 2>$null
        return $LASTEXITCODE -eq 0
    }
    finally {
        Remove-Item $body.FullName
    }
}

foreach ($name in $names) {
    if ($existing -contains $name) {
        Write-Output "exists    $name"
    }
    elseif (Set-Secret $name '') {
        Write-Output "created   $name"
    }
    elseif (Set-Secret $name 'CHANGE_ME') {
        Write-Output "CHANGE_ME $name (Azure rejected an empty value)"
    }
    else {
        throw "Could not create $name in $VaultName."
    }
}
