[CmdletBinding()]
param(
    [ValidateSet('BroadleafTree','ConiferTree','PineTree','CypressTree','RoundedShrub','SpreadingShrub','FloweringShrub','PalmTree','GrassTuft','Boulder','Pebble','StratifiedRock','RockCluster','Composition','Fern','FloweringHerb','Agave','Cactus')]
    [string]$Type = 'BroadleafTree',
    [string]$Variant = 'Auto',
    [string]$Seed = 'Quercolia ventosa',
    [ValidateRange(0,360)][double]$Azimuth = 31,
    [ValidateSet('BotanicalDetailed','DepthStudy','ArchitecturalOutline','OrganicSketch','ArchitecturalEngraving','FacetedSketch')]
    [string]$DrawingStyle = 'OrganicSketch',
    [ValidateRange(0.02,1)][double]$Growth = 1,
    [ValidateSet('Colonization','Monopodial','Sympodial')][string]$Architecture = 'Colonization',
    [switch]$AllViews, [switch]$Leafless, [switch]$NoShading, [switch]$HarmonicBranches, [switch]$SmoothJunctions, [switch]$DevelopingOrgans, [switch]$LocalDepth, [switch]$NoFills
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$out = Join-Path $root "artifacts/diagnostics-r32-$stamp"
New-Item -ItemType Directory -Path $out | Out-Null
$views = @('Elevation')
if ($AllViews) { $views = @('Elevation','Plan','Axonometric') }
$status = 'Failed'
$completed = @()
try {
    & dotnet build $project -c Release
    if ($LASTEXITCODE -ne 0) { throw 'CLI build failed.' }
    foreach ($view in $views) {
        $prefix = Join-Path $out $view
        $argsForCli = @('--type',$Type,'--variant',$Variant,'--seed',$Seed,'--view',$view,
            '--azimuth',$Azimuth.ToString([Globalization.CultureInfo]::InvariantCulture),
            '--growth',$Growth.ToString([Globalization.CultureInfo]::InvariantCulture),
            '--drawingstyle',$DrawingStyle,'--architecture',$Architecture,'--profile','Custom',
            '--out',"$prefix.svg",'--dxf',"$prefix.dxf",'--diagnostics',$prefix)
        if ($LocalDepth) { $argsForCli += '--localdepth' }
        if (!$LocalDepth -and !$NoFills) { $argsForCli += '--fills' }
        if ($Leafless) { $argsForCli += '--leafless' }
        if ($HarmonicBranches) { $argsForCli += '--harmonicbranches' }
        if ($SmoothJunctions) { $argsForCli += '--smoothjunctions' }
        if ($DevelopingOrgans) { $argsForCli += '--developingorgans' }
        if ($NoShading) { $argsForCli += '--noshading' }
        & dotnet run --project $project -c Release --no-build --no-restore -- @argsForCli
        if ($LASTEXITCODE -ne 0) { throw "Diagnostics failed for $view." }
        $files = @("$prefix.svg","$prefix.dxf","$prefix.json","$prefix.html")
        foreach ($file in $files) { if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing diagnostic output: $file" } }
        $completed += $view
    }
    $links = ($completed | ForEach-Object { "<li><a href='$_.html'>$_ report</a> - <a href='$_.json'>JSON</a> - <a href='$_.svg'>SVG</a> - <a href='$_.dxf'>DXF</a></li>" }) -join "`n"
    "<!doctype html><meta charset='utf-8'><title>R32 diagnostics</title><h1>Geometry Diagnostics R32</h1><p>$Type / $DrawingStyle / Architecture: $Architecture / Harmonic branches: $HarmonicBranches / Smooth junctions: $SmoothJunctions / Developing organs: $DevelopingOrgans / Local depth: $LocalDepth / Solid fills requested: $(!$LocalDepth -and !$NoFills)</p><ul>$links</ul>" | Set-Content -LiteralPath (Join-Path $out 'index.html') -Encoding UTF8
    Get-ChildItem -LiteralPath $out -File | Sort-Object Name | ForEach-Object { "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)" } | Set-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256') -Encoding ASCII
    $status = 'Passed'
} finally {
    [pscustomobject]@{ Release='R32'; Status=$status; Completed=$completed; Expected=$views.Count; Type=$Type; Variant=$Variant; Seed=$Seed; Azimuth=$Azimuth; Growth=$Growth; DrawingStyle=$DrawingStyle; Architecture=$Architecture; HarmonicBranches=[bool]$HarmonicBranches; SmoothJunctions=[bool]$SmoothJunctions; DevelopingOrgans=[bool]$DevelopingOrgans; LocalDepth=[bool]$LocalDepth; SolidFillsRequested=(!$LocalDepth -and !$NoFills); Leafless=[bool]$Leafless } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'status.json') -Encoding UTF8
}
Write-Host "Diagnostic reports: $out"
