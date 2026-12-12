[CmdletBinding()]
param([ValidateRange(10,10000)][int]$Repetitions=200,
    [string]$OutDirectory='artifacts/le03-form-lab')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new output directory.'}
$count=0
foreach($line in Get-Content -LiteralPath (Join-Path $root 'MANIFEST.sha256')){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw "Invalid manifest line: $line"}
    $expected=$Matches[1]; $relative=$Matches[2]; $path=Join-Path $root $relative
    if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw "Missing: $relative"}
    if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected){throw "SHA-256 mismatch: $relative"}
    $count++
}
Write-Host "Manifest: $count/$count SHA-256 verified"
$project=Join-Path $root 'tools/LegacyFormLab/LegacyFormLab.csproj'
& dotnet build $project -c Release
if($LASTEXITCODE -ne 0){throw 'LE03 laboratory build failed.'}
$dll=Join-Path $root 'tools/LegacyFormLab/bin/Release/net10.0/flora-legacy-form-lab.dll'
& dotnet $dll $out $Repetitions (Join-Path $root 'evidence/le02-results.json')
if($LASTEXITCODE -ne 0){throw 'LE03 laboratory checks failed; retain partial output.'}
[pscustomobject]@{Checkpoint='LE03'; ManifestSha256=(Get-FileHash -LiteralPath (Join-Path $root 'MANIFEST.sha256')).Hash; LabSha256=(Get-FileHash -LiteralPath $dll).Hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'lab-version.json') -Encoding UTF8
Write-Host "Archive the entire directory: $out"
