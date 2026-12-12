[CmdletBinding()]
param([string]$Seed='Quercolia ventosa',
    [ValidateRange(1,10)][int]$Repetitions=3,
    [switch]$AllViews,
    [string]$OutDirectory='artifacts/le11c2-benchmark')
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
$project=Join-Path $root 'tools/LegacyBenchmark/LegacyBenchmark.csproj'
& dotnet build $project -c Release
if($LASTEXITCODE -ne 0){throw 'Benchmark build failed.'}
$dll=Join-Path $root 'tools/LegacyBenchmark/bin/Release/net10.0/flora-legacy-benchmark.dll'
$views=if($AllViews){'All'}else{'Elevation'}
& dotnet $dll $out $Seed $Repetitions $views (Join-Path $root 'evidence/legacy-e5-reference.json')
if($LASTEXITCODE -ne 0){throw 'Benchmark failed; retain any partial samples.json for analysis.'}
$summary=Get-Content -LiteralPath (Join-Path $out 'summary.json') -Raw | ConvertFrom-Json
$summary.Groups | Select-Object Engine,View,Profile,Count,MedianMs,MinMs,MaxMs,Stable | Format-Table -AutoSize
[pscustomobject]@{Checkpoint='LE11C2'; ManifestSha256=(Get-FileHash -LiteralPath (Join-Path $root 'MANIFEST.sha256')).Hash; BenchmarkSha256=(Get-FileHash -LiteralPath $dll).Hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'benchmark-version.json') -Encoding UTF8
Write-Host "Archive the entire directory: $out"
