[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$BaselineRoot,
    [string]$OutDirectory = 'artifacts/r34d-production-parity',
    [string[]]$Seeds = @('demo')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$old = (Resolve-Path -LiteralPath $BaselineRoot).Path
if ($old -eq $root) { throw 'Baseline must be a separate extracted R34C R2 tree.' }
$out = [IO.Path]::GetFullPath($OutDirectory)
if (Test-Path -LiteralPath $out) { throw 'Choose a new output directory.' }
$oldProject = Join-Path $old 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
$newProject = Join-Path $root 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
foreach ($project in @($oldProject,$newProject)) {
    & dotnet build $project -c Release
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $project" }
}
$oldDll = Join-Path $old 'src/ProceduralFlora.Cli/bin/Release/net10.0/flora.dll'
$newDll = Join-Path $root 'src/ProceduralFlora.Cli/bin/Release/net10.0/flora.dll'
foreach ($dll in @($oldDll,$newDll)) {
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "CLI assembly missing: $dll" }
}
$types = @('BroadleafTree','ConiferTree','PineTree','CypressTree','PalmTree','RoundedShrub','SpreadingShrub','FloweringShrub','GrassTuft','Boulder','Pebble','StratifiedRock','RockCluster','Composition','Fern','FloweringHerb','Agave','Cactus')
$views = @('Elevation','Plan','Axonometric')
$styles = @('BotanicalDetailed','DepthStudy','ArchitecturalOutline','OrganicSketch','ArchitecturalEngraving','FacetedSketch')
New-Item -ItemType Directory -Path $out | Out-Null
$a = Join-Path $out 'baseline.svg'; $b = Join-Path $out 'candidate.svg'
$rows = [Collections.Generic.List[object]]::new()
foreach ($seed in $Seeds) { foreach ($type in $types) { foreach ($view in $views) { foreach ($style in $styles) {
    $argsCommon = @('--type',$type,'--view',$view,'--drawingstyle',$style,'--seed',$seed)
    & dotnet $oldDll @argsCommon --out $a | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Baseline CLI failed: $type $view $style" }
    & dotnet $newDll @argsCommon --out $b | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Candidate CLI failed: $type $view $style" }
    $hashA = (Get-FileHash -LiteralPath $a -Algorithm SHA256).Hash
    $hashB = (Get-FileHash -LiteralPath $b -Algorithm SHA256).Hash
    # Base64 compares the actual bytes, not just a digest or normalized XML.
    $same = [Convert]::ToBase64String([IO.File]::ReadAllBytes($a)) -ceq [Convert]::ToBase64String([IO.File]::ReadAllBytes($b))
    $rows.Add([pscustomobject]@{ Seed=$seed;Type=$type;View=$view;Style=$style;BaselineSHA256=$hashA;CandidateSHA256=$hashB;Equal=$same })
    if (-not $same) {
        $tag = '{0:D4}-{1}-{2}-{3}' -f $rows.Count,$type,$view,$style
        Copy-Item -LiteralPath $a -Destination (Join-Path $out "$tag-before.svg")
        Copy-Item -LiteralPath $b -Destination (Join-Path $out "$tag-after.svg")
    }
    Remove-Item -LiteralPath $a,$b
}}}}
$rows | Export-Csv -LiteralPath (Join-Path $out 'parity.csv') -NoTypeInformation -Encoding UTF8
$failed = @($rows | Where-Object { -not $_.Equal }).Count
$status = if ($failed -eq 0) { 'Passed' } else { 'Failed' }
[pscustomobject]@{Total=$rows.Count;Equal=$rows.Count-$failed;Different=$failed;Status=$status} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'status.json') -Encoding UTF8
Write-Host "Production SVG parity: $($rows.Count-$failed)/$($rows.Count) byte-identical"
if ($failed -ne 0) { throw 'Production SVG parity failed.' }
