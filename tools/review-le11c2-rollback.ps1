[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11c2-production-review')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
$manifest=Join-Path $root 'MANIFEST.sha256'
$count=0
foreach($line in Get-Content -LiteralPath $manifest){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw "Invalid manifest line: $line"}
    $hash=$Matches[1]; $relative=$Matches[2]
    if((Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash -ne $hash){throw "Manifest mismatch: $relative"}
    $count++
}
Write-Host "Manifest: $count/$count SHA-256 verified"
& (Join-Path $PSScriptRoot 'review-legacy-enhanced.ps1') -Seed 'Quercolia ventosa' -OutDirectory $out
Add-Type -AssemblyName System.IO.Compression.FileSystem
$rows=@()
foreach($reference in @('LE09','LE11C-A')){
    $archive=if($reference -eq 'LE09'){'le09-production-review-original.zip'}else{'le11c-hierarchy-review-original.zip'}
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $root "evidence/$archive"))
    try {
        foreach($mode in @('Legacy','LegacyEnhanced')){
            foreach($view in @('Elevation','Plan','Axonometric')){
                foreach($ext in @('svg','dxf')){
                    $file="$mode-$view.$ext"
                    $name=if($reference -eq 'LE09'){$file}else{"A-$mode-$view-historical.$ext"}
                    $entry=@($zip.Entries | Where-Object {$_.Name -ceq $name})
                    if($entry.Count -ne 1){throw "Missing or ambiguous reference: $name"}
                    $stream=$entry[0].Open()
                    try {$expected=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash}finally{$stream.Dispose()}
                    $actual=(Get-FileHash -LiteralPath (Join-Path $out $file) -Algorithm SHA256).Hash
                    $rows += [pscustomobject]@{Reference=$reference;File=$file;ExpectedSha256=$expected;ActualSha256=$actual;Equal=($actual -eq $expected)}
                }
            }
        }
    }finally{$zip.Dispose()}
}
$rows | Export-Csv -LiteralPath (Join-Path $out 'rollback-parity.csv') -NoTypeInformation -Encoding UTF8
$matchesCount=@($rows | Where-Object {$_.Equal}).Count
$status=if($rows.Count -eq 24 -and $matchesCount -eq 24){'Passed'}else{'Failed'}
[pscustomobject]@{Release='LE11C2';Status=$status;Expected=24;Total=$rows.Count;Matched=$matchesCount;ManifestSha256=(Get-FileHash -LiteralPath $manifest).Hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'rollback-summary.json') -Encoding UTF8
Write-Host "Rollback parity: $matchesCount/24"
if($status -ne 'Passed'){throw 'Rollback export parity failed; retain the entire output directory.'}
