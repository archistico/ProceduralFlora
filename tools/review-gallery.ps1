[CmdletBinding()]
param([switch]$AllViews, [switch]$AllSeeds, [ValidateSet("BotanicalDetailed", "DepthStudy", "ArchitecturalOutline", "OrganicSketch", "ArchitecturalEngraving", "FacetedSketch")][string]$DrawingStyle = "BotanicalDetailed", [switch]$PlanOnly, [ValidateSet("Inherit", "CrownOutline", "CrownAndBranches", "BranchSkeleton", "Stippled", "BotanicalTexture")][string]$PlanStyle = "Inherit", [ValidateSet("Symbolic", "Architectural", "Detailed", "Illustrative")][string]$DetailLevel = "Illustrative", [string]$OutputDirectory, [switch]$Representative, [switch]$LocalDepth)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$out = Join-Path $root "artifacts/gallery-r32-$DrawingStyle-$PlanStyle-$DetailLevel-$stamp"
if ($OutputDirectory) {
    $out = [IO.Path]::GetFullPath($OutputDirectory)
    if (Test-Path -LiteralPath $out) { throw "Gallery output already exists: $out" }
}
New-Item -ItemType Directory -Force -Path $out | Out-Null
# One entry per explicit variant, plus Auto for families without an explicit variant.
$families = [ordered]@{
    BroadleafTree = @('Round','Oval','Columnar','Spreading','Conical','Umbrella','Weeping','Irregular')
    ConiferTree = @('Conical','Spire','Tiered')
    PineTree = @('Umbrella','Irregular')
    CypressTree = @('Auto')
    PalmTree = @('Coconut','Date','Fan')
    RoundedShrub = @('Round','Spreading')
    SpreadingShrub = @('Round','Spreading')
    FloweringShrub = @('Round','Spreading')
    GrassTuft = @('Auto')
    Boulder = @('Auto')
    Pebble = @('Auto')
    StratifiedRock = @('Auto')
    RockCluster = @('Auto')
    Composition = @('Auto')
    Fern = @('Arching','Upright')
    FloweringHerb = @('Daisy','Clustered')
    Agave = @('OpenRosette','CompactRosette')
    Cactus = @('Columnar','Paddle')
}
if ($Representative) {
    $families = [ordered]@{
        BroadleafTree = @('Round','Weeping')
        ConiferTree = @('Tiered')
        PineTree = @('Umbrella')
        PalmTree = @('Fan')
        RoundedShrub = @('Round')
        Agave = @('OpenRosette')
        Composition = @('Auto')
    }
}
$views = @('Elevation')
if ($AllViews) { $views += @('Plan','Axonometric') }
if ($PlanOnly) { $views = @('Plan') }
$seeds = @('Quercolia ventosa')
if ($AllSeeds) { $seeds += @('Botanica linearis','Herba sinuosa') }
$csv = Join-Path $out 'gallery.csv'
$completed = 0
$expected = ($families.Values | ForEach-Object { $_.Count } | Measure-Object -Sum).Sum * $views.Count * $seeds.Count
$case = 'initialization'
$status = 'Failed'
try {
$case = 'CLI build'
& dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { throw 'CLI build failed.' }
foreach ($family in $families.Keys) {
    foreach ($variant in $families[$family]) {
        foreach ($seed in $seeds) {
            foreach ($view in $views) {
                $name = "$family-$variant-$($seed.Replace(' ','-'))-$view"
                $case = $name
                $base = Join-Path $out $name
                $watch = [Diagnostics.Stopwatch]::StartNew()
                $cliArgs = @('--type',$family,'--variant',$variant,'--seed',$seed,'--view',$view,'--azimuth','31','--profile','Custom','--drawingstyle',$DrawingStyle,'--planstyle',$PlanStyle,'--lod',$DetailLevel,'--out',"$base.svg",'--dxf',"$base.dxf")
                if ($LocalDepth) { $cliArgs += '--localdepth' }
                $messages = & dotnet run --project $project -c Release --no-build --no-restore -- @cliArgs 2>&1
                $code = $LASTEXITCODE
                $watch.Stop()
                $messages | Out-File -LiteralPath "$base.log" -Encoding utf8
                if ($code -ne 0) { throw "Generation failed: $name. See $base.log" }
                # Reject missing output and malformed SVG before counting a case.
                [xml]$svg = Get-Content -LiteralPath "$base.svg" -Raw
                if ($svg.DocumentElement.LocalName -ne 'svg') { throw "Invalid SVG: $name" }
                $dxf = Get-Content -LiteralPath "$base.dxf"
                if ($dxf.Count -lt 2 -or $dxf.Count % 2 -ne 0 -or $dxf[-2] -ne '0' -or $dxf[-1] -ne 'EOF') { throw "Invalid DXF group structure: $name" }
                for ($i = 0; $i -lt $dxf.Count; $i += 2) {
                    $group = 0
                    if (-not [int]::TryParse($dxf[$i], [ref]$group)) { throw "Invalid DXF group code: $name line $i" }
                }
                [pscustomobject]@{
                    Family = $family; Variant = $variant; Seed = $seed; View = $view; DrawingStyle = $DrawingStyle; PlanStyle = $PlanStyle; DetailLevel = $DetailLevel; LocalDepth = [bool]$LocalDepth
                    TotalMs = $watch.ElapsedMilliseconds
                    Svg = "$name.svg"; Dxf = "$name.dxf"
                    SvgBytes = (Get-Item -LiteralPath "$base.svg").Length
                    DxfBytes = (Get-Item -LiteralPath "$base.dxf").Length
                    PolylineCount = $svg.SelectNodes("//*[local-name()='polyline']").Count
                    FillPathCount = $svg.SelectNodes("//*[local-name()='g' and @id='fills']/*[local-name()='path']").Count
                    SvgScale = ([regex]::Match($svg.OuterXml, 'scale 1:([0-9.]+)').Groups[1].Value)
                    SvgSha256 = (Get-FileHash -LiteralPath "$base.svg" -Algorithm SHA256).Hash
                    DxfSha256 = (Get-FileHash -LiteralPath "$base.dxf" -Algorithm SHA256).Hash
                } | Export-Csv -LiteralPath $csv -NoTypeInformation -Encoding UTF8 -Append
                $completed++
                Write-Host "OK $name ($($watch.ElapsedMilliseconds) ms including CLI startup)"
            }
        }
    }
}
if ($completed -ne $expected) { throw "Gallery count differs: $completed of $expected" }
$status = 'Passed'
Write-Host "Gallery: $completed cases, $($completed * 2) vector files. Visual inspection is separate. $out"
} finally {
    [pscustomobject]@{ Status = $status; Expected = $expected; Completed = $completed; LastCase = $case } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'gallery-status.json') -Encoding UTF8
    Write-Host "Gallery evidence: $out"
}
