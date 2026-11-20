#!/usr/bin/env pwsh
#Requires -Version 7
# Dev commands for the online shop, on macOS, Linux and Windows (PowerShell 7).
#   shop build            build the solution
#   shop migrate [-Seed]  run every *.Database project (-Seed also adds the sample data)
#   shop up               build, then start every *.Api in the background (logs in .shop/logs)
#   shop down             stop the services started by `shop up`
#   shop status           show which of them are running
param([string]$Command, [switch]$Seed)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
trap { Write-Host $_ -ForegroundColor Red; exit 1 }

$root = Split-Path $PSScriptRoot -Parent   # Source/, where OnlineShop.slnx is
$state = Join-Path $root '.shop'
$logs = Join-Path $state 'logs'
$servicesFile = Join-Path $state 'services.json'

function Invoke-Dotnet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

function Get-Projects([string]$Suffix) {
    Get-ChildItem $root -Directory -Filter "*.$Suffix" | Where-Object Name -NotLike "Shared.*" | ForEach-Object { Join-Path $_.FullName "$($_.Name).csproj" } | Where-Object { Test-Path $_ }
}

# The services recorded by `shop up`, with the ones still running marked. A PID only counts while it is still dotnet,
# in case the OS reused it.
function Get-Services {
    if (-not (Test-Path $servicesFile)) { return @() }
    @(Get-Content $servicesFile -Raw | ConvertFrom-Json) | ForEach-Object {
        $process = Get-Process -Id $_.Pid -ErrorAction SilentlyContinue
        $_ | Add-Member -NotePropertyName Running -NotePropertyValue ($null -ne $process -and $process.ProcessName -eq 'dotnet') -PassThru
    }
}

# Starts `dotnet run` so it keeps running after this script and the terminal close; returns its PID.
function Start-Background([string]$Project, [string]$Log) {
    $arguments = 'run', '--no-build', '--launch-profile', 'http', '--project', $Project

    if ($IsWindows) {
        # Windows hands the files to the process, so the output keeps flowing after pwsh exits.
        return (Start-Process dotnet -ArgumentList $arguments -WindowStyle Hidden -PassThru `
                -RedirectStandardOutput $Log -RedirectStandardError ($Log -replace '\.log$', '.err.log')).Id
    }

    # On macOS/Linux pwsh would copy the output itself and the service would die with it, so let the shell detach it.
    [int](& /bin/sh -c 'log="$1"; shift; nohup "$@" > "$log" 2>&1 < /dev/null & echo $!' sh $Log dotnet @arguments)
}

function Wait-Listening($Service, [int]$Seconds = 60) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $match = Select-String -Path $Service.Log -Pattern 'Now listening on: (\S+)' -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($match) { return $match.Matches[0].Groups[1].Value }
        if (-not (Get-Process -Id $Service.Pid -ErrorAction SilentlyContinue)) { return $null }
        Start-Sleep -Milliseconds 500
    }
    $null
}

switch ($Command) {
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
            [pscustomobject]@{ Name = $name; Pid = Start-Background $project $log; Log = $log }
        }
        $services | ConvertTo-Json -AsArray | Set-Content $servicesFile

        $failed = $false
        $services | ForEach-Object {
            $url = Wait-Listening $_
            $failed = $failed -or -not $url
            [pscustomobject]@{ Service = $_.Name; Url = $url ?? 'failed, see log'; Log = [IO.Path]::GetRelativePath($root, $_.Log) }
        } | Format-Table -AutoSize

        if ($failed) {
            Write-Warning 'Some services did not start. Is the database up? docker compose up -d --wait postgres rabbitmq'
            exit 1
        }
    }

    'down' {
        foreach ($service in Get-Services) {
            if ($service.Running) {
                (Get-Process -Id $service.Pid).Kill($true)
                Write-Host "Stopped $($service.Name)"
            }
        }
        Remove-Item $servicesFile -ErrorAction SilentlyContinue
    }

    'status' {
        $services = @(Get-Services)
        if ($services.Count -eq 0) { Write-Host 'Nothing started by `shop up`.'; break }
        $services | Select-Object Name, Pid, @{ n = 'State'; e = { $_.Running ? 'running' : 'stopped' } },
            @{ n = 'Log'; e = { [IO.Path]::GetRelativePath($root, $_.Log) } } | Format-Table -AutoSize
    }

    default {
        Write-Host @'
Usage: shop <command>
  build            build the solution
  migrate [-Seed]  run every *.Database project (-Seed also adds the sample data)
  up               build, then start every *.Api in the background (logs in .shop/logs)
  down             stop the services started by `shop up`
  status           show which of them are running
'@
        exit 1
    }
}
