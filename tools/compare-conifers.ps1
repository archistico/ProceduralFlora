[CmdletBinding()]
param([string]$BaselineRoot = '', [switch]$AllViews)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($BaselineRoot) { $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path }
$out = Join-Path $root 'artifacts/conifers-r04'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
Build-Cli $root
if ($BaselineRoot) { Build-Cli $BaselineRoot }
$variants = @('Conical','Spire','Tiered')
$seeds = @('Cedrus umbrata','Picea varia','Abies pendula')
$views = @('Elevation')
if ($AllViews) { $views = @('Elevation','Plan','Axonometric') }
function Export-Case([string]$dir, [string]$revision, [string]$variant, [string]$seed, [string]$view) {
    $safeSeed = $seed.Replace(' ','-')
    $base = Join-Path $out "$variant-$safeSeed-$view-$revision"
    & dotnet run --project (Join-Path $dir $project) -c Release --no-build --no-restore -- --type ConiferTree --variant $variant --seed $seed --view $view --azimuth 0 --outline ContinuousSilhouette --lost 0.5 --out "$base.svg" --dxf "$base.dxf"
    if ($LASTEXITCODE -ne 0) { throw "Generation failed: $base" }
}
foreach ($variant in $variants) {
    foreach ($seed in $seeds) {
        foreach ($view in $views) {
            if ($BaselineRoot) { Export-Case $BaselineRoot 'R02' $variant $seed $view }
            Export-Case $root 'R04' $variant $seed $view
        }
    }
}
Write-Host "Conifer comparison files: $out"
