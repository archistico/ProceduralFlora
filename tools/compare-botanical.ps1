[CmdletBinding()]
param([switch]$AllSeeds, [string]$BaselineRoot = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'artifacts/botanical-r10'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
function Export-Case([string]$dir, [string]$revision, [string]$type, [string]$variant, [string]$seed, [string]$view) {
    $safeSeed = $seed.Replace(' ','-')
    $base = Join-Path $out "$type-$variant-$safeSeed-$view-$revision"
    & dotnet run --project (Join-Path $dir $project) -c Release --no-build --no-restore -- --type $type --variant $variant --seed $seed --view $view --azimuth 31 --profile Custom --out "$base.svg" --dxf "$base.dxf" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Generation failed: $base" }
    return $base
}
Build-Cli $root
$cases = @(
    @('Fern','Arching'), @('Fern','Upright'), @('FloweringHerb','Daisy'), @('FloweringHerb','Clustered'),
    @('Agave','OpenRosette'), @('Agave','CompactRosette'), @('Cactus','Columnar'), @('Cactus','Paddle')
)
$seeds = @('Botanica linearis')
if ($AllSeeds) { $seeds += @('Herba sinuosa','Floralia radiata') }
foreach ($case in $cases) {
    foreach ($seed in $seeds) {
        foreach ($view in @('Elevation','Plan','Axonometric')) {
            $null = Export-Case $root 'R10' $case[0] $case[1] $seed $view
        }
    }
}
if ($BaselineRoot) {
    $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path
    if ($BaselineRoot -eq $root) { throw 'Baseline must be a separate R09 directory.' }
    Build-Cli $BaselineRoot
    $legacy = @('BroadleafTree','ConiferTree','PineTree','CypressTree','PalmTree','RoundedShrub','SpreadingShrub',
        'FloweringShrub','GrassTuft','Boulder','Pebble','StratifiedRock','RockCluster','Composition')
    $checked = 0
    foreach ($type in $legacy) {
        $a = Export-Case $BaselineRoot 'R09' $type 'Auto' 'Quercolia ventosa' 'Elevation'
        $b = Export-Case $root 'R10' $type 'Auto' 'Quercolia ventosa' 'Elevation'
        foreach ($ext in @('svg','dxf')) {
            if ((Get-FileHash -LiteralPath "$a.$ext").Hash -ne (Get-FileHash -LiteralPath "$b.$ext").Hash) {
                throw "Unexpected legacy export difference: $type ($ext)"
            }
            $checked++
        }
    }
    Write-Host "Legacy exports: $checked/$checked byte-identical"
}
Write-Host "Botanical comparison files: $out"
