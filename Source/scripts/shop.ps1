#!/usr/bin/env pwsh
#Requires -Version 7
# Dev commands for the online shop, on macOS, Linux and Windows (PowerShell 7).
#   shop setup            create a git-ignored appsettings.Local.json for every *.Api that has none
#   shop build            build the solution
#   shop migrate [-Seed]  run every *.Database project (-Seed also adds the sample data)
#   shop up               build, then start every *.Api in the background (logs in .shop/logs), with launch profile
#                         "Local" when the project has an appsettings.Local.json, otherwise "http"
#   shop down             stop the services started by `shop up`
#   shop status           show which of them are running, and their /health/ready
#   shop ui up|down|status  the same for the Angular apps in UI/ (ng serve for Store and Admin)
#   shop stripe up        forward Stripe's webhook events to Payment.Api (stripe listen; Ctrl+C stops it)
#   shop keys new|rewrap [local|prod]  create Order.Api's encryption keys, or re-wrap them with the latest version of the
#                         Key Vault key; stored in Key Vault online-shop-kv-<env> (and local: appsettings.Local.json)
param([string]$Command, [switch]$Seed)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
trap { Write-Host $_ -ForegroundColor Red; exit 1 }

$root = Split-Path $PSScriptRoot -Parent   # Source/, where OnlineShop.slnx is
$state = Join-Path $root '.shop'
$logs = Join-Path $state 'logs'
$servicesFile = Join-Path $state 'services.json'
$ui = Join-Path $root 'UI'
$uiAppsFile = Join-Path $state 'ui.json'

function Invoke-Dotnet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

function Get-Projects([string]$Suffix) {
    Get-ChildItem $root -Directory -Filter "*.$Suffix" | Where-Object Name -NotLike "Shared.*" | ForEach-Object { Join-Path $_.FullName "$($_.Name).csproj" } | Where-Object { Test-Path $_ }
}

# The processes recorded in $File by `shop up` or `shop ui up`, with the ones still running marked. A PID only counts
# while it is still $ProcessName, in case the OS reused it.
function Get-Services([string]$File = $servicesFile, [string]$ProcessName = 'dotnet') {
    if (-not (Test-Path $File)) { return @() }
    @(Get-Content $File -Raw | ConvertFrom-Json) | ForEach-Object {
        $process = Get-Process -Id $_.Pid -ErrorAction SilentlyContinue
        $_ | Add-Member -NotePropertyName Running -NotePropertyValue ($null -ne $process -and $process.ProcessName -eq $ProcessName) -PassThru
    }
}

# Starts $Exe so it keeps running after this script and the terminal close; returns its PID.
function Start-Background([string]$Exe, [string[]]$Arguments, [string]$Log, [string]$WorkingDirectory = $root) {
    if ($IsWindows) {
        # Windows hands the files to the process, so the output keeps flowing after pwsh exits.
        return (Start-Process $Exe -ArgumentList $Arguments -WorkingDirectory $WorkingDirectory -WindowStyle Hidden -PassThru `
                -RedirectStandardOutput $Log -RedirectStandardError ($Log -replace '\.log$', '.err.log')).Id
    }

    # On macOS/Linux pwsh would copy the output itself and the process would die with it, so let the shell detach it.
    [int](& /bin/sh -c 'log="$1"; cd "$2" || exit 1; shift 2; nohup "$@" > "$log" 2>&1 < /dev/null & echo $!' sh $Log $WorkingDirectory $Exe @Arguments)
}

# The first capture of $Pattern in the service's log (by default the URL it listens on), or $null.
function Find-InLog($Service, [string]$Pattern = 'Now listening on: (\S+)') {
    $match = Select-String -Path $Service.Log -Pattern $Pattern -ErrorAction SilentlyContinue | Select-Object -First 1
    $match ? $match.Matches[0].Groups[1].Value : $null
}

# Find-InLog once the process prints it, or $null if it exits or times out.
function Wait-Listening($Service, [string]$Pattern = 'Now listening on: (\S+)', [int]$Seconds = 60) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        if ($found = Find-InLog $Service $Pattern) { return $found }
        if (-not (Get-Process -Id $Service.Pid -ErrorAction SilentlyContinue)) { return $null }
        Start-Sleep -Milliseconds 500
    }
    $null
}

# A service's /health/ready (every check: database, message bus, ...) in one word: 'ready', 'degraded: <checks>',
# 'unhealthy: <checks>' (the checks that aren't Healthy), or 'unreachable'.
function Get-Health([string]$Url, [int]$TimeoutSec = 2) {
    try {
        $report = (Invoke-WebRequest "$Url/health/ready" -TimeoutSec $TimeoutSec -SkipHttpErrorCheck).Content | ConvertFrom-Json
        if ($report.status -eq 'Healthy') { return 'ready' }
        "$($report.status.ToLower()): $(@($report.checks | Where-Object status -ne 'Healthy' | ForEach-Object name) -join ', ')"
    }
    catch { 'unreachable' }
}

# Get-Health once the service is ready, or its last answer after $Seconds (the bus takes a moment to connect).
function Wait-Ready([string]$Url, [int]$Seconds = 60) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do {
        $health = Get-Health $Url
        if ($health -eq 'ready') { return $health }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $deadline)
    $health
}

# Kills each running process with its children (ng serve's esbuild workers, dotnet run's app), so nothing keeps a port
# or the build output locked.
function Stop-Services([string]$File, [string]$ProcessName) {
    foreach ($service in Get-Services $File $ProcessName) {
        if ($service.Running) {
            (Get-Process -Id $service.Pid).Kill($true)
            Write-Host "Stopped $($service.Name)"
        }
    }
    Remove-Item $File -ErrorAction SilentlyContinue
}

function Show-Services([string]$File, [string]$ProcessName, [string]$StartCommand) {
    $services = @(Get-Services $File $ProcessName)
    if ($services.Count -eq 0) { Write-Host "Nothing started by ``$StartCommand``."; return }
    # Only `shop up` records a launch profile, and only the APIs have /health/ready; the UI apps have neither.
    $api = $null -ne $services[0].PSObject.Properties['Profile']
    $columns = @('Name', 'Pid') + @($api ? 'Profile' : @()) + @(
        @{ n = 'State'; e = { $_.Running ? 'running' : 'stopped' } }) + @(
        $api ? @{ n = 'Health'; e = { $_.Running ? (Get-Health (Find-InLog $_)) : '' } } : @()) + @(
        @{ n = 'Log'; e = { [IO.Path]::GetRelativePath($root, $_.Log) } })
    $services | Select-Object $columns | Format-Table -AutoSize
}

# shop setup: every *.Api gets an appsettings.Local.json (a copy of its appsettings.Development.json) for machine-only
# settings and keys. The files are git-ignored. A service that issues tokens (a "Jwt" section) gets its own signing key:
# a private key in git would let anyone with the repo sign tokens, admin ones included.
function Invoke-Setup {
    $gitignore = Join-Path (Split-Path $root -Parent) '.gitignore'
    $pattern = 'appsettings.Local.json'
    if (-not (@(Get-Content $gitignore -ErrorAction SilentlyContinue) -contains $pattern)) {
        Add-Content $gitignore "`n### Machine-only settings (shop setup) ###`n$pattern"
        Write-Host "Added $pattern to .gitignore"
    }

    foreach ($project in Get-Projects 'Api') {
        $folder = Split-Path $project
        $local = Join-Path $folder 'appsettings.Local.json'
        $done = @()
        if (-not (Test-Path $local)) {
            Copy-Item (Join-Path $folder 'appsettings.Development.json') $local
            $done += 'created from appsettings.Development.json'
        }

        $settings = Get-Content $local -Raw | ConvertFrom-Json -AsHashtable
        if ($settings.Contains('Jwt') -and -not $settings.Jwt['SigningKey']) {
            $settings.Jwt['SigningKey'] = [Security.Cryptography.RSA]::Create(2048).ExportPkcs8PrivateKeyPem()
            $settings | ConvertTo-Json -Depth 32 | Set-Content $local
            $done += 'new Jwt:SigningKey'
        }

        Write-Host "$(Split-Path $folder -Leaf): $($done ? $done -join ', ' : 'already set up')"
        $empty = @(Get-EmptySettings $settings)
        if ($empty) { Write-Host "  empty in appsettings.Local.json, fill in if needed: $($empty -join ', ')" -ForegroundColor Yellow }
        if ((Select-String -Path $project -Pattern 'Shared.Encryption' -Quiet) -and -not $settings.Contains('Encryption')) {
            Write-Host '  no Encryption keys yet, it won''t start without them: run `shop keys new`' -ForegroundColor Yellow
        }
    }
}

# The settings left as "" (e.g. Stripe:SecretKey), by their configuration path.
function Get-EmptySettings([System.Collections.IDictionary]$Node, [string]$Path = '') {
    foreach ($key in $Node.Keys) {
        $name = $Path ? "${Path}:$key" : $key
        if ($Node[$key] -is [System.Collections.IDictionary]) { Get-EmptySettings $Node[$key] $name }
        elseif ($Node[$key] -is [string] -and $Node[$key] -eq '') { $name }
    }
}

# shop keys new|rewrap [local|prod]: Order.Api's encryption keys (docs/EncryptAtRest.md), wrapped by order-pii-kek in
# Key Vault online-shop-kv-<environment>, as your `az login` or the pipeline's. The wrapped keys are stored as the
# vault's Order--Encryption--* secrets (what prod reads, through KeyVault:Uri) and, for local, in Order.Api's
# appsettings.Local.json, which local development reads. The plain keys never reach a file or a command line.
#   new     makes a data key (v1) and an index key, only when there are none: new keys would make every existing order
#           unreadable, so it is safe to rerun. Local keys that exist in only one place are copied to the other.
#   rewrap  after you create a new version of order-pii-kek: unwraps each key with the version in its KeyId and wraps
#           it with the latest one. The keys themselves don't change, so neither does the database. Local takes the
#           keys from appsettings.Local.json, replacing the vault's copy.
function Invoke-Keys([string]$Action, [string]$Environment = 'local') {
    if ($Action -notin 'new', 'rewrap' -or $Environment -notin 'local', 'prod') { throw 'Usage: shop keys new|rewrap [local|prod]' }
    $vault = "online-shop-kv-$Environment"

    $localFile = Join-Path $root 'Order.Api/appsettings.Local.json'
    $settings = $null
    if ($Environment -eq 'local') {
        if (-not (Test-Path $localFile)) { throw 'Order.Api/appsettings.Local.json is missing. Run `shop setup` first.' }
        $settings = Get-Content $localFile -Raw | ConvertFrom-Json -AsHashtable
    }
    $inSettings = $settings ? $settings['Encryption'] : $null
    $inVault = Get-VaultEncryption $vault
    $encryption = $inSettings ?? $inVault

    if ($Action -eq 'new') {
        if ($inVault -and ($inSettings -or -not $settings)) {
            Write-Host "Order.Api already has Encryption keys for $Environment; nothing to do."
            return
        }
        if ($encryption) {
            Write-Host 'Copied the existing Encryption keys to where they were missing.'
        }
        else {
            $kek = Get-Kek $vault
            $encryption = [ordered]@{
                ActiveVersion = 'v1'
                Keys = [ordered]@{ v1 = New-WrappedKey $kek }
                IndexKey = New-WrappedKey $kek
            }
            Write-Host "New Encryption keys, wrapped with $($kek.Id)."
        }
    }
    else {
        if (-not $encryption) { throw "Order.Api has no Encryption keys for $Environment. Run ``shop keys new $Environment`` first." }
        $kek = Get-Kek $vault
        $entries = @($encryption['Keys'].Values) + $encryption['IndexKey']
        foreach ($entry in $entries | Where-Object { $_['KeyId'] -ne $kek.Id }) {
            $plain = Invoke-KeyOperation $entry['KeyId'] 'unwrapkey' $entry['WrappedKey'] $kek.Token
            $entry['WrappedKey'] = Invoke-KeyOperation $kek.Id 'wrapkey' $plain $kek.Token
            $entry['KeyId'] = $kek.Id
        }
        Write-Host "Encryption keys wrapped with $($kek.Id). Restart Order.Api, then you can disable the older versions of order-pii-kek."
    }

    Set-VaultEncryption $vault $encryption
    Write-Host "  secrets Order--Encryption--* in $vault"
    if ($settings) {
        $settings['Encryption'] = $encryption
        $settings | ConvertTo-Json -Depth 32 | Set-Content $localFile
        Write-Host '  Order.Api/appsettings.Local.json'
    }
}

$encryptionSecret = 'Order--Encryption'

# The latest version of the KEK (its id names the version, which unwrapping needs) and a Key Vault token.
function Get-Kek([string]$Vault) {
    $id = az keyvault key show --vault-name $Vault -n order-pii-kek --query key.kid -o tsv
    if ($LASTEXITCODE -ne 0 -or -not $id) { throw "Could not read order-pii-kek in $Vault. Sign in with ``az login`` as someone with Key Vault Crypto User on it." }
    $token = az account get-access-token --resource https://vault.azure.net --query accessToken -o tsv
    if ($LASTEXITCODE -ne 0) { throw 'Could not get a Key Vault access token (az login).' }
    @{ Id = $id; Token = $token }
}

# wrapkey or unwrapkey with RSA-OAEP-256. Values are base64url both ways, as Encryption:*:WrappedKey stores them, so an
# unwrapped key can go straight back to wrapkey without being decoded.
function Invoke-KeyOperation([string]$KeyId, [string]$Operation, [string]$Value, [string]$Token) {
    (Invoke-RestMethod -Method Post -Uri "$KeyId/${Operation}?api-version=7.4" -Headers @{ Authorization = "Bearer $Token" } `
        -ContentType 'application/json' -Body (@{ alg = 'RSA-OAEP-256'; value = $Value } | ConvertTo-Json -Compress)).value
}

# 32 random bytes wrapped by the KEK, as Encryption:Keys:<version> expects.
function New-WrappedKey($Kek) {
    $key = [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
    try {
        $value = [Convert]::ToBase64String($key).TrimEnd('=').Replace('+', '-').Replace('/', '_')
        [ordered]@{ KeyId = $Kek.Id; WrappedKey = Invoke-KeyOperation $Kek.Id 'wrapkey' $value $Kek.Token }
    }
    finally {
        [Array]::Clear($key)
    }
}

# The Encryption section from the vault's Order--Encryption--* secrets (-- in place of :), or $null if there are none.
function Get-VaultEncryption([string]$Vault) {
    $names = @(az keyvault secret list --vault-name $Vault --query "[?starts_with(name, '$encryptionSecret--')].name" -o tsv)
    if ($LASTEXITCODE -ne 0) { throw "Could not list the secrets in $Vault. Sign in with ``az login`` as someone with Key Vault Secrets Officer on it." }
    if (-not $names) { return $null }

    $encryption = [ordered]@{}
    foreach ($name in $names) {
        $value = az keyvault secret show --vault-name $Vault -n $name --query value -o tsv
        if ($LASTEXITCODE -ne 0) { throw "Could not read the secret $name in $Vault." }
        $path = $name.Substring($encryptionSecret.Length + 2) -split '--'
        $node = $encryption
        foreach ($part in $path | Select-Object -SkipLast 1) {
            if (-not $node.Contains($part)) { $node[$part] = [ordered]@{} }
            $node = $node[$part]
        }
        $node[$path[-1]] = $value
    }
    $encryption
}

# Writes the section as one secret per setting. Wrapped keys are useless without the KEK, so passing them to az is fine.
function Set-VaultEncryption([string]$Vault, [System.Collections.IDictionary]$Node, [string]$Name = $encryptionSecret) {
    # GetEnumerator: on a dictionary, .Keys would return the "Keys" setting, not the dictionary's keys.
    foreach ($setting in $Node.GetEnumerator()) {
        $secret = "$Name--$($setting.Key)"
        if ($setting.Value -is [System.Collections.IDictionary]) {
            Set-VaultEncryption $Vault $setting.Value $secret
            continue
        }
        az keyvault secret set --vault-name $Vault -n $secret --value $setting.Value -o none
        if ($LASTEXITCODE -ne 0) { throw "Could not write the secret $secret to $Vault. It needs Key Vault Secrets Officer." }
    }
}

# shop stripe up: Stripe can't reach localhost, so the Stripe CLI receives the Checkout events and forwards them to
# Payment.Api, signed with the CLI's own secret, which must be Payment.Api's Stripe:WebhookSecret. See docs/Stripe.md.
function Invoke-Stripe([string]$Action) {
    if ($Action -ne 'up') { throw 'Usage: shop stripe up' }
    if (-not (Get-Command stripe -ErrorAction SilentlyContinue)) {
        throw 'The Stripe CLI is missing: https://docs.stripe.com/stripe-cli#install (macOS: brew install stripe/stripe-cli/stripe)'
    }

    $local = Join-Path $root 'Payment.Api/appsettings.Local.json'
    if (-not (Test-Path $local)) { throw 'Payment.Api/appsettings.Local.json is missing. Run `shop setup` first.' }
    $settings = (Get-Content $local -Raw | ConvertFrom-Json -AsHashtable)['Stripe'] ?? @{}
    $apiKey = $settings['SecretKey']
    if ($apiKey -notlike 'sk_test_*') { throw 'Set Stripe:SecretKey in Payment.Api/appsettings.Local.json to a sandbox key (sk_test_...).' }

    $secret = [regex]::Match((& stripe listen --api-key $apiKey --print-secret 2>&1) -join "`n", 'whsec_\w+').Value
    if (-not $secret) { throw 'stripe listen --print-secret returned no secret. Is Stripe:SecretKey valid?' }
    if ($settings['WebhookSecret'] -eq $secret) {
        Write-Host 'Payment.Api Stripe:WebhookSecret matches the Stripe CLI.' -ForegroundColor Green
    }
    else {
        Write-Host "Please update Payment.Api Stripe:WebhookSecret (appsettings.Local.json) with $secret, then restart it (shop down, shop up)." -ForegroundColor Yellow
    }

    $events = 'checkout.session.completed', 'checkout.session.async_payment_succeeded', 'checkout.session.expired', 'checkout.session.async_payment_failed'
    & stripe listen --api-key $apiKey --events ($events -join ',') --forward-to http://localhost:5281/api/stripe/webhook
}

# Angular apps in UI/: every folder with an angular.json and a start script (Store, Admin; not the Shared package).
function Get-UiApps {
    Get-ChildItem $ui -Directory | Where-Object {
        (Test-Path (Join-Path $_.FullName 'angular.json')) -and
        (Get-Content (Join-Path $_.FullName 'package.json') -Raw | ConvertFrom-Json).scripts.PSObject.Properties['start']
    }
}

# shop ui up|down|status
function Invoke-Ui([string]$Action) {
    switch ($Action) {
        'up' {
            if (@(Get-Services $uiAppsFile 'node' | Where-Object Running).Count -gt 0) {
                throw 'The UI apps are already running. Run `shop ui down` first.'
            }
            $ng = Join-Path $ui 'node_modules/@angular/cli/bin/ng.js'
            if (-not (Test-Path $ng)) { throw 'UI dependencies are missing. Run `pnpm install` in UI/.' }
            if (-not (Test-Path (Join-Path $ui '.cert/localhost.pem'))) { throw 'The dev certificate is missing. Run `pnpm cert` in UI/.' }
            New-Item $logs -ItemType Directory -Force | Out-Null

            # node runs ng directly (not through pnpm), so the recorded PID is the dev server itself.
            $apps = foreach ($app in Get-UiApps) {
                $log = Join-Path $logs "$($app.Name).log"
                $processId = Start-Background node '--disable-warning=UnsupportedWarning', $ng, 'serve' $log $app.FullName
                [pscustomobject]@{ Name = $app.Name; Pid = $processId; Log = $log }
            }
            $apps | ConvertTo-Json -AsArray | Set-Content $uiAppsFile

            $failed = $false
            $apps | ForEach-Object {
                # The first build takes a while; ng prints the URL once it is served.
                $url = Wait-Listening $_ 'Local:\s+(https?://\S+)' 180
                $failed = $failed -or -not $url
                [pscustomobject]@{ App = $_.Name; Url = $url ?? 'failed, see log'; Log = [IO.Path]::GetRelativePath($root, $_.Log) }
            } | Format-Table -AutoSize

            if ($failed) {
                Write-Warning 'Some UI apps did not start; see their logs. Is the port already in use?'
                exit 1
            }
        }
        'down' { Stop-Services $uiAppsFile 'node' }
        'status' { Show-Services $uiAppsFile 'node' 'shop ui up' }
        default { throw 'Usage: shop ui up|down|status' }
    }
}

switch ($Command) {
    'setup' {
        Invoke-Setup
    }

    'build' {
        Invoke-Dotnet 'build', (Join-Path $root 'OnlineShop.slnx')
    }

    'migrate' {
        $seedArgs = if ($Seed -or $args -contains '--seed') { '--', '--seed' } else { @() }
        foreach ($project in Get-Projects 'Database') {
            Write-Host "== $(Split-Path $project -LeafBase)" -ForegroundColor Cyan
            Invoke-Dotnet (@('run', '--project', $project) + $seedArgs)
        }
    }

    'up' {
        if (@(Get-Services | Where-Object Running).Count -gt 0) {
            throw 'Services are already running. Run `shop down` first.'
        }

        Invoke-Dotnet 'build', (Join-Path $root 'OnlineShop.slnx')
        New-Item $logs -ItemType Directory -Force | Out-Null

        $services = foreach ($project in Get-Projects 'Api') {
            $name = Split-Path $project -LeafBase
            $log = Join-Path $logs "$name.log"
            # appsettings.Local.json is git-excluded (it holds local keys), so a fresh clone falls back to "http".
            $launchProfile = (Test-Path (Join-Path (Split-Path $project) 'appsettings.Local.json')) ? 'Local' : 'http'
            $processId = Start-Background dotnet 'run', '--no-build', '--launch-profile', $launchProfile, '--project', $project $log
            [pscustomobject]@{ Name = $name; Pid = $processId; Profile = $launchProfile; Log = $log }
        }
        $services | ConvertTo-Json -AsArray | Set-Content $servicesFile

        # Started means listening and ready: /health/ready reaches the database and the message bus.
        $failed = $false
        $services | ForEach-Object {
            $url = Wait-Listening $_
            $health = $url ? (Wait-Ready $url) : ''
            $failed = $failed -or $health -ne 'ready'
            [pscustomobject]@{ Service = $_.Name; Profile = $_.Profile; Url = $url ?? 'failed, see log'; Health = $health; Log = [IO.Path]::GetRelativePath($root, $_.Log) }
        } | Format-Table -AutoSize

        if ($failed) {
            Write-Warning 'Some services did not start or are not ready. Is the database up? docker compose up -d --wait postgres rabbitmq'
            exit 1
        }
    }

    'down' {
        Stop-Services $servicesFile 'dotnet'
    }

    'status' {
        Show-Services $servicesFile 'dotnet' 'shop up'
    }

    'ui' {
        # The action is the next word, e.g. `shop ui up`; unbound arguments land in $args.
        Invoke-Ui ($args | Select-Object -First 1)
    }

    'stripe' {
        Invoke-Stripe ($args | Select-Object -First 1)
    }

    'keys' {
        # e.g. `shop keys new`, `shop keys new prod` or `shop keys rewrap prod`
        Invoke-Keys @args
    }

    default {
        Write-Host @'
Usage: shop <command>
  setup            create a git-ignored appsettings.Local.json for every *.Api that has none (and a token signing key)
  build            build the solution
  migrate [-Seed]  run every *.Database project (-Seed also adds the sample data)
  up               build, then start every *.Api in the background (logs in .shop/logs), launch profile
                   "Local" if the project has an appsettings.Local.json, otherwise "http"
  down             stop the services started by `shop up`
  status           show which of them are running, and their /health/ready
  ui up            start the Angular apps in UI/ (Store, Admin) in the background (logs in .shop/logs)
  ui down          stop them
  ui status        show which of them are running
  stripe up        forward Stripe's webhook events to Payment.Api (stripe listen; Ctrl+C stops it)
  keys new [local|prod]     create Order.Api's encryption keys (only if there are none), wrapped by Key Vault
                            online-shop-kv-<env> (default local); stored as its Order--Encryption--* secrets and, for
                            local, in Order.Api's appsettings.Local.json
  keys rewrap [local|prod]  after a new version of the Key Vault key order-pii-kek: wrap the same keys with it
'@
        exit 1
    }
}
