param(
    [ValidateSet('Debug','Release')]
    [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
Write-Host '=== Apex CI Build ===' -ForegroundColor Cyan

& (Join-Path $root 'build\build.ps1') -Configuration $Configuration
if ($LASTEXITCODE -ne 0) { throw 'MSBuild failed' }

$webRoot = Join-Path $root 'src\Web'
if (Test-Path (Join-Path $webRoot 'package.json')) {
    Push-Location $webRoot
    if (-not (Test-Path 'node_modules')) { npm install --no-audit --no-fund }
    if (Test-Path 'node_modules\.bin\gulp.cmd') { & .\node_modules\.bin\gulp.cmd build }
    Pop-Location
}

& (Join-Path $root 'scripts\Get-Inventory.ps1')
Write-Host 'CI build completed.' -ForegroundColor Green