[CmdletBinding()]
param([switch]$AllViews)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $out = Join-Path $root 'artifacts/outline-r02'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    & dotnet build src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw 'CLI build failed' }
    $cases = @(
        @{Type='BroadleafTree'; Variant='Round'; Seed='Quercolia ventosa'},
        @{Type='BroadleafTree'; Variant='Irregular'; Seed='Silva irregularis'},
        @{Type='ConiferTree'; Variant='Tiered'; Seed='Cedrus umbrata'},
        @{Type='PineTree'; Variant='Umbrella'; Seed='Pinus patula'},
        @{Type='CypressTree'; Variant='Auto'; Seed='Cupressa alta'},
        @{Type='RoundedShrub'; Variant='Round'; Seed='Fruticosa densa'}
    )
    $views = @('Elevation')
    if ($AllViews) { $views = @('Elevation','Plan','Axonometric') }
    foreach ($case in $cases) {
        foreach ($view in $views) {
            $prefix = "$($case.Type)-$($case.Variant)-$view"
            foreach ($mode in @('ArtisticLostEdges','ClosedOutlines','ContinuousSilhouette')) {
                $base = Join-Path $out "$prefix-$mode"
                & dotnet run --project src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj -c Release --no-build --no-restore -- --type $case.Type --variant $case.Variant --seed $case.Seed --view $view --azimuth 0 --outline $mode --lost 0.5 --out "$base.svg" --dxf "$base.dxf"
                if ($LASTEXITCODE -ne 0) { throw "Generation failed: $prefix-$mode" }
            }
        }
    }
    Write-Host "R02 comparisons: $($cases.Count * $views.Count) triplets, SVG and DXF, in $out"
} finally { Pop-Location }
