[CmdletBinding()]
param([string]$OutDirectory='artifacts/le11c-hierarchy-review',
      [ValidateRange(1,10000)][int]$Scale=100)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new output directory.'}
$manifest=Join-Path $root 'MANIFEST.sha256'
$manifestHash=(Get-FileHash -LiteralPath $manifest).Hash
$entries=@{}
foreach($line in Get-Content -LiteralPath $manifest){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw "Invalid manifest entry: $line"}
    $hash=$Matches[1]; $relative=$Matches[2]
    if($entries.ContainsKey($relative) -or [IO.Path]::IsPathRooted($relative) -or $relative -match '(^|[\\/])\.\.([\\/]|$)'){throw "Invalid or duplicate path: $relative"}
    $path=Join-Path $root $relative
    if(!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-FileHash -LiteralPath $path).Hash -ne $hash){throw "Manifest mismatch: $relative"}
    $entries.Add($relative,$hash)
}
$source='src/ProceduralFlora.Core/Elements/ColonizationPlant.cs'
$expectedSourceHash='ec3b2f692681f81bcf9688e9dba31de319f09d0aacf892ae695593f50e2d00c0'
if($entries[$source] -ne $expectedSourceHash){throw 'This experiment requires the unmodified LE10 source.'}
if(!(Get-Command dotnet -ErrorAction SilentlyContinue)){throw '.NET 10 SDK is required.'}
$seed='Quercolia ventosa'
$views=@('Elevation','Plan','Axonometric')
$engines=@('Legacy','LegacyEnhanced')
$variants=@('A','B','C','D')
$labels=@{A='Pre-hierarchy'; B='Scaling only'; C='Translation only'; D='LE10 unchanged'}
$utf8=[Text.UTF8Encoding]::new($false)
$rows=@(); $tests=@(); $parity=@(); $sources=@()
$work=Join-Path ([IO.Path]::GetTempPath()) ('ProceduralFlora-LE11C-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out,$work | Out-Null
[pscustomobject]@{Release='LE11C'; Status='Running'; Seed=$seed; FixedScale=$Scale; ManifestSha256=$manifestHash; SourceSha256=$expectedSourceHash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'run-info.json') -Encoding UTF8

function Invoke-Logged([string]$Log,[string[]]$Arguments){
    $previous=$ErrorActionPreference
    try {
        $ErrorActionPreference='Continue'
        & dotnet @Arguments 2>&1 | ForEach-Object {$_.ToString()} | Tee-Object -FilePath $Log | Out-Host
        return $LASTEXITCODE
    } finally {$ErrorActionPreference=$previous}
}
function Replace-One([string]$Text,[string]$Old,[string]$New){
    $first=$Text.IndexOf($Old,[StringComparison]::Ordinal)
    if($first -lt 0 -or $Text.IndexOf($Old,$first+$Old.Length,[StringComparison]::Ordinal) -ge 0){throw "Expected exactly one source anchor: $Old"}
    return $Text.Replace($Old,$New)
}
function Export-Plate([string]$Dll,[string]$Case,[string]$Engine,[string]$View,[bool]$Fixed){
    $kind=if($Fixed){'fixed'}else{'historical'}
    $stem="$Case-$Engine-$View-$kind"
    $svg=Join-Path $out "$stem.svg"; $dxf=Join-Path $out "$stem.dxf"
    $cliArgs=@($Dll,'--type','BroadleafTree','--seed',$seed,'--variant','Round','--view',$View,'--azimuth','31','--drawingstyle','ArchitecturalEngraving','--nodims','--massengine',$Engine,'--out',$svg,'--dxf',$dxf)
    if($Fixed){$cliArgs+=@('--paper','A4','--scale',"$Scale")}
    $exit=Invoke-Logged (Join-Path $out "$stem.log") $cliArgs
    if($exit -ne 0 -or !(Test-Path -LiteralPath $svg) -or !(Test-Path -LiteralPath $dxf)){throw "Export failed: $stem"}
    [xml]$doc=Get-Content -LiteralPath $svg -Raw
    if($doc.DocumentElement.LocalName -ne 'svg' -or (Get-Item -LiteralPath $dxf).Length -le 0){throw "Invalid export: $stem"}
    $svgText=Get-Content -LiteralPath $svg -Raw
    if($svgText -notmatch 'scale 1:([0-9.]+)'){throw "Missing print scale: $stem"}
    $actualScale=[double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture)
    if($Fixed -and [Math]::Abs($actualScale-$Scale) -gt .001){throw "Unexpected scale: $stem"}
    return [pscustomobject]@{Case=$Case; Engine=$Engine; View=$View; Kind=$kind; Scale=$actualScale; Stem=$stem; SvgSha256=(Get-FileHash -LiteralPath $svg).Hash; DxfSha256=(Get-FileHash -LiteralPath $dxf).Hash}
}
function Compare-Plate($Row,[string]$Reference,[string]$SvgHash,[string]$DxfHash){
    return [pscustomobject]@{Case=$Row.Case; Engine=$Row.Engine; View=$Row.View; Kind=$Row.Kind; Reference=$Reference; SvgEqual=($Row.SvgSha256 -eq $SvgHash); DxfEqual=($Row.DxfSha256 -eq $DxfHash)}
}
try {
    foreach($case in $variants){
        Write-Host "=== $case : $($labels[$case]) ==="
        $clone=Join-Path $work $case
        New-Item -ItemType Directory -Path $clone | Out-Null
        foreach($relative in $entries.Keys){
            if($relative -notmatch '^(src/|tests/|Directory\.Build\.props$)'){continue}
            $dst=Join-Path $clone $relative
            [IO.Directory]::CreateDirectory((Split-Path -Parent $dst)) | Out-Null
            Copy-Item -LiteralPath (Join-Path $root $relative) -Destination $dst
        }
        $path=Join-Path $clone $source
        $text=[IO.File]::ReadAllText($path)
        switch($case){
            'A' {
                $lineBreak=if($text.Contains("`r`n")){"`r`n"}else{"`n"}
                $anchor='if (_spec.MassEngine == FoliageMassEngine.LegacyEnhanced && _masses.Count >= 4)'+$lineBreak+'            ApplyEnhancedMassHierarchy(rng.Fork("le10-hierarchy"));'
                $text=Replace-One $text $anchor '// LE11C A: skip the entire LE10 hierarchy.'
            }
            'B' {$text=Replace-One $text 'center += (anchor.Center - center) * pull;' 'center += (anchor.Center - center) * (pull * 0.0); // LE11C B: no anchor displacement.'}
            'C' {$text=Replace-One $text 'double newRadius = m.Radius * scale[i];' 'double newRadius = m.Radius; // LE11C C: keep original radius.'}
        }
        if($case -ne 'D'){[IO.File]::WriteAllText($path,$text,$utf8)}
        $cloneHash=(Get-FileHash -LiteralPath $path).Hash
        if(($case -eq 'D') -ne ($cloneHash -eq $expectedSourceHash)){throw "Unexpected source identity: $case"}
        Copy-Item -LiteralPath $path -Destination (Join-Path $out "source-$case.cs.txt")
        $project=Join-Path $clone 'tests/ProceduralFlora.Tests/ProceduralFlora.Tests.csproj'
        $buildExit=Invoke-Logged (Join-Path $out "build-$case.log") @('build',$project,'-c','Release','-warnaserror')
        if($buildExit -ne 0){throw "Build failed: $case"}
        $dll=Join-Path $clone 'src/ProceduralFlora.Cli/bin/Release/net10.0/flora.dll'
        $core=Join-Path (Split-Path -Parent $dll) 'ProceduralFlora.Core.dll'
        $sources += [pscustomobject]@{Case=$case; SourceSha256=$cloneHash; CliSha256=(Get-FileHash -LiteralPath $dll).Hash; CoreSha256=(Get-FileHash -LiteralPath $core).Hash}
        $testNames=@('CompositionAppliesEnhancedOnlyToBroadleafTree','EnhancedIntroducesDeterministicMassHierarchy')
        $filter=($testNames | ForEach-Object {"FullyQualifiedName=ProceduralFlora.Tests.LegacyEnhancedTests.$_"}) -join '|'
        $trxName="tests-$case.trx"
        $testExit=Invoke-Logged (Join-Path $out "tests-$case.log") @('test',$project,'-c','Release','--no-build','--no-restore','--filter',$filter,'--results-directory',$out,'--logger',"trx;LogFileName=$trxName")
        $trx=Join-Path $out $trxName
        if(!(Test-Path -LiteralPath $trx)){throw "No diagnostic TRX: $case"}
        [xml]$result=Get-Content -LiteralPath $trx -Raw
        $units=@($result.SelectNodes("//*[local-name()='UnitTestResult']"))
        if($units.Count -ne 2){throw "Expected two diagnostic cases: $case"}
        $failed=0
        foreach($name in $testNames){
            $matched=@($units | Where-Object {$_.GetAttribute('testName') -ceq "ProceduralFlora.Tests.LegacyEnhancedTests.$name"})
            if($matched.Count -ne 1){throw "Missing or duplicate test: $case $name"}
            $outcome=$matched[0].GetAttribute('outcome')
            if($outcome -notin @('Passed','Failed')){throw "Incomplete test: $case $name $outcome"}
            if($outcome -eq 'Failed'){$failed++}
            $tests += [pscustomobject]@{Case=$case; Test=$name; Outcome=$outcome; ExitCode=$testExit}
        }
        if(($testExit -eq 0) -ne ($failed -eq 0) -or $testExit -notin @(0,1)){throw "Unexpected test runner exit: $case $testExit"}
        foreach($view in $views){foreach($engine in $engines){
            $rows += Export-Plate $dll $case $engine $view $true
            if($case -in @('A','D')){$rows += Export-Plate $dll $case $engine $view $false}
        }}
        $rows | Export-Csv -LiteralPath (Join-Path $out 'plates.csv') -NoTypeInformation -Encoding UTF8
        $tests | Export-Csv -LiteralPath (Join-Path $out 'tests.csv') -NoTypeInformation -Encoding UTF8
        $sources | Export-Csv -LiteralPath (Join-Path $out 'build-identities.csv') -NoTypeInformation -Encoding UTF8
        Remove-Item -LiteralPath $clone -Recurse -Force
    }
    if($rows.Count -ne 36 -or $tests.Count -ne 8){throw 'Incomplete diagnostic matrix.'}
    foreach($row in @($rows | Where-Object {$_.Kind -eq 'fixed' -and $_.Engine -eq 'Legacy' -and $_.Case -ne 'D'})){
        $ref=$rows | Where-Object {$_.Kind -eq 'fixed' -and $_.Case -eq 'D' -and $_.Engine -eq 'Legacy' -and $_.View -eq $row.View}
        $parity += Compare-Plate $row 'D fixed Legacy' $ref.SvgSha256 $ref.DxfSha256
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach($case in @('A','D')){
        $archiveName=if($case -eq 'A'){'le09-production-review-original.zip'}else{'le10-handoff-r1-production-review-original.zip'}
        $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $root "evidence/$archiveName"))
        try {
            foreach($row in @($rows | Where-Object {$_.Case -eq $case -and $_.Kind -eq 'historical'})){
                $hashes=@{}
                foreach($ext in @('svg','dxf')){
                    $name="$($row.Engine)-$($row.View).$ext"
                    $entry=@($zip.Entries | Where-Object {$_.Name -ceq $name})
                    if($entry.Count -ne 1){throw "Missing historical entry $name"}
                    $stream=$entry[0].Open()
                    try {$hashes[$ext]=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash}finally{$stream.Dispose()}
                }
                $parity += Compare-Plate $row $archiveName $hashes['svg'] $hashes['dxf']
            }
        } finally {$zip.Dispose()}
    }
    $parity | Export-Csv -LiteralPath (Join-Path $out 'parity.csv') -NoTypeInformation -Encoding UTF8
    if($parity.Count -ne 21){throw 'Incomplete parity report.'}
    $h=[Text.StringBuilder]::new()
    [void]$h.Append('<!doctype html><meta charset="utf-8"><title>LE11C hierarchy ablation</title><style>body{font:15px system-ui;margin:1.5rem;color:#242321;background:#fff}table{border-collapse:collapse;width:100%;table-layout:fixed}td,th{padding:7px;text-align:center;vertical-align:top;border:1px solid #ddd}img{width:100%;height:auto}a{color:#315d73}small{color:#555}</style><h1>LE11C — Hierarchy ablation</h1>')
    [void]$h.Append("<p>Seed: $seed · fixed 1:$Scale, A4 · same camera and rendering. B retains ground clearance; C retains LE10 rank-derived pull. <a href='tests.csv'>Diagnostic tests</a> · <a href='parity.csv'>Historical and Legacy parity</a> · <a href='plates.csv'>Exports</a></p><table><tr><th>View</th><th>Legacy</th>")
    foreach($case in $variants){[void]$h.Append("<th>$case — $($labels[$case])</th>")}; [void]$h.Append('</tr>')
    foreach($view in $views){
        [void]$h.Append("<tr><th>$view</th>")
        $stems=@("D-Legacy-$view-fixed")+@($variants | ForEach-Object {"$_-LegacyEnhanced-$view-fixed"})
        foreach($stem in $stems){[void]$h.Append("<td><a href='$stem.svg'><img src='$stem.svg' alt='$stem'></a><br><a href='$stem.dxf'>DXF</a></td>")}
        [void]$h.Append('</tr>')
    }
    [void]$h.Append('</table><p>Diagnostic test failures in deliberately altered variants are observations, not a release gate. Curvature, shading and texture have not been changed.</p>')
    [IO.File]::WriteAllText((Join-Path $out 'index.html'),$h.ToString(),$utf8)
    $mismatch=@($parity | Where-Object {!$_.SvgEqual -or !$_.DxfEqual})
    [pscustomobject]@{Release='LE11C'; Status='Complete'; Seed=$seed; FixedScale=$Scale; ManifestSha256=$manifestHash; Plates=$rows.Count; DiagnosticTests=$tests.Count; ParityPairs=$parity.Count; ParityMismatches=$mismatch.Count; LegacyFixedMismatches=@($mismatch | Where-Object {$_.Kind -eq 'fixed'}).Count; HistoricalMismatches=@($mismatch | Where-Object {$_.Kind -eq 'historical'}).Count} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'run-info.json') -Encoding UTF8
    if($mismatch.Count -gt 0){Write-Warning 'Parity mismatches: do not infer equivalence. Inspect parity.csv.'}
    Write-Host "Review complete: $out/index.html"
} finally {
    if(Test-Path -LiteralPath $work){Remove-Item -LiteralPath $work -Recurse -Force}
    foreach($relative in $entries.Keys){if((Get-FileHash -LiteralPath (Join-Path $root $relative)).Hash -ne $entries[$relative]){throw "Original project changed during experiment: $relative"}}
    if((Get-FileHash -LiteralPath $manifest).Hash -ne $manifestHash){throw 'Original manifest changed during experiment.'}
}
