[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11f-ink-review')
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
    & dotnet build 'tools/CrownInkLab/CrownInkLab.csproj' -c Release -warnaserror
    if($LASTEXITCODE -ne 0){throw 'Crown ink lab build failed.'}
    & dotnet run --project 'tools/CrownInkLab/CrownInkLab.csproj' -c Release --no-build -- $out
    if($LASTEXITCODE -ne 0){throw 'Crown ink lab execution failed.'}
    $report=Get-Content -LiteralPath (Join-Path $out 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if($report.Status -cne 'Complete' -or $report.Release -cne 'LE11F' -or $report.Projections -ne 120 -or $report.LayoutChecks -ne 3 -or $report.CalibrationChecks -le 0 -or $report.TemplateChecks -le 0){throw 'Unexpected lab counters.'}
    $massCount=($report.Layouts | Measure-Object -Property Masses -Sum).Sum
    if(@($report.Layouts).Count -ne 3 -or @($report.Layouts | Where-Object { -not $_.IdenticalLayout }).Count -ne 0 -or $report.CalibrationChecks -ne $massCount -or @($report.Fits).Count -ne $massCount -or @($report.Convergence).Count -ne $report.TemplateChecks -or @($report.Views).Count -ne 120){throw 'Inconsistent layout/calibration report.'}
    if($report.GeometryChecks -ne 12 -or $report.LayerChecks -ne 12 -or $report.NormalMaps -le 0 -or $report.NormalSamples -le 0 -or @($report.LightingChecks).Count -ne $report.NormalMaps){throw 'Missing geometry or lighting checks.'}
    if(($report.LightingChecks | Measure-Object -Property Hits -Sum).Sum -ne $report.NormalSamples){throw 'Inconsistent normal sample count.'}
    foreach($check in $report.LightingChecks){
        if($check.Hits -le 0 -or $check.MaxResidual -gt 0.00001 -or $check.MinFacing -lt -0.03){throw 'Front normal validation failed.'}
    }
    if(@($report.InkChecks).Count -ne 12 -or @($report.DepthChecks).Count -ne 12){throw 'Missing graphic or depth audit.'}
    $keys=@{}
    foreach($check in $report.InkChecks){
        $key="$($check.Case)/$($check.View)"
        if($keys.ContainsKey($key) -or $check.TotalEdge -le 0 -or $check.CoveredEdge -lt 0 -or $check.OmittedEdge -lt 0 -or $check.OmittedEdge -gt ($check.CoveredEdge+0.000001) -or $check.CoveredEdge -gt ($check.TotalEdge+0.000001) -or $check.DetailMarks -lt 0 -or $check.HatchMarks -lt 0){throw "Invalid ink audit: $key"}
        $keys[$key]=$true
    }
    if(($report.InkChecks | Measure-Object -Property DetailMarks -Sum).Sum -le 0 -or ($report.InkChecks | Measure-Object -Property HatchMarks -Sum).Sum -le 0 -or ($report.InkChecks | Measure-Object -Property OmittedEdge -Sum).Sum -le 0){throw 'One of the experimental factors has no effect.'}
    foreach($check in $report.DepthChecks){
        $key="$($check.Case)/$($check.View)"
        if(-not $keys.ContainsKey($key) -or $check.Overlaps -lt 0 -or $check.Disagreements -lt 0 -or $check.SignificantDisagreements -lt 0 -or $check.SignificantDisagreements -gt $check.Disagreements -or $check.Disagreements -gt $check.Overlaps -or $check.MaxGap -lt 0){throw "Invalid depth audit: $key"}
        $keys.Remove($key)
    }
    if($keys.Count -ne 0){throw 'Missing depth audit key.'}
    $names=@{}
    foreach($line in Get-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256')){
        if($line -notmatch '^([0-9a-f]{64})  ([^/\\]+)$'){throw "Invalid output manifest entry: $line"}
        $hash=$Matches[1]; $name=$Matches[2]
        if($names.ContainsKey($name)){throw "Duplicate output manifest entry: $name"}
        if((Get-FileHash -LiteralPath (Join-Path $out $name) -Algorithm SHA256).Hash -ne $hash){throw "Output manifest mismatch: $name"}
        $names[$name]=$true
    }
    if($names.Count -ne 122 -or @(Get-ChildItem -LiteralPath $out -File).Count -ne 123){throw 'Unexpected output file count.'}
    if(@(Get-ChildItem -LiteralPath $out -Filter '*.svg' -File).Count -ne 120){throw 'Unexpected SVG count.'}
    foreach($row in $report.Views){
        if(-not $names.ContainsKey($row.File) -or (Get-FileHash -LiteralPath (Join-Path $out $row.File) -Algorithm SHA256).Hash -ne $row.Sha256){throw "Report hash mismatch: $($row.File)"}
    }
    Write-Host 'LE11F laboratory: 120 SVG; output manifest 122/122; layout, calibration, O2 geometry, layer isolation and front normal checks passed. Visual review is separate.'
    Write-Host "Open: $(Join-Path $out 'index.html')"
} finally { Pop-Location }
