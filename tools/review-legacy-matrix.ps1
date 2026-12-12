[CmdletBinding()]
param([switch]$ElevationOnly, [string]$OutDirectory='artifacts/le11c2-matrix-review')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new output directory.'}
$manifest=Join-Path $root 'MANIFEST.sha256'
$count=0
foreach($line in Get-Content -LiteralPath $manifest){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw "Invalid manifest line: $line"}
    $expected=$Matches[1]; $relative=$Matches[2]; $path=Join-Path $root $relative
    if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw "Missing: $relative"}
    if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected){throw "SHA-256 mismatch: $relative"}
    $count++
}
Write-Host "Manifest: $count/$count SHA-256 verified"
$project=Join-Path $root 'tools/LegacyMatrix/LegacyMatrix.csproj'
& dotnet build $project -c Release
if($LASTEXITCODE -ne 0){throw 'Matrix build failed.'}
$dll=Join-Path $root 'tools/LegacyMatrix/bin/Release/net10.0/flora-legacy-matrix.dll'
$views=if($ElevationOnly){'Elevation'}else{'All'}
& dotnet $dll $out $views $manifest
if($LASTEXITCODE -ne 0){throw 'Matrix review failed; retain partial output including samples.json.'}
$completion=Get-Content -LiteralPath (Join-Path $out 'completion.json') -Raw | ConvertFrom-Json
$expected=if($ElevationOnly){288}else{864}
if($completion.Release -ne 'LE11C2' -or $completion.Status -ne 'Complete' -or $completion.Produced -ne $expected -or $completion.Expected -ne $expected){throw 'Incomplete review.'}
Write-Host "Open index.html; archive the entire directory: $out"
