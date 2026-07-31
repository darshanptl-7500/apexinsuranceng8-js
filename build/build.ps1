param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",

    [string]$SolutionPath = (Join-Path $PSScriptRoot "..\ApexInsurance.sln")
)

$ErrorActionPreference = "Stop"

function Find-MsBuild {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($msbuild) { return $msbuild }
    }

    $fallback = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    if (Test-Path $fallback) { return $fallback }

    throw "MSBuild not found. Install Visual Studio Build Tools or run from a Developer Command Prompt."
}

$msbuildPath = Find-MsBuild
Write-Host "Using MSBuild: $msbuildPath" -ForegroundColor Cyan
Write-Host "Building $SolutionPath ($Configuration)..." -ForegroundColor Cyan

& $msbuildPath $SolutionPath `
    /p:Configuration=$Configuration `
    /p:Platform="Any CPU" `
    /m `
    /v:minimal

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded." -ForegroundColor Green
