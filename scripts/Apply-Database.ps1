<#
.SYNOPSIS
    Applies Apex Insurance database schema scripts in order.

.DESCRIPTION
    Executes SQL scripts from database/schema, indexes, views, functions, triggers,
    and procedures folders in numeric prefix order (10 before 100).
    Supports LocalDB/Windows auth or Azure SQL (SQL login).

.PARAMETER ServerInstance
    SQL Server instance name. Default: localhost
    LocalDB: (localdb)\MSSQLLocalDB
    Azure:  tcp:acip-sql-server.database.windows.net,1433

.PARAMETER DatabaseName
    Target database name. Default: ApexInsurance

.PARAMETER SqlUser
    SQL login user (required for Azure SQL). Leave empty for Windows auth.

.PARAMETER SqlPassword
    SQL login password (required when -SqlUser is set).

.PARAMETER SkipCreateDatabase
    Skip 00_create_database.sql (use when the Azure database already exists).

.PARAMETER Recreate
    Drop and recreate the database before applying scripts.
    Do NOT use against production Azure databases.

.EXAMPLE
    .\Apply-Database.ps1 -ServerInstance "(localdb)\MSSQLLocalDB"

.EXAMPLE
    .\Apply-Database.ps1 `
      -ServerInstance "tcp:acip-sql-server.database.windows.net,1433" `
      -DatabaseName "ApexInsurance" `
      -SqlUser "acip-admin" `
      -SqlPassword "YOUR_PASSWORD" `
      -SkipCreateDatabase
#>
[CmdletBinding()]
param(
    [string]$ServerInstance = 'localhost',
    [string]$DatabaseName = 'ApexInsurance',
    [string]$SqlUser = '',
    [string]$SqlPassword = '',
    [string]$SqlCmdPath = '',
    [switch]$SkipCreateDatabase,
    [switch]$Recreate,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptRoot
$dbRoot = Join-Path $projectRoot 'database'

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
        "${env:ProgramFiles}\Microsoft SQL Server\150\Tools\Binn\SQLCMD.EXE",
        "${env:ProgramFiles}\Microsoft SQL Server\140\Tools\Binn\SQLCMD.EXE"
    )
    foreach ($path in $candidates) {
        if (Test-Path $path) { return $path }
    }
    $found = Get-Command sqlcmd -ErrorAction SilentlyContinue
    if ($found) { return $found.Source }
    throw 'sqlcmd not found. Install SQL Server command-line tools or pass -SqlCmdPath.'
}

function Get-SqlCmdBaseArgs {
    param([string]$Database)
    $args = @('-S', $ServerInstance, '-d', $Database, '-b', '-I')
    if ($SqlUser) {
        $args += @('-U', $SqlUser, '-P', $SqlPassword)
    }
    return $args
}

function Get-ScriptSortKey {
    param([System.IO.FileInfo]$File)
    if ($File.BaseName -match '^(\d+)') {
        return [int]$Matches[1]
    }
    return [int]::MaxValue
}

function Invoke-SqlScript {
    param(
        [string]$FilePath,
        [string]$Database
    )
    $relativePath = $FilePath.Substring($dbRoot.Length).TrimStart('\', '/')
    Write-Host "Applying: $relativePath" -ForegroundColor Cyan
    if ($WhatIf) { return }

    $args = (Get-SqlCmdBaseArgs -Database $Database) + @('-i', $FilePath)
    & $sqlcmd @args
    if ($LASTEXITCODE -ne 0) {
        throw "Script failed (exit $LASTEXITCODE): $relativePath"
    }
}

$sqlcmd = Find-SqlCmd
Write-Host "Using sqlcmd: $sqlcmd" -ForegroundColor Green
Write-Host "Server: $ServerInstance | Database: $DatabaseName" -ForegroundColor Green
if ($SqlUser) {
    Write-Host "Auth: SQL login ($SqlUser)" -ForegroundColor Green
} else {
    Write-Host 'Auth: Windows integrated' -ForegroundColor Green
}

if ($Recreate -and -not $WhatIf) {
    if ($ServerInstance -match 'database\.windows\.net') {
        throw 'Refusing -Recreate against Azure SQL. Drop/recreate the database in Azure Portal if needed.'
    }
    Write-Host "Dropping database [$DatabaseName] if it exists..." -ForegroundColor Yellow
    $dropSql = @"
USE master;
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'$DatabaseName')
BEGIN
    ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$DatabaseName];
END
"@
    $dropFile = Join-Path $env:TEMP "apex-drop-$DatabaseName.sql"
    Set-Content -Path $dropFile -Value $dropSql -Encoding UTF8
    $dropArgs = (Get-SqlCmdBaseArgs -Database 'master') + @('-i', $dropFile)
    & $sqlcmd @dropArgs
    if ($LASTEXITCODE -ne 0) { throw 'Database drop failed.' }
    Remove-Item $dropFile -Force -ErrorAction SilentlyContinue
}

$folders = @(
    (Join-Path $dbRoot 'schema'),
    (Join-Path $dbRoot 'indexes'),
    (Join-Path $dbRoot 'views'),
    (Join-Path $dbRoot 'functions'),
    (Join-Path $dbRoot 'triggers'),
    (Join-Path $dbRoot 'procedures')
)

# Create database first (master context) — skip on Azure when DB already exists
$createDbScript = Join-Path $dbRoot 'schema\00_create_database.sql'
if (-not $SkipCreateDatabase -and -not $WhatIf) {
    Write-Host 'Creating database (if not exists)...' -ForegroundColor Cyan
    $createArgs = (Get-SqlCmdBaseArgs -Database 'master') + @('-i', $createDbScript)
    & $sqlcmd @createArgs
    if ($LASTEXITCODE -ne 0) { throw 'Database creation failed.' }
} elseif ($SkipCreateDatabase) {
    Write-Host 'Skipping database create (Azure DB already exists).' -ForegroundColor Yellow
}

foreach ($folder in $folders) {
    if (-not (Test-Path $folder)) {
        Write-Warning "Folder not found, skipping: $folder"
        continue
    }
    $files = Get-ChildItem -Path $folder -Filter '*.sql' |
        Sort-Object @{ Expression = { Get-ScriptSortKey $_ } }, Name
    foreach ($file in $files) {
        if ($file.Name -eq '00_create_database.sql') { continue }
        Invoke-SqlScript -FilePath $file.FullName -Database $DatabaseName
    }
}

Write-Host ''
Write-Host 'Database schema applied successfully.' -ForegroundColor Green
$seedHint = ".\Seed-Database.ps1 -ServerInstance `"$ServerInstance`" -DatabaseName `"$DatabaseName`""
if ($SqlUser) {
    $seedHint += " -SqlUser `"$SqlUser`" -SqlPassword `"YOUR_PASSWORD`""
}
Write-Host "Next: $seedHint -SkipHarness -SkipVolumeExpansion" -ForegroundColor Yellow
