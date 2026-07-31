<#
.SYNOPSIS
  Starts Apex.Api on IIS Express (avoids Visual Studio host issues).
#>
param(
    [int]$Port = 56123,
    [string]$ApiPath = (Join-Path $PSScriptRoot '..\src\API')
)

$ErrorActionPreference = 'Stop'
$iis = Join-Path ${env:ProgramFiles} 'IIS Express\iisexpress.exe'
if (-not (Test-Path $iis)) {
    $iis = Join-Path ${env:ProgramFiles(x86)} 'IIS Express\iisexpress.exe'
}
if (-not (Test-Path $iis)) {
    throw 'IIS Express not found. Install IIS Express or use Visual Studio workload "ASP.NET and web development".'
}

$ApiPath = (Resolve-Path $ApiPath).Path
Write-Host "Starting Apex.Api from $ApiPath on http://localhost:$Port/" -ForegroundColor Cyan
Write-Host "Health: http://localhost:$Port/api/health" -ForegroundColor Green
Write-Host "Press Ctrl+C to stop." -ForegroundColor Yellow

& $iis /path:"$ApiPath" /port:$Port /clr:v4.0
