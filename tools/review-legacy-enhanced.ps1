[CmdletBinding()]
param([string]$Seed='Quercolia ventosa',
    [string]$OutDirectory='artifacts/le11c2-production-review')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$out=[IO.Path]::GetFullPath($OutDirectory)
if(Test-Path -LiteralPath $out){throw 'Choose a new output directory.'}
& dotnet build (Join-Path $root 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
$dll=Join-Path $root 'src/ProceduralFlora.Cli/bin/Release/net10.0/flora.dll'
if(!(Test-Path -LiteralPath $dll -PathType Leaf)){throw "Missing $dll"}
New-Item -ItemType Directory -Path $out | Out-Null
[pscustomobject]@{Release='LE11C2'; Seed=$Seed; ManifestSha256=(Get-FileHash -LiteralPath (Join-Path $root 'MANIFEST.sha256')).Hash; CliSha256=(Get-FileHash -LiteralPath $dll).Hash; CoreSha256=(Get-FileHash -LiteralPath (Join-Path (Split-Path -Parent $dll) 'ProceduralFlora.Core.dll')).Hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'review-version.json') -Encoding UTF8
$rows=@()
$modes=@('Legacy','LegacyEnhanced')
$views=@('Elevation','Plan','Axonometric')
foreach($view in $views){
    foreach($mode in $modes){
        $stem="$mode-$view"; $svg=Join-Path $out "$stem.svg"; $dxf=Join-Path $out "$stem.dxf"
        $cliArgs=@('--type','BroadleafTree','--seed',$Seed,'--variant','Round','--view',$view,'--azimuth','31','--drawingstyle','ArchitecturalEngraving','--nodims','--out',$svg,'--dxf',$dxf)
        $cliArgs+=@('--massengine',$mode)
        $watch=[Diagnostics.Stopwatch]::StartNew()
        $log=@(& dotnet $dll @cliArgs); $exit=$LASTEXITCODE; $watch.Stop()
        $log | Set-Content -LiteralPath (Join-Path $out "$stem.log") -Encoding UTF8
        if($exit -ne 0){throw "Drawing failed: $stem ($exit)"}
        [xml]$doc=Get-Content -LiteralPath $svg -Raw
        if($doc.DocumentElement.LocalName -ne 'svg' -or !(Test-Path -LiteralPath $dxf)){throw "Invalid export: $stem"}
        $g=$null; $r=$null; $strokes=$null
        if(($log -join ' ') -match '(\d+) strokes, generate (\d+) ms, render (\d+) ms'){$strokes=[int]$Matches[1];$g=[int]$Matches[2];$r=[int]$Matches[3]}
        $rows += [pscustomobject]@{Mode=$mode;View=$view;ProcessSeconds=[Math]::Round($watch.Elapsed.TotalSeconds,3);GenerateMs=$g;RenderMs=$r;Strokes=$strokes;SvgBytes=(Get-Item -LiteralPath $svg).Length;DxfBytes=(Get-Item -LiteralPath $dxf).Length;SvgSha256=(Get-FileHash -LiteralPath $svg).Hash;DxfSha256=(Get-FileHash -LiteralPath $dxf).Hash}
    }
}
$rows | Export-Csv -LiteralPath (Join-Path $out 'comparison.csv') -NoTypeInformation -Encoding UTF8
$h=[Text.StringBuilder]::new()
[void]$h.Append('<!doctype html><meta charset="utf-8"><title>LE11C2 production comparison</title><style>body{font:15px system-ui;margin:1.5rem}table{border-collapse:collapse}td,th{padding:10px;text-align:center;vertical-align:top}img{width:300px;max-width:100%;height:auto}</style><h1>LE11C2 — Actual broadleaf renderer</h1><p>Seed: '+[Net.WebUtility]::HtmlEncode($Seed)+'. Same seed, variant and camera in each row; auto-fit paper scale may differ. Fresh process per plate; not a GUI latency benchmark. <a href="comparison.csv">Timings and sizes</a>.</p><table><tr><th>View</th>')
foreach($mode in $modes){[void]$h.Append("<th>$mode</th>")}; [void]$h.Append('</tr>')
foreach($view in $views){[void]$h.Append("<tr><th>$view</th>"); foreach($mode in $modes){$stem="$mode-$view"; $row=$rows | Where-Object {$_.Mode -eq $mode -and $_.View -eq $view}; [void]$h.Append("<td><a href='$stem.svg'><img src='$stem.svg' alt='$stem'></a><br>$($row.ProcessSeconds) s · $($row.Strokes) strokes<br><a href='$stem.dxf'>DXF</a></td>")}; [void]$h.Append('</tr>')}
[void]$h.Append('</table>')
$h.ToString() | Set-Content -LiteralPath (Join-Path $out 'index.html') -Encoding UTF8
Write-Host "Review generated: $out"
