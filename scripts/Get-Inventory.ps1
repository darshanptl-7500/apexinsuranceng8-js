<#
.SYNOPSIS
  Counts Apex platform artifacts and writes .work/generation-inventory.json
#>
[CmdletBinding()]
param(
    [string]$Root = '',
    [string]$OutputPath = ''
)

$ErrorActionPreference = 'Stop'
if (-not $Root) {
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    if (-not $scriptDir) { $scriptDir = Join-Path (Get-Location) 'scripts' }
    $Root = (Resolve-Path (Join-Path $scriptDir '..')).Path
}
if (-not $OutputPath) { $OutputPath = Join-Path $Root '.work\generation-inventory.json' }

function Count-Files($pattern, $base) {
    if (-not (Test-Path $base)) { return 0 }
    return @(Get-ChildItem -Path $base -Recurse -File -Filter $pattern -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '\\node_modules\\|\\bower_components\\|\\packages\\|\\bin\\|\\obj\\' }).Count
}

function Count-SqlObjects($pattern, $base) {
    if (-not (Test-Path $base)) { return 0 }
    $count = 0
    Get-ChildItem -Path $base -Recurse -Filter '*.sql' -ErrorAction SilentlyContinue | ForEach-Object {
        $text = Get-Content $_.FullName -Raw -ErrorAction SilentlyContinue
        if ($text) { $count += ([regex]::Matches($text, $pattern, 'IgnoreCase')).Count }
    }
    return $count
}

function Get-SourceStats($bases) {
    $files = 0
    $loc = 0L
    foreach ($base in $bases) {
        if (-not (Test-Path $base)) { continue }
        Get-ChildItem -Path $base -Recurse -File -ErrorAction SilentlyContinue |
            Where-Object {
                $_.Extension -match '\.(cs|js|html|scss|css|sql|json|ps1|md|config)$' -and
                $_.FullName -notmatch '\\node_modules\\|\\bower_components\\|\\packages\\|\\bin\\|\\obj\\|\\dist\\'
            } | ForEach-Object {
                $files++
                try {
                    $loc += @(Get-Content $_.FullName -ErrorAction SilentlyContinue).Count
                } catch {}
            }
    }
    return @{ files = $files; loc = $loc }
}

$web = Join-Path $Root 'src\Web\app'
$api = Join-Path $Root 'src\API'
$db = Join-Path $Root 'database'
$tests = Join-Path $Root 'src\Web\test\spec'
$srcRoot = Join-Path $Root 'src'

$stats = Get-SourceStats @($srcRoot, $db, (Join-Path $Root 'scripts'), (Join-Path $Root 'tools'), (Join-Path $Root 'docs'), (Join-Path $Root 'build'), (Join-Path $Root 'config'))

$inventory = [ordered]@{
    generatedAt = (Get-Date -Format 'o')
    product = 'Apex Commercial Insurance Platform'
    counts = [ordered]@{
        angularControllers = Count-Files '*.controller.js' $web
        angularServices = Count-Files '*.service.js' $web
        angularFactories = Count-Files '*.factory.js' $web
        angularDirectives = Count-Files '*.directive.js' $web
        angularFilters = Count-Files '*.filter.js' $web
        angularTemplates = (Count-Files '*.html' $web) + (Count-Files '*.html' (Join-Path $Root 'src\Web\views'))
        apiControllers = Count-Files '*Controller.cs' $api
        sqlTables = Count-SqlObjects 'CREATE\s+TABLE' $db
        sqlProcedures = (Count-SqlObjects 'CREATE\s+(OR\s+ALTER\s+)?PROCEDURE' $db)
        karmaSpecs = Count-Files '*.spec.js' $tests
        sourceFiles = $stats.files
        approximateLoc = $stats.loc
    }
    targets = [ordered]@{
        sourceFiles = '2000-3000'
        loc = '50000-70000'
        angularControllers = '250+'
        angularServices = '180+'
        apiControllers = '300+'
        sqlTables = '150+'
        sqlProcedures = '300+'
        karmaSpecs = '100+'
    }
}

$dir = Split-Path $OutputPath -Parent
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
$inventory | ConvertTo-Json -Depth 5 | Set-Content -Path $OutputPath -Encoding UTF8
Write-Host "Inventory written to $OutputPath"
$inventory.counts | Format-List
