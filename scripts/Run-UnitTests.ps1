<#
.SYNOPSIS
  Runs legacy unit tests: MSTest (.NET Framework) and Karma/Jasmine (AngularJS).

.PARAMETER SkipAngular
  Skip Karma runs.

.PARAMETER SkipDotNet
  Skip MSTest.

.PARAMETER WorkbenchOnly
  Run only workbench Karma specs (karma.workbench.conf.js). Default runs the full app suite.
#>
param(
    [switch]$SkipAngular,
    [switch]$SkipDotNet,
    [switch]$WorkbenchOnly
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild not found.' }

if (-not $SkipDotNet) {
    $vstest = & $vswhere -latest -find 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' | Select-Object -First 1
    if (-not $vstest) { throw 'vstest.console.exe not found.' }

    $dotnetProjects = @(
        @{ Name = 'Apex.Business.Tests'; Path = 'tests\Apex.Business.Tests\Apex.Business.Tests.csproj'; Dll = 'tests\Apex.Business.Tests\bin\Debug\Apex.Business.Tests.dll' },
        @{ Name = 'Apex.Api.Tests'; Path = 'tests\Apex.Api.Tests\Apex.Api.Tests.csproj'; Dll = 'tests\Apex.Api.Tests\bin\Debug\Apex.Api.Tests.dll' }
    )

    foreach ($proj in $dotnetProjects) {
        Write-Host ("Building and running {0} (MSTest)..." -f $proj.Name) -ForegroundColor Cyan
        $testProj = Join-Path $root $proj.Path
        & $msbuild $testProj /t:Build /p:Configuration=Debug /v:minimal
        if ($LASTEXITCODE -ne 0) { throw ("{0} build failed." -f $proj.Name) }

        $dll = Join-Path $root $proj.Dll
        & $vstest $dll /Logger:console
        if ($LASTEXITCODE -ne 0) { throw ("{0} run failed." -f $proj.Name) }
    }
}

if (-not $SkipAngular) {
    Push-Location (Join-Path $root 'src\Web')
    try {
        if ($WorkbenchOnly) {
            Write-Host 'Running AngularJS Karma workbench specs...' -ForegroundColor Cyan
            npx --no-install karma start karma.workbench.conf.js --single-run
        }
        else {
            Write-Host 'Running AngularJS Karma full app suite...' -ForegroundColor Cyan
            npx --no-install karma start karma.conf.js --single-run
        }
        if ($LASTEXITCODE -ne 0) { throw 'Karma tests failed.' }
    }
    finally {
        Pop-Location
    }
}

Write-Host 'Unit tests completed.' -ForegroundColor Green
