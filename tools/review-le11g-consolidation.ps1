[CmdletBinding()]
param(
    [string]$OrientationDirectory='artifacts/le11f1-orientation-review',
    [string]$InkDirectory='artifacts/le11f-ink-review',
    [string]$OutDirectory='artifacts/le11g-consolidation'
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version 2
$root=Split-Path -Parent $PSScriptRoot
$orientation=[IO.Path]::GetFullPath($OrientationDirectory)
$ink=[IO.Path]::GetFullPath($InkDirectory)
$out=[IO.Path]::GetFullPath($OutDirectory)
$zip=$out+'.zip'
foreach($source in @($orientation,$ink)){
    $prefix=$source.TrimEnd([char[]]@([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar))+[IO.Path]::DirectorySeparatorChar
    if($out.Equals($source,[StringComparison]::OrdinalIgnoreCase) -or $out.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) -or $zip.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)){throw 'Output must not be inside an input review directory.'}
}
if((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $zip)){throw 'Choose a new OutDirectory (directory and ZIP must not exist).'}
if(-not (Test-Path -LiteralPath $orientation -PathType Container)){throw 'Existing LE11F1 output not found. Supply -OrientationDirectory pointing to the existing review folder.'}
$invariant=[Globalization.CultureInfo]::InvariantCulture
$utf8=New-Object System.Text.UTF8Encoding($false)
$cases=@('Round','Spreading','Irregular')
$views=@('Elevation','Side','Plan','Axonometric')
$orientations=@('Quadrant','Yaw','YawPitch','YawPitchRoll')
$inks=@('Full-None','Full-Detail','Full-Hatch','Full-Both','Selective-None','Selective-Detail','Selective-Hatch','Selective-Both')
function Hash([string]$p){ (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant() }
function Assert-Condition([bool]$ok,[string]$message){if(-not $ok){throw $message}}
function Read-Lab([string]$dir,[string]$release){
    $hashes=@{}
    foreach($line in Get-Content -LiteralPath (Join-Path $dir 'MANIFEST.sha256')){
        if($line -cnotmatch '^([0-9a-f]{64})  ([A-Za-z0-9_.-]+)$'){throw "Invalid manifest entry: $release / $line"}
        $digest=$Matches[1];$name=$Matches[2]
        if($name -in @('.','..','MANIFEST.sha256') -or $hashes.ContainsKey($name)){throw "Invalid or duplicate file: $name"}
        $p=Join-Path $dir $name
        Assert-Condition ((Test-Path -LiteralPath $p -PathType Leaf) -and (Hash $p) -ceq $digest) "Hash mismatch: $release / $name"
        $hashes[$name]=$digest
    }
    $files=@(Get-ChildItem -LiteralPath $dir -File -Force)
    Assert-Condition ($hashes.Count -eq 122 -and $files.Count -eq 123 -and @(Get-ChildItem -LiteralPath $dir -Directory -Force).Count -eq 0) "Unexpected file count: $release"
    Assert-Condition ($hashes.ContainsKey('index.html') -and $hashes.ContainsKey('report.json')) "Missing report: $release"
    $r=Get-Content -LiteralPath (Join-Path $dir 'report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-Condition ($r.Release -ceq $release -and $r.Status -ceq 'Complete' -and $r.PaperScale -eq 100 -and $r.Projections -eq 120 -and $r.LayoutChecks -eq 3 -and @($r.Views).Count -eq 120) "Unexpected report: $release"
    $expected=@{}
    foreach($case in $cases){foreach($view in $views){
        if($release -ceq 'LE11F1'){
            foreach($variant in @('Legacy','Enhanced')){$expected["$case-$view-$variant-Neutral.svg"]=$true}
            foreach($variant in $orientations){foreach($mode in @('Neutral','Ink')){$expected["$case-$view-$variant-$mode.svg"]=$true}}
        }else{
            foreach($variant in (@('Legacy','Enhanced')+$inks)){$expected["$case-$view-$variant.svg"]=$true}
        }
    }}
    foreach($row in $r.Views){
        $name=[string]$row.File
        if($release -ceq 'LE11F1'){$declared="$($row.Case)-$($row.View)-$($row.Variant)-$($row.Mode).svg"}
        else{$declared="$($row.Case)-$($row.View)-$($row.Variant).svg"}
        Assert-Condition ($name -ceq $declared -and $expected.ContainsKey($name) -and $hashes.ContainsKey($name) -and $hashes[$name] -ceq $row.Sha256) "Invalid SVG record: $release / $name"
        $expected.Remove($name)
    }
    Assert-Condition ($expected.Count -eq 0) "Incomplete SVG matrix: $release"
    return [pscustomobject]@{Report=$r;Hashes=$hashes;Path=$dir}
}
function Depth-Row($case,$view,$variant,$d){
    $n=[int]$d.Overlaps;$diff=[int]$d.Disagreements;$significant=[int]$d.SignificantDisagreements;$gap=[double]$d.MaxGap
    Assert-Condition ($n -ge 0 -and $diff -ge 0 -and $diff -le $n -and $significant -ge 0 -and $significant -le $diff -and -not [double]::IsNaN($gap) -and -not [double]::IsInfinity($gap) -and $gap -ge 0) 'Invalid depth counters.'
    $percent=$null
    if($n -gt 0){$percent=100.0*$significant/$n}
    [pscustomobject]@{Case=$case;View=$view;Variant=$variant;Overlaps=$n;Disagreements=$diff;Significant=$significant;SignificantPercent=$percent;MaxGapWorldUnits=$gap;MaxGapMetres=$gap/10.0}
}
# Verify the shipped package before using any local evidence; artifacts are intentionally outside the package manifest.
$count=0
foreach($line in Get-Content -LiteralPath (Join-Path $root 'MANIFEST.sha256')){
    if($line -cnotmatch '^([0-9a-f]{64})  (.+)$'){throw 'Invalid package manifest.'}
    $digest=$Matches[1];$name=$Matches[2]
    Assert-Condition ((Hash (Join-Path $root $name)) -ceq $digest) "Package hash mismatch: $name"
    $count++
}
$f1=Read-Lab $orientation 'LE11F1'
$f=$null
if(Test-Path -LiteralPath $ink -PathType Container){$f=Read-Lab $ink 'LE11F'}
$depth=@();$keys=@{}
foreach($a in $f1.Report.Audits){
    $key="$($a.Case)/$($a.View)/$($a.Variant)"
    Assert-Condition (($a.Case -cin $cases) -and ($a.View -cin $views) -and ($a.Variant -cin $orientations) -and -not $keys.ContainsKey($key)) "Invalid depth row: $key"
    $keys[$key]=$true
    $depth+=Depth-Row $a.Case $a.View $a.Variant $a.Depth
}
Assert-Condition ($depth.Count -eq 48) 'Expected 48 F1 depth rows.'
$fDepth=@()
if($null -ne $f){
    $keys=@{}
    foreach($a in $f.Report.DepthChecks){
        $key="$($a.Case)/$($a.View)"
        Assert-Condition (($a.Case -cin $cases) -and ($a.View -cin $views) -and -not $keys.ContainsKey($key)) "Invalid F depth row: $key"
        $keys[$key]=$true
        $fDepth+=Depth-Row $a.Case $a.View 'O2-Crown-Quadrant' $a
    }
    Assert-Condition ($fDepth.Count -eq 12) 'Expected 12 F depth rows.'
}
$summary=@(foreach($variant in $orientations){
    $g=@($depth | Where-Object {$_.Variant -ceq $variant})
    $n=($g | Measure-Object -Property Overlaps -Sum).Sum
    $s=($g | Measure-Object -Property Significant -Sum).Sum
    $d=($g | Measure-Object -Property Disagreements -Sum).Sum
    $pct=$null;if($n -gt 0){$pct=100.0*$s/$n}
    [pscustomobject]@{Variant=$variant;Panels=$g.Count;Overlaps=$n;Disagreements=$d;Significant=$s;SignificantPercent=$pct;MaxGapMetres=($g | Measure-Object -Property MaxGapMetres -Maximum).Maximum}
})
# Preserve original bytes in separate directories; do not normalize or regenerate the original manifests.
[void](New-Item -ItemType Directory -Path $out)
foreach($lab in @($f1,$f)){
    if($null -eq $lab){continue}
    $dest=Join-Path $out $lab.Report.Release
    [void](New-Item -ItemType Directory -Path $dest)
    foreach($name in (@($lab.Hashes.Keys)+@('MANIFEST.sha256'))){
        Copy-Item -LiteralPath (Join-Path $lab.Path $name) -Destination (Join-Path $dest $name)
        Assert-Condition ((Hash (Join-Path $lab.Path $name)) -ceq (Hash (Join-Path $dest $name))) "Copy mismatch: $name"
    }
}
$report=[ordered]@{Release='LE11G';Status='EvidenceCollected';PackageHashes=$count;F1OriginalManifest=122;FOriginalManifest=0;F1Depth=$depth;FDepth=$fDepth;F1DepthSummary=$summary;VisualDecision='Open';Production='LE11C2';Note='Sampled depth; no actual visibility correction. No automatic visual selection.'}
if($null -ne $f){$report.FOriginalManifest=122}
[IO.File]::WriteAllText((Join-Path $out 'summary.json'),($report | ConvertTo-Json -Depth 8)+"`n",$utf8)
$h=New-Object Text.StringBuilder
[void]$h.Append('<!doctype html><html lang="it"><meta charset="utf-8"><title>LE11G - Consolidamento</title><style>body{font:15px system-ui;margin:20px;background:white;color:#222}table{border-collapse:collapse;width:100%;table-layout:fixed;margin:1em 0}td,th{border:1px solid #ccc;padding:6px;text-align:center}img{display:block;width:100%;height:auto}th:first-child{width:90px}h2{margin-top:32px}</style><h1>LE11G - Consolidamento estetico</h1><p>Output originali verificati, senza rigenerazione. Le colonne F1 hanno lo stesso frame. I riferimenti Legacy/Enhanced sono fisici neutri, non render produttivi. F e F1 hanno risoluzioni diverse: confrontare i fattori entro ciascun laboratorio.</p><p><a href="LE11F1/index.html">Tutte le tavole F1</a> | <a href="summary.json">Audit JSON</a></p>')
if($null -ne $f){[void]$h.Append('<p><a href="LE11F/index.html">Tutte le tavole F (contorni e texture)</a></p>')}else{[void]$h.Append('<p>LE11F non presente: scelta isolata dei segni ancora aperta. Non viene rigenerato.</p>')}
foreach($case in $cases){
    [void]$h.Append("<h2>$case - orientamento</h2><table><tr><th>Vista</th><th>Legacy</th><th>Quadrant</th><th>Yaw</th><th>YawPitch</th><th>YawPitchRoll</th></tr>")
    foreach($view in $views){foreach($mode in @('Neutral','Ink')){
        [void]$h.Append("<tr><th>$view / $mode</th>")
        $files=@("$case-$view-Legacy-Neutral.svg")+@(foreach($variant in $orientations){"$case-$view-$variant-$mode.svg"})
        foreach($file in $files){[void]$h.Append("<td><a href='LE11F1/$file'><img loading='lazy' src='LE11F1/$file' alt='$file'></a></td>")}
        [void]$h.Append('</tr>')
    }}
    [void]$h.Append('</table>')
}
[void]$h.Append('<h2>Profondita campionata F1</h2><p>Discordanze significative: distanza frontale superiore a 0.5 unita mondo (5 cm). Denominatore: soli campioni sovrapposti con hit. La percentuale aggregata pesa i campioni, non gli alberi o le viste; non e una misura di errore grafico finale.</p><table><tr><th>Variante</th><th>Sovrapposti</th><th>Discordanti</th><th>Significativi</th><th>% significativi</th><th>Gap massimo (m)</th></tr>')
foreach($a in $summary){
    $pct='n/d';if($null -ne $a.SignificantPercent){$pct=$a.SignificantPercent.ToString('0.00',$invariant)}
    $gap=$a.MaxGapMetres.ToString('0.000',$invariant)
    [void]$h.Append("<tr><td>$($a.Variant)</td><td>$($a.Overlaps)</td><td>$($a.Disagreements)</td><td>$($a.Significant)</td><td>$pct</td><td>$gap</td></tr>")
}
[void]$h.Append('</table><p>Scelta estetica aperta. Nessuna variante viene promossa in base ai soli contatori.</p></html>')
[IO.File]::WriteAllText((Join-Path $out 'index.html'),$h.ToString(),$utf8)
# The outer manifest covers the copied original manifests as well as the new review files.
$outer=@(Get-ChildItem -LiteralPath $out -Recurse -File | Sort-Object FullName | ForEach-Object {
    $relative=$_.FullName.Substring($out.Length).TrimStart([char[]]@([IO.Path]::DirectorySeparatorChar,[IO.Path]::AltDirectorySeparatorChar)).Replace('\','/')
    (Hash $_.FullName)+'  '+$relative
})
[IO.File]::WriteAllLines((Join-Path $out 'MANIFEST.sha256'),[string[]]$outer,$utf8)
# The output index and original evidence are compressed together; no source files are modified.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($out,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
$z=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    $expectedCount=126;if($null -ne $f){$expectedCount=249}
    Assert-Condition (@($z.Entries | Where-Object {$_.Name -ne ''}).Count -eq $expectedCount) 'Unexpected consolidation ZIP count.'
    $sha=[Security.Cryptography.SHA256]::Create()
    try{
        foreach($entry in $z.Entries){
            if($entry.Name -eq ''){continue}
            $normalized=$entry.FullName.Replace('\','/');$relative=$normalized.Substring($normalized.IndexOf('/')+1)
            $stream=$entry.Open()
            try{$digest=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant()}finally{$stream.Dispose()}
            Assert-Condition ($digest -ceq (Hash (Join-Path $out $relative))) "ZIP copy mismatch: $relative"
        }
    }finally{$sha.Dispose()}
}finally{$z.Dispose()}
Write-Host "LE11G: package $count hashes verified; F1 122/122; 48 depth rows; F included: $($null -ne $f)."
Write-Host "Open: $(Join-Path $out 'index.html')"
Write-Host "Evidence ZIP: $zip"
