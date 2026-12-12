[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Before,
      [Parameter(Mandatory=$true)][string]$After)
$ErrorActionPreference = 'Stop'
$a = Get-Content -LiteralPath (Join-Path $Before 'summary.json') -Raw | ConvertFrom-Json
$b = Get-Content -LiteralPath (Join-Path $After 'summary.json') -Raw | ConvertFrom-Json
foreach ($field in @('Seed','Repetitions','Framework','OS','Architecture','LogicalProcessors')) {
    if ($a.$field -ne $b.$field) { throw "Different benchmark conditions: $field" }
}
if ($a.Checkpoint -ne 'LE07-R1' -or $b.Checkpoint -ne 'LE08-CANDIDATE') { throw 'Compare the stabilized baseline with the removal candidate.' }
$rows = foreach ($engine in @('Legacy','LegacyEnhanced')) {
    foreach ($view in @('Elevation','Plan','Axonometric')) {
        $old = @($a.Groups | Where-Object { $_.Engine -eq $engine -and $_.View -eq $view -and $_.Profile -eq 'Full' })
        $new = @($b.Groups | Where-Object { $_.Engine -eq $engine -and $_.View -eq $view -and $_.Profile -eq 'Full' })
        if ($old.Count -ne 1 -or $new.Count -ne 1 -or !$old[0].Stable -or !$new[0].Stable -or $old[0].MedianMs -le 0) { throw 'Incomplete or unstable benchmark.' }
        $oldPlate = @($a.FirstRenders | Where-Object { $_.Engine -eq $engine -and $_.View -eq $view })
        $newPlate = @($b.FirstRenders | Where-Object { $_.Engine -eq $engine -and $_.View -eq $view })
        if ($oldPlate.Count -ne 1 -or $newPlate.Count -ne 1 -or $oldPlate[0].SvgSha256 -ne $newPlate[0].SvgSha256 -or $oldPlate[0].DxfSha256 -ne $newPlate[0].DxfSha256) { throw "Benchmark vector mismatch: $engine $view" }
        $delta = 100.0 * ($new[0].MedianMs / $old[0].MedianMs - 1.0)
        [pscustomobject]@{Engine=$engine; View=$view; BeforeMs=$old[0].MedianMs; AfterMs=$new[0].MedianMs; DeltaPercent=$delta; WithinTolerance=([math]::Abs($delta) -le 10)}
    }
}
$rows | Format-Table -AutoSize
if (@($rows | Where-Object { !$_.WithinTolerance }).Count -ne 0) { throw 'Performance outside ±10%; investigate and repeat paired measurements; do not change the threshold.' }
Write-Host '6/6 Full benchmark medians within ±10%; 12/12 benchmark vector hashes match.'
