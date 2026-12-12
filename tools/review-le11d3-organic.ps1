[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11d3-organic-review')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new output directory.'}
$count=0
foreach($line in Get-Content -LiteralPath (Join-Path $root 'MANIFEST.sha256')){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw "Invalid manifest entry: $line"}
    $hash=$Matches[1]; $relative=$Matches[2]
    if((Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash -ne $hash){throw "Manifest mismatch: $relative"}
    $count++
}
Write-Host "Manifest: $count/$count SHA-256 verified"
Push-Location $root
try {
    & dotnet build 'tools/OrganicMassLab/OrganicMassLab.csproj' -c Release -warnaserror
    if($LASTEXITCODE -ne 0){throw 'Organic mass lab build failed.'}
    & dotnet run --project 'tools/OrganicMassLab/OrganicMassLab.csproj' -c Release --no-build -- $out
    if($LASTEXITCODE -ne 0){throw 'Organic mass lab execution failed.'}
    $report=Get-Content -LiteralPath (Join-Path $out 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if($report.Status -cne 'Complete' -or $report.Release -cne 'LE11D3' -or $report.Projections -ne 48 -or $report.OverlapChecks -ne 6 -or $report.BoundsChecks -ne 9 -or $report.MonotoneChecks -ne 36){throw 'Unexpected lab counters.'}
    $names=@{}
    foreach($line in Get-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256')){
        if($line -notmatch '^([0-9a-f]{64})  ([^/\\]+)$'){throw "Invalid output manifest entry: $line"}
        $hash=$Matches[1]; $name=$Matches[2]
        if($names.ContainsKey($name)){throw "Duplicate output manifest entry: $name"}
        if((Get-FileHash -LiteralPath (Join-Path $out $name) -Algorithm SHA256).Hash -ne $hash){throw "Output manifest mismatch: $name"}
        $names[$name]=$true
    }
    if($names.Count -ne 50 -or @(Get-ChildItem -LiteralPath $out -File).Count -ne 51){throw 'Unexpected output file count.'}
    if(@(Get-ChildItem -LiteralPath $out -Filter '*.svg' -File).Count -ne 48){throw 'Unexpected SVG count.'}
    foreach($row in $report.Views){
        if(-not $names.ContainsKey($row.File) -or (Get-FileHash -LiteralPath (Join-Path $out $row.File) -Algorithm SHA256).Hash -ne $row.Sha256){throw "Report hash mismatch: $($row.File)"}
    }
    Write-Host 'LE11D3 laboratory: 48 SVG; output manifest 50/50; geometry checks passed. Visual review is separate.'
    Write-Host "Open: $(Join-Path $out 'index.html')"
} finally { Pop-Location }
