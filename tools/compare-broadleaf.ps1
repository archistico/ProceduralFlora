[CmdletBinding()]
param([string]$BaselineRoot = '', [switch]$AllViews, [switch]$AllSeeds, [switch]$CheckUnaffected)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($BaselineRoot) {
    $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path
    if ($BaselineRoot -eq $root) { throw 'Baseline must be a separate R04 directory.' }
}
if ($CheckUnaffected -and -not $BaselineRoot) { throw '-CheckUnaffected requires -BaselineRoot.' }
$out = Join-Path $root 'artifacts/broadleaf-r05'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
Build-Cli $root
if ($BaselineRoot) { Build-Cli $BaselineRoot }
$variants = @('Round','Oval','Columnar','Spreading','Conical','Umbrella','Weeping','Irregular')
$seeds = @('Quercolia ventosa')
if ($AllSeeds) { $seeds += @('Fagus sinuosa','Salix pendula') }
$views = @('Elevation')
if ($AllViews) { $views = @('Elevation','Plan','Axonometric') }
function Export-Case([string]$dir, [string]$revision, [string]$type, [string]$variant, [string]$seed, [string]$view) {
    $safeSeed = $seed.Replace(' ','-')
    $base = Join-Path $out "$type-$variant-$safeSeed-$view-$revision"
    & dotnet run --project (Join-Path $dir $project) -c Release --no-build --no-restore -- --type $type --variant $variant --seed $seed --view $view --azimuth 0 --outline ContinuousSilhouette --lost 0.5 --out "$base.svg" --dxf "$base.dxf" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Generation failed: $base" }
    return $base
}
foreach ($variant in $variants) {
    foreach ($seed in $seeds) {
        foreach ($view in $views) {
            if ($BaselineRoot) { $null = Export-Case $BaselineRoot 'R04' 'BroadleafTree' $variant $seed $view }
            $null = Export-Case $root 'R05' 'BroadleafTree' $variant $seed $view
        }
    }
}
if ($CheckUnaffected) {
    $cases = @(
        @('ConiferTree','Conical'), @('ConiferTree','Spire'), @('ConiferTree','Tiered'),
        @('PineTree','Umbrella'), @('CypressTree','Auto'), @('RoundedShrub','Round'),
        @('SpreadingShrub','Spreading'), @('FloweringShrub','Round'), @('PalmTree','Fan'),
        @('GrassTuft','Auto'), @('Boulder','Auto'), @('Pebble','Auto'), @('StratifiedRock','Auto'), @('RockCluster','Auto')
    )
    # Compositions are intentionally excluded: they can contain broadleaf trees.
    $checked = 0
    foreach ($case in $cases) {
        $a = Export-Case $BaselineRoot 'R04' $case[0] $case[1] 'Quercolia ventosa' 'Elevation'
        $b = Export-Case $root 'R05' $case[0] $case[1] 'Quercolia ventosa' 'Elevation'
        foreach ($ext in @('svg','dxf')) {
            if ((Get-FileHash -LiteralPath "$a.$ext").Hash -ne (Get-FileHash -LiteralPath "$b.$ext").Hash) {
                throw "Unexpected difference for $($case[0])/$($case[1]) ($ext)"
            }
            $checked++
        }
    }
    Write-Host "Unaffected exports: $checked/$checked byte-identical"
}
Write-Host "Broadleaf comparison files: $out"
