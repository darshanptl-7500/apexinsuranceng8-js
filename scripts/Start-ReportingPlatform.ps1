<#
.SYNOPSIS
    Applies reporting schema/seed, builds and starts the ACIP Reporting Platform against native RabbitMQ.

.DESCRIPTION
    Does NOT use Docker. Expects Windows RabbitMQ service on localhost:5672.
    Starts Reporting API (:56124) and Worker in separate windows.

.EXAMPLE
    .\scripts\Start-ReportingPlatform.ps1
#>
[CmdletBinding()]
param(
    [string]$ServerInstance = '(localdb)\MSSQLLocalDB',
    [string]$DatabaseName = 'ApexInsurance',
    [switch]$SkipDatabase,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

Write-Host '=== ACIP Reporting Platform (native RabbitMQ) ===' -ForegroundColor Cyan

$svc = Get-Service -Name RabbitMQ -ErrorAction SilentlyContinue
if (-not $svc) {
    Write-Host 'RabbitMQ Windows service not found. Install RabbitMQ for Windows, then re-run.' -ForegroundColor Red
    exit 1
}
if ($svc.Status -ne 'Running') {
    Write-Host 'Starting RabbitMQ service...' -ForegroundColor Yellow
    Start-Service RabbitMQ
}
Write-Host ("RabbitMQ service: {0}" -f (Get-Service RabbitMQ).Status) -ForegroundColor Green

function Find-SqlCmd {
    $candidates = @(
        "${env:ProgramFiles}\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE",
        "${env:ProgramFiles(x86)}\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE",
        "${env:ProgramFiles}\Microsoft SQL Server\150\Tools\Binn\SQLCMD.EXE"
    )
    foreach ($path in $candidates) {
        if (Test-Path $path) { return $path }
    }
    $found = Get-Command sqlcmd -ErrorAction SilentlyContinue
    if ($found) { return $found.Source }
    throw 'sqlcmd not found.'
}

if (-not $SkipDatabase) {
    $sqlcmd = Find-SqlCmd
    $schema = Join-Path $root 'database\schema\140_reporting_platform.sql'
    $seed = Join-Path $root 'database\seed\18_reporting_platform.sql'
    Write-Host "Applying $schema" -ForegroundColor Cyan
    & $sqlcmd -S $ServerInstance -d $DatabaseName -b -i $schema -I
    if ($LASTEXITCODE -ne 0) { throw 'Schema apply failed' }
    Write-Host "Seeding $seed" -ForegroundColor Cyan
    & $sqlcmd -S $ServerInstance -d $DatabaseName -b -i $seed -I
    if ($LASTEXITCODE -ne 0) { throw 'Seed failed' }
}

function Find-MSBuild {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' 2>$null |
            Where-Object { $_ -and (Test-Path $_) -and ($_ -like '*MSBuild.exe') } |
            Select-Object -First 1
        if ($found) { return $found }
    }

    $candidates = @(
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles}\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe"
    )
    foreach ($path in $candidates) {
        if (Test-Path $path) { return $path }
    }

    $cmd = Get-Command msbuild -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

if (-not $SkipBuild) {
    $msbuild = Find-MSBuild
    if (-not $msbuild) { throw 'MSBuild not found. Install Visual Studio Build Tools or run with -SkipBuild if already built.' }
    Write-Host "Using MSBuild: $msbuild" -ForegroundColor Green

    $projects = @(
        (Join-Path $root 'src\Reporting\Apex.Reporting.Core\Apex.Reporting.Core.csproj'),
        (Join-Path $root 'src\Reporting\Apex.Reporting.Api\Apex.Reporting.Api.csproj'),
        (Join-Path $root 'src\Reporting\Apex.Reporting.Worker\Apex.Reporting.Worker.csproj')
    )
    foreach ($proj in $projects) {
        Write-Host "Building $proj" -ForegroundColor Cyan
        & $msbuild $proj /t:Build /p:Configuration=Debug /v:m
        if ($LASTEXITCODE -ne 0) { throw "Build failed: $proj" }
    }
}

$apiExe = Join-Path $root 'src\Reporting\Apex.Reporting.Api\bin\Debug\Apex.Reporting.Api.exe'
$workerExe = Join-Path $root 'src\Reporting\Apex.Reporting.Worker\bin\Debug\Apex.Reporting.Worker.exe'
if (-not (Test-Path $apiExe)) { throw "Missing $apiExe" }
if (-not (Test-Path $workerExe)) { throw "Missing $workerExe" }

Start-Process -FilePath $apiExe -WorkingDirectory (Split-Path $apiExe)
Start-Sleep -Seconds 1
Start-Process -FilePath $workerExe -WorkingDirectory (Split-Path $workerExe)

Write-Host ''
Write-Host 'Reporting API:    http://localhost:56124/' -ForegroundColor Green
Write-Host 'RabbitMQ mgmt:    http://localhost:15672/ (guest/guest)' -ForegroundColor Green
Write-Host 'ACIP sidebar:     Reporting Platform (opens portal in new tab)' -ForegroundColor Green
Write-Host ''
Write-Host 'Flow: Generate in portal → RabbitMQ q.reports.generate → Worker → /api/internal/ingest → ACIP data report' -ForegroundColor Yellow
