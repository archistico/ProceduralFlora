[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11f1-orientation-review')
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
    & dotnet build 'tools/CrownOrientationLab/CrownOrientationLab.csproj' -c Release -warnaserror
    if($LASTEXITCODE -ne 0){throw 'Orientation lab build failed.'}
    & dotnet run --project 'tools/CrownOrientationLab/CrownOrientationLab.csproj' -c Release --no-build -- $out
    if($LASTEXITCODE -ne 0){throw 'Orientation lab execution failed.'}
    $r=Get-Content -LiteralPath (Join-Path $out 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $massCount=($r.Layouts | Measure-Object -Property Masses -Sum).Sum
    if($r.Status -cne 'Complete' -or $r.Release -cne 'LE11F1' -or $r.Projections -ne 120 -or $r.LayoutChecks -ne 3 -or $r.CalibrationChecks -ne $massCount -or $massCount -le 0 -or $r.RotationChecks -ne (4*$massCount) -or $r.FieldChecks -ne (60*$massCount) -or $r.MaxFieldError -gt 0.000000001 -or $r.NeutralInkChecks -ne 48 -or $r.NormalMaps -le 0 -or $r.NormalSamples -le 0 -or $r.MaxResidual -gt 0.00001 -or $r.MinFacing -lt -0.03){throw 'Unexpected report counters or numerical checks.'}
    if(@($r.Layouts).Count -ne 3 -or @($r.Layouts | Where-Object { -not $_.IdenticalLayout }).Count -ne 0 -or @($r.Fits).Count -ne $massCount -or @($r.Angles).Count -ne (4*$massCount) -or @($r.Convergence).Count -ne 48 -or @($r.Audits).Count -ne 48 -or @($r.Views).Count -ne 120){throw 'Incomplete report.'}
    if(@($r.Convergence | Where-Object {$_.RelativeAreaChange -lt 0 -or $_.RelativeAreaChange -ge 0.05}).Count -ne 0){throw 'Projection convergence failed.'}
    $fitKeys=@{}
    foreach($fit in $r.Fits){
        $key="$($fit.Case)/$($fit.Index)"
        if($fitKeys.ContainsKey($key) -or $fit.Scale -le 0 -or $fit.LegacyThreeArea -le 0 -or [Math]::Abs($fit.UnblendedThreeArea/$fit.LegacyThreeArea-1) -gt 0.000000001){throw "Invalid fit: $key"}
        $fitKeys[$key]=$fit
    }
    foreach($group in ($r.Angles | Group-Object -Property Case,Index)){
        $a=@($group.Group | Where-Object {$_.Variant -ceq 'Quadrant'})
        $b=@($group.Group | Where-Object {$_.Variant -ceq 'Yaw'})
        $c=@($group.Group | Where-Object {$_.Variant -ceq 'YawPitch'})
        $d=@($group.Group | Where-Object {$_.Variant -ceq 'YawPitchRoll'})
        if($group.Count -ne 4 -or $a.Count -ne 1 -or $b.Count -ne 1 -or $c.Count -ne 1 -or $d.Count -ne 1){throw 'Missing rotation variant.'}
        $a=$a[0];$b=$b[0];$c=$c[0];$d=$d[0]
        $key="$($a.Case)/$($a.Index)"
        if(-not $fitKeys.ContainsKey($key)){throw 'Unknown orientation fit.'}
        $fit=$fitKeys[$key]
        foreach($x in @($a,$b,$c,$d)){
            if($x.Scale -ne $fit.Scale -or ($x.Center -join ',') -cne ($fit.Center -join ',') -or $x.Yaw -lt 0 -or $x.Yaw -ge 360){throw "Geometry changed: $key"}
        }
        if($a.Yaw % 90 -ne 0 -or $a.AngularError -gt 45.000001 -or $a.Pitch -ne 0 -or $a.Roll -ne 0 -or $b.Pitch -ne 0 -or $b.Roll -ne 0 -or $c.Roll -ne 0 -or $c.Yaw -ne $b.Yaw -or $d.Yaw -ne $b.Yaw -or $d.Pitch -ne $c.Pitch -or [Math]::Abs($d.Pitch) -gt 35 -or [Math]::Abs($d.Roll) -gt 30 -or $b.AngularError -gt 0.000001){throw "Rotation isolation failed: $key"}
        $fitKeys.Remove($key)
    }
    if($fitKeys.Count -ne 0){throw 'Missing rotations.'}
    $yaw=@($r.Angles | Where-Object {$_.Variant -ceq 'Yaw'})
    $nonCardinal=@($yaw | Where-Object {[Math]::Abs($_.Yaw-[Math]::Round($_.Yaw/90)*90) -gt 0.000001}).Count
    if($nonCardinal -le 0 -or @($yaw | Select-Object -ExpandProperty Yaw -Unique).Count -le 4){throw 'Continuous yaw has no effect.'}
    $names=@{}
    foreach($line in Get-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256')){
        if($line -notmatch '^([0-9a-f]{64})  ([^/\\]+)$'){throw "Invalid output manifest entry: $line"}
        $hash=$Matches[1];$name=$Matches[2]
        if($names.ContainsKey($name)){throw "Duplicate output manifest entry: $name"}
        if((Get-FileHash -LiteralPath (Join-Path $out $name) -Algorithm SHA256).Hash -ne $hash){throw "Output manifest mismatch: $name"}
        $names[$name]=$true
    }
    if($names.Count -ne 122 -or @(Get-ChildItem -LiteralPath $out -File).Count -ne 123 -or @(Get-ChildItem -LiteralPath $out -Filter '*.svg' -File).Count -ne 120){throw 'Unexpected output file count.'}
    $seen=@{}
    foreach($row in $r.Views){
        if($seen.ContainsKey($row.File) -or -not $names.ContainsKey($row.File) -or (Get-FileHash -LiteralPath (Join-Path $out $row.File) -Algorithm SHA256).Hash -ne $row.Sha256){throw "Report hash mismatch: $($row.File)"}
        $seen[$row.File]=$true
    }
    Write-Host "LE11F1 laboratory: 120 SVG; output manifest 122/122; $nonCardinal/$massCount continuous yaw angles are non-cardinal. Rotation, fixed scale/centre, field and SVG geometry checks passed. Visual review is separate."
    Write-Host "Open: $(Join-Path $out 'index.html')"
} finally { Pop-Location }
