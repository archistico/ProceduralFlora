[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11d4-crown-review')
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
    & dotnet build 'tools/CrownMassLab/CrownMassLab.csproj' -c Release -warnaserror
    if($LASTEXITCODE -ne 0){throw 'Crown mass lab build failed.'}
    & dotnet run --project 'tools/CrownMassLab/CrownMassLab.csproj' -c Release --no-build -- $out
    if($LASTEXITCODE -ne 0){throw 'Crown mass lab execution failed.'}
    $report=Get-Content -LiteralPath (Join-Path $out 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if($report.Status -cne 'Complete' -or $report.Release -cne 'LE11D4' -or $report.Projections -ne 60 -or $report.LayoutChecks -ne 3 -or $report.CalibrationChecks -le 0 -or $report.TemplateChecks -le 0){throw 'Unexpected lab counters.'}
    $massCount=($report.Layouts | Measure-Object -Property Masses -Sum).Sum
    if(@($report.Layouts).Count -ne 3 -or @($report.Layouts | Where-Object { -not $_.IdenticalLayout }).Count -ne 0 -or $report.CalibrationChecks -ne $massCount -or @($report.Fits).Count -ne $massCount -or @($report.Convergence).Count -ne $report.TemplateChecks -or @($report.Views).Count -ne 60){throw 'Inconsistent layout/calibration report.'}
    $names=@{}
    foreach($line in Get-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256')){
        if($line -notmatch '^([0-9a-f]{64})  ([^/\\]+)$'){throw "Invalid output manifest entry: $line"}
        $hash=$Matches[1]; $name=$Matches[2]
        if($names.ContainsKey($name)){throw "Duplicate output manifest entry: $name"}
        if((Get-FileHash -LiteralPath (Join-Path $out $name) -Algorithm SHA256).Hash -ne $hash){throw "Output manifest mismatch: $name"}
        $names[$name]=$true
    }
    if($names.Count -ne 62 -or @(Get-ChildItem -LiteralPath $out -File).Count -ne 63){throw 'Unexpected output file count.'}
    if(@(Get-ChildItem -LiteralPath $out -Filter '*.svg' -File).Count -ne 60){throw 'Unexpected SVG count.'}
    foreach($row in $report.Views){
        if(-not $names.ContainsKey($row.File) -or (Get-FileHash -LiteralPath (Join-Path $out $row.File) -Algorithm SHA256).Hash -ne $row.Sha256){throw "Report hash mismatch: $($row.File)"}
    }
    Write-Host 'LE11D4 laboratory: 60 SVG; output manifest 62/62; layout and calibration checks passed. Visual review is separate.'
    Write-Host "Open: $(Join-Path $out 'index.html')"
} finally { Pop-Location }
