[CmdletBinding()]
param([string]$BaselineRoot = '', [switch]$AllViews)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($BaselineRoot) {
    $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path
    if ($BaselineRoot -eq $root) { throw 'Baseline must be a separate R03 directory.' }
}
$out = Join-Path $root 'artifacts/geometry-r04'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
Build-Cli $root
if ($BaselineRoot) { Build-Cli $BaselineRoot }
$cases = @(
    @{ Type = 'BroadleafTree'; Variant = 'Round'; Seed = 'Quercolia ventosa' },
    @{ Type = 'ConiferTree'; Variant = 'Conical'; Seed = 'Picea varia' },
    @{ Type = 'ConiferTree'; Variant = 'Tiered'; Seed = 'Cedrus umbrata' },
    @{ Type = 'PalmTree'; Variant = 'Fan'; Seed = 'Palma varia' },
    @{ Type = 'Boulder'; Variant = 'Auto'; Seed = 'Saxum asperum' },
    @{ Type = 'Composition'; Variant = 'Auto'; Seed = 'Hortus amoenus' }
)
$views = @('Elevation')
if ($AllViews) { $views = @('Elevation','Plan','Axonometric') }
function Export-Case([string]$dir, [string]$revision, [hashtable]$case, [string]$view) {
    $type = $case.Type; $variant = $case.Variant; $seed = $case.Seed
    $base = Join-Path $out "$type-$variant-$view-$revision"
    & dotnet run --project (Join-Path $dir $project) -c Release --no-build --no-restore -- --type $type --variant $variant --seed $seed --view $view --azimuth 0 --outline ContinuousSilhouette --lost 0.5 --out "$base.svg" --dxf "$base.dxf"
    if ($LASTEXITCODE -ne 0) { throw "Generation failed: $base" }
}
foreach ($case in $cases) {
    foreach ($view in $views) {
        if ($BaselineRoot) { Export-Case $BaselineRoot 'R03' $case $view }
        Export-Case $root 'R04' $case $view
    }
}
Write-Host "Geometry comparison files: $out"
