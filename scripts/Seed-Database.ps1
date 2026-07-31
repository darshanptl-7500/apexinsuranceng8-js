<#
.SYNOPSIS
    Runs Apex Insurance database seed scripts.

.DESCRIPTION
    Executes seed scripts in order: reference data, users, volume harness.
    Supports LocalDB/Windows auth or Azure SQL (SQL login).

.PARAMETER ServerInstance
    SQL Server instance name. Default: localhost
    Azure: tcp:acip-sql-server.database.windows.net,1433

.PARAMETER DatabaseName
    Target database name. Default: ApexInsurance

.PARAMETER SqlUser
    SQL login user (required for Azure SQL). Leave empty for Windows auth.

.PARAMETER SqlPassword
    SQL login password (required when -SqlUser is set).

.PARAMETER SkipHarness
    Skip the volume seed harness (02_seed_harness.sql).

.PARAMETER SkipVolumeExpansion
    Skip 03_volume_expansion.sql (large LocalDB volume fill).

.EXAMPLE
    .\Seed-Database.ps1 -SkipHarness -SkipVolumeExpansion

.EXAMPLE
    .\Seed-Database.ps1 `
      -ServerInstance "tcp:acip-sql-server.database.windows.net,1433" `
      -SqlUser "acip-admin" `
      -SqlPassword "YOUR_PASSWORD" `
      -SkipHarness `
      -SkipVolumeExpansion
#>
[CmdletBinding()]
param(
    [string]$ServerInstance = 'localhost',
    [string]$DatabaseName = 'ApexInsurance',
    [string]$SqlUser = '',
    [string]$SqlPassword = '',
    [string]$SqlCmdPath = '',
    [switch]$SkipHarness,
    [switch]$SkipVolumeExpansion,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptRoot
$seedRoot = Join-Path $projectRoot 'database\seed'

if ($SqlUser -and -not $SqlPassword) {
    throw 'SqlPassword is required when SqlUser is provided.'
}
if ($SqlPassword -and -not $SqlUser) {
    throw 'SqlUser is required when SqlPassword is provided.'
}

function Find-SqlCmd {
    if ($SqlCmdPath -and (Test-Path $SqlCmdPath)) { return $SqlCmdPath }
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

function Invoke-SeedScript {
    param([string]$FilePath)
    $name = Split-Path $FilePath -Leaf
    Write-Host "Seeding: $name" -ForegroundColor Cyan
    if ($WhatIf) { return }
    $args = @('-S', $ServerInstance, '-d', $DatabaseName, '-b', '-I', '-i', $FilePath)
    if ($SqlUser) {
        $args += @('-U', $SqlUser, '-P', $SqlPassword)
    }
    & $sqlcmd @args
    if ($LASTEXITCODE -ne 0) { throw "Seed script failed: $name" }
}

$sqlcmd = Find-SqlCmd
Write-Host "Using sqlcmd: $sqlcmd" -ForegroundColor Green
Write-Host "Server: $ServerInstance | Database: $DatabaseName" -ForegroundColor Green
if ($SqlUser) {
    Write-Host "Auth: SQL login ($SqlUser)" -ForegroundColor Green
}

$scripts = @(
    (Join-Path $seedRoot '00_reference_data.sql'),
    (Join-Path $seedRoot '01_users.sql')
)

if (-not $SkipHarness) {
    $scripts += (Join-Path $seedRoot '02_seed_harness.sql')
}

if (-not $SkipVolumeExpansion) {
    Write-Host 'Note: 03_volume_expansion.sql can take several minutes on LocalDB.' -ForegroundColor Yellow
    Write-Host '      Pass -SkipVolumeExpansion to skip it (Phase 1 harness data is enough to run the app).' -ForegroundColor Yellow
    $volume = Join-Path $seedRoot '03_volume_expansion.sql'
    if (Test-Path $volume) {
        $scripts += $volume
    }
}

# Always apply underwriting sample queue after core seeds
$scripts += (Join-Path $seedRoot '04_submissions.sql')
$scripts += (Join-Path $seedRoot '05_workflow_tasks.sql')
$scripts += (Join-Path $seedRoot '06_role_permissions.sql')
$scripts += (Join-Path $seedRoot '07_uw_doc_enhancements.sql')
$scripts += (Join-Path $seedRoot '08_billing_payments_sample.sql')
$scripts += (Join-Path $seedRoot '17_workbench_workspace.sql')
$scripts += (Join-Path $seedRoot '18_reporting_platform.sql')

foreach ($script in $scripts) {
    if (-not (Test-Path $script)) {
        throw "Seed script not found: $script"
    }
    Invoke-SeedScript -FilePath $script
}

Write-Host ''
Write-Host 'Database seed completed successfully.' -ForegroundColor Green
