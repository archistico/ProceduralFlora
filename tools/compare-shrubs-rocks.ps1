[CmdletBinding()]
param([string]$BaselineRoot = '', [switch]$AllViews, [switch]$AllSeeds, [switch]$CheckUnaffected)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($BaselineRoot) {
    $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path
    if ($BaselineRoot -eq $root) { throw 'Baseline must be a separate R05 directory.' }
}
if ($CheckUnaffected -and -not $BaselineRoot) { throw '-CheckUnaffected requires -BaselineRoot.' }
$out = Join-Path $root 'artifacts/shrub-rock-r06'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
Build-Cli $root
if ($BaselineRoot) { Build-Cli $BaselineRoot }
 $cases = @(
    @('RoundedShrub','Round'), @('SpreadingShrub','Spreading'), @('FloweringShrub','Round'),
    @('Boulder','Auto'), @('Pebble','Auto'), @('StratifiedRock','Auto'), @('RockCluster','Auto')
)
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
foreach ($case in $cases) {
    foreach ($seed in $seeds) {
        foreach ($view in $views) {
            if ($BaselineRoot) { $null = Export-Case $BaselineRoot 'R05' $case[0] $case[1] $seed $view }
            $null = Export-Case $root 'R06' $case[0] $case[1] $seed $view
        }
    }
}
if ($CheckUnaffected) {
    $cases = @(
        @('BroadleafTree','Round'), @('BroadleafTree','Irregular'),
        @('ConiferTree','Conical'), @('ConiferTree','Spire'), @('ConiferTree','Tiered'),
        @('PineTree','Umbrella'), @('CypressTree','Auto'), @('PalmTree','Fan'), @('GrassTuft','Auto')
    )
    # Compositions are intentionally excluded: they can contain revised shrubs or rocks.
    $checked = 0
    foreach ($case in $cases) {
        $a = Export-Case $BaselineRoot 'R05' $case[0] $case[1] 'Quercolia ventosa' 'Elevation'
        $b = Export-Case $root 'R06' $case[0] $case[1] 'Quercolia ventosa' 'Elevation'
        foreach ($ext in @('svg','dxf')) {
            if ((Get-FileHash -LiteralPath "$a.$ext").Hash -ne (Get-FileHash -LiteralPath "$b.$ext").Hash) {
                throw "Unexpected difference for $($case[0])/$($case[1]) ($ext)"
            }
            $checked++
        }
    }
    Write-Host "Unaffected exports: $checked/$checked byte-identical"
}
Write-Host "Shrub and rock comparison files: $out"
