[CmdletBinding()]
param([string]$BaselineRoot = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
$out = Join-Path $root 'artifacts/export-profiles-r09'
New-Item -ItemType Directory -Force -Path $out | Out-Null
if ($BaselineRoot) {
    $BaselineRoot = (Resolve-Path -LiteralPath $BaselineRoot).Path
    if ($BaselineRoot -eq $root) { throw 'Baseline must be a separate R08 directory.' }
}
function Build-Cli([string]$dir) {
    & dotnet build (Join-Path $dir $project) -c Release
    if ($LASTEXITCODE -ne 0) { throw "CLI build failed: $dir" }
}
Build-Cli $root
if ($BaselineRoot) { Build-Cli $BaselineRoot }
$cases = @(@('BroadleafTree','Round'), @('ConiferTree','Tiered'), @('Pebble','Auto'))
$checked = 0
foreach ($case in $cases) {
    $type = $case[0]; $variant = $case[1]
    foreach ($profile in @('Custom','Cad','Plotter','Illustration','ArchitecturalPlate')) {
        $base = Join-Path $out "$type-$variant-$profile"
        & dotnet run --project (Join-Path $root $project) -c Release --no-build --no-restore -- --type $type --variant $variant --seed 'Quercolia ventosa' --view Elevation --profile $profile --out "$base.svg" --dxf "$base.dxf"
        if ($LASTEXITCODE -ne 0) { throw "Export failed: $base" }
    }
    if ($BaselineRoot) {
        $base = Join-Path $out "$type-$variant-R08"
        $current = Join-Path $out "$type-$variant-Custom"
        & dotnet run --project (Join-Path $BaselineRoot $project) -c Release --no-build --no-restore -- --type $type --variant $variant --seed 'Quercolia ventosa' --view Elevation --out "$base.svg" --dxf "$base.dxf"
        if ($LASTEXITCODE -ne 0) { throw "Baseline export failed: $base" }
        foreach ($ext in @('svg','dxf')) {
            if ((Get-FileHash -LiteralPath "$base.$ext").Hash -ne (Get-FileHash -LiteralPath "$current.$ext").Hash) { throw "Custom differs from R08: $type $ext" }
            $checked++
        }
    }
}
foreach ($scale in @(50,100)) {
    $base = Join-Path $out "Pebble-Cad-A4-1-$scale"
    & dotnet run --project (Join-Path $root $project) -c Release --no-build --no-restore -- --type Pebble --variant Auto --seed 'Quercolia ventosa' --profile Cad --paper A4 --scale $scale --out "$base.svg" --dxf "$base.dxf"
    if ($LASTEXITCODE -ne 0) { throw "Fixed scale export failed: $base" }
}
$a = Join-Path $out 'Pebble-Cad-A4-1-50.dxf'; $b = Join-Path $out 'Pebble-Cad-A4-1-100.dxf'
if ((Get-FileHash -LiteralPath $a).Hash -ne (Get-FileHash -LiteralPath $b).Hash) { throw 'DXF changed with SVG scale.' }
if ($BaselineRoot) { Write-Host "Custom compatibility: $checked/$checked byte-identical" }
Write-Host "Profile comparison: $out (34 files; 40 with baseline)"
