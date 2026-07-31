<#
.SYNOPSIS
    Builds Apex.Api (Release) and creates artifacts\acip-api.zip.
    Optionally deploys that zip to Azure App Service when -Deploy is passed.

.DESCRIPTION
    Default behavior (no switches): restore → MSBuild file-system publish → zip.
    Azure CLI and App Service names are NOT required unless you pass -Deploy.

    Requires Windows + MSBuild (.NET Framework 4.7.2) + NuGet.
    Does NOT work on macOS.

.EXAMPLE
    # Build + zip only (no Azure)
    .\Deploy-Api-AzureZip.ps1

.EXAMPLE
    # Build + zip + deploy
    .\Deploy-Api-AzureZip.ps1 -Deploy -WebAppName acip-api -ResourceGroup rg-sql-db
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$PublishDir = '',
    [string]$ZipPath = '',

    # Opt-in Azure deploy (off by default)
    [switch]$Deploy,
    [string]$WebAppName = '',
    [string]$ResourceGroup = ''
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptRoot
$apiProj = Join-Path $projectRoot 'src\API\Apex.Api.csproj'
$sln = Join-Path $projectRoot 'ApexInsurance.sln'

if ($PSVersionTable.PSEdition -eq 'Core' -and -not $IsWindows) {
    throw 'This script must run on Windows (MSBuild for .NET Framework).'
}

if (-not (Test-Path $apiProj)) {
    throw "API project not found: $apiProj"
}

if ($Deploy) {
    if (-not $WebAppName) { $WebAppName = 'acip-api' }
    if (-not $ResourceGroup) { $ResourceGroup = 'rg-sql-db' }
}

function Find-MsBuild {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($msbuild) { return $msbuild }
    }
    $fallback = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    if (Test-Path $fallback) { return $fallback }
    throw 'MSBuild not found. Install Visual Studio Build Tools (ASP.NET workload).'
}

function Find-NuGet {
    $local = Join-Path $projectRoot 'tools\nuget.exe'
    if (Test-Path $local) { return $local }
    $local2 = Join-Path $projectRoot '.tools\nuget.exe'
    if (Test-Path $local2) { return $local2 }
    $found = Get-Command nuget -ErrorAction SilentlyContinue
    if ($found) { return $found.Source }
    throw 'nuget.exe not found. Place it in tools\nuget.exe or install NuGet CLI.'
}

if (-not $PublishDir) {
    $PublishDir = Join-Path $projectRoot 'artifacts\api-publish'
}
if (-not $ZipPath) {
    $ZipPath = Join-Path $projectRoot 'artifacts\acip-api.zip'
}

$msbuild = Find-MsBuild
$nuget = Find-NuGet
Write-Host "MSBuild: $msbuild" -ForegroundColor Cyan
Write-Host "NuGet:   $nuget" -ForegroundColor Cyan

Write-Host 'Restoring NuGet packages...' -ForegroundColor Cyan
& $nuget restore $sln
if ($LASTEXITCODE -ne 0) { throw 'nuget restore failed.' }

if (Test-Path $PublishDir) {
    Remove-Item $PublishDir -Recurse -Force
}
New-Item -ItemType Directory -Path $PublishDir -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path $ZipPath) -Force | Out-Null

Write-Host "Publishing to $PublishDir ..." -ForegroundColor Cyan
& $msbuild $apiProj `
    /p:Configuration=$Configuration `
    /p:Platform=AnyCPU `
    /p:DeployOnBuild=true `
    /p:WebPublishMethod=FileSystem `
    /p:PublishUrl=$PublishDir `
    /p:DeleteExistingFiles=True `
    /p:PrecompileBeforePublish=false `
    /v:minimal `
    /nologo

if ($LASTEXITCODE -ne 0) { throw 'MSBuild publish failed.' }

if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }

Write-Host "Creating zip: $ZipPath" -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $PublishDir '*') -DestinationPath $ZipPath -Force

Write-Host ''
Write-Host "Build + zip completed." -ForegroundColor Green
Write-Host "Zip: $ZipPath" -ForegroundColor Green

if (-not $Deploy) {
    Write-Host ''
    Write-Host 'Azure deploy skipped (default). To deploy later:' -ForegroundColor Yellow
    Write-Host "  .\scripts\Deploy-Api-AzureZip.ps1 -Deploy -WebAppName acip-api -ResourceGroup rg-sql-db" -ForegroundColor Yellow
    Write-Host 'Or deploy an existing zip:' -ForegroundColor Yellow
    Write-Host "  az webapp deploy --resource-group rg-sql-db --name acip-api --src-path `"$ZipPath`" --type zip --clean true" -ForegroundColor Yellow
    exit 0
}

$az = Get-Command az -ErrorAction SilentlyContinue
if (-not $az) {
    throw 'Azure CLI (az) not found. Install from https://aka.ms/installazurecliwindows (only needed with -Deploy).'
}

Write-Host ''
Write-Host "Deploying zip to $WebAppName ($ResourceGroup)..." -ForegroundColor Cyan
az webapp deploy `
    --resource-group $ResourceGroup `
    --name $WebAppName `
    --src-path $ZipPath `
    --type zip `
    --clean true

if ($LASTEXITCODE -ne 0) { throw 'az webapp deploy failed.' }

Write-Host ''
Write-Host 'Deploy completed.' -ForegroundColor Green
Write-Host "Health: https://$WebAppName.azurewebsites.net/api/health" -ForegroundColor Green
