[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/ProceduralFlora.Cli/ProceduralFlora.Cli.csproj'
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$out = Join-Path $root "artifacts/readme-previews-r34f-d-r1-$stamp"
$preview = Join-Path $out 'previews'
New-Item -ItemType Directory -Force -Path $preview | Out-Null
$jobs = @()
function New-PreviewCase([string]$Id,[string]$Caption,[string[]]$Arguments,[bool]$Featured=$false,[bool]$CheckLocal=$false) {
    [pscustomobject]@{ Id=$Id; Caption=$Caption; Arguments=$Arguments; Featured=$Featured; CheckLocal=$CheckLocal }
}
$tree = @('--type','BroadleafTree','--variant','Spreading','--view','Elevation')
foreach ($style in @('BotanicalDetailed','DepthStudy','ArchitecturalOutline','OrganicSketch','ArchitecturalEngraving','FacetedSketch')) {
    $jobs += New-PreviewCase "style-$style" $style ($tree + @('--drawingstyle',$style)) ($style -in @('ArchitecturalOutline','ArchitecturalEngraving'))
}
foreach ($plan in @('Inherit','CrownOutline','CrownAndBranches','BranchSkeleton','Stippled','BotanicalTexture')) {
    $jobs += New-PreviewCase "plan-$plan" "Plan - $plan" @('--type','BroadleafTree','--variant','Spreading','--view','Plan','--planstyle',$plan) ($plan -eq 'CrownAndBranches')
}
$jobs += New-PreviewCase 'local-depth' 'Local foliage depth (no solid fills)' ($tree + @('--drawingstyle','ArchitecturalEngraving','--localdepth')) $false $true
$jobs += New-PreviewCase 'solid-shadows' 'Neutral grey solid shadows' ($tree + @('--drawingstyle','ArchitecturalEngraving','--fills','--fillthreshold','0.7'))
$jobs += New-PreviewCase 'conifer' 'Tiered conifer' @('--type','ConiferTree','--variant','Tiered','--view','Elevation','--drawingstyle','OrganicSketch','--localdepth') $false $true
$jobs += New-PreviewCase 'wood-original' 'Original bare skeleton' ($tree + @('--leafless'))
$jobs += New-PreviewCase 'wood-harmonic-junctions' 'Harmonic branches and smooth junctions' ($tree + @('--leafless','--harmonicbranches','--smoothjunctions')) $true
$jobs += New-PreviewCase 'wood-monopodial' 'Experimental monopodial architecture' ($tree + @('--leafless','--architecture','Monopodial'))
$jobs += New-PreviewCase 'wood-sympodial' 'Experimental sympodial architecture' ($tree + @('--leafless','--architecture','Sympodial'))
$jobs += New-PreviewCase 'agave' 'Grounded agave, developing organs' @('--type','Agave','--variant','OpenRosette','--view','Elevation','--developingorgans','--growth','0.65') $true
$jobs += New-PreviewCase 'fern' 'Developing fern' @('--type','Fern','--variant','Arching','--view','Axonometric','--developingorgans','--growth','0.75')
$jobs += New-PreviewCase 'flower' 'Vogel flower disk pattern' @('--type','FloweringHerb','--variant','Daisy','--view','Plan','--developingorgans') $true
$jobs += New-PreviewCase 'sheet' 'Elevation and plan, Modulor scale figure' @('--type','BroadleafTree','--variant','Spreading','--view','Sheet','--drawingstyle','OrganicSketch','--planstyle','CrownAndBranches','--figure')
$jobs += New-PreviewCase 'composition' 'Landscape composition' @('--type','Composition','--view','Axonometric','--drawingstyle','OrganicSketch')
$rows = @()
$status = 'Failed'
$current = 'manifest'
function ConvertTo-HtmlText([string]$s) { [Net.WebUtility]::HtmlEncode($s) }
function Invoke-PreviewDotnet([string]$LogPath, [string[]]$DotnetArgs) {
    $previous = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & dotnet @DotnetArgs 2>&1 | ForEach-Object { $_.ToString() } | Out-File -LiteralPath $LogPath -Encoding utf8
        $code = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previous }
    return $code
}
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK not found.' }
    # Verify the packaged inputs before rendering; retain their exact manifest as provenance.
    $sourceManifest = Join-Path $root 'MANIFEST.sha256'
    foreach ($line in Get-Content -LiteralPath $sourceManifest) {
        if ($line -notmatch '^([0-9a-f]{64})  (.+)$') { throw "Invalid input manifest line: $line" }
        $expectedHash = $Matches[1]
        $file = Join-Path $root $Matches[2]
        if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expectedHash) { throw "Input hash mismatch: $file" }
    }
    Copy-Item -LiteralPath $sourceManifest -Destination (Join-Path $out 'SOURCE-MANIFEST.sha256')
    $current = 'sdk'
    if ((Invoke-PreviewDotnet -LogPath (Join-Path $out 'sdk.log') -DotnetArgs @('--info')) -ne 0) { throw 'SDK inspection failed.' }
    $current = 'build'
    # Rebuild exactly once from this checkout; all previews then use that build.
    $buildCode = Invoke-PreviewDotnet -LogPath (Join-Path $out 'build.log') -DotnetArgs @('build',$project,'-c','Release','-t:Rebuild')
    if ($buildCode -ne 0) { throw 'CLI build failed. See build.log.' }
    foreach ($job in $jobs) {
        $current = $job.Id
        $svgPath = Join-Path $preview ($job.Id + '.svg')
        $cliArgs = @('--seed','Quercolia ventosa','--azimuth','31','--profile','Custom','--lod','Illustrative','--out',$svgPath) + $job.Arguments
        if ($job.CheckLocal) { $cliArgs += @('--diagnostics',(Join-Path $out ($job.Id + '-debug'))) }
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $code = Invoke-PreviewDotnet -LogPath (Join-Path $out ($job.Id + '.log')) -DotnetArgs (@('run','--project',$project,'-c','Release','--no-build','--no-restore','--') + $cliArgs)
        $watch.Stop()
        if ($code -ne 0) { throw "CLI failed: $current" }
        [xml]$svg = Get-Content -LiteralPath $svgPath -Raw
        if ($svg.DocumentElement.LocalName -ne 'svg' -or $svg.SelectNodes("//*[local-name()='polyline']").Count -eq 0) { throw "Invalid or empty SVG: $current" }
        $local = 'Not requested'
        if ($job.CheckLocal) {
            $diag = Get-Content -LiteralPath (Join-Path $out ($job.Id + '-debug.json')) -Raw | ConvertFrom-Json
            if ($diag.LocalDepthRequested -ne $true -or $diag.LocalDepthActive -ne $true) { throw "Expected active local depth: $current ($($diag.LocalDepthReason))" }
            $local = 'Active'
        }
        $rows += [pscustomobject]@{ Id=$job.Id; Caption=$job.Caption; Arguments=($cliArgs -join ' '); Featured=$job.Featured; LocalDepth=$local; Bytes=(Get-Item -LiteralPath $svgPath).Length; Polylines=$svg.SelectNodes("//*[local-name()='polyline']").Count; TotalMs=$watch.ElapsedMilliseconds; SHA256=(Get-FileHash -LiteralPath $svgPath -Algorithm SHA256).Hash.ToLowerInvariant() }
        $rows | Export-Csv -LiteralPath (Join-Path $out 'previews.csv') -NoTypeInformation -Encoding UTF8
        Write-Host "OK $current ($($rows.Count)/$($jobs.Count))"
    }
    if ($rows.Count -ne $jobs.Count) { throw 'Incomplete preview matrix.' }
    # Candidate Markdown is ready for publication only after review. No shipped files are overwritten.
    $markdown = @('<!-- BEGIN GENERATED PREVIEWS -->','','Generated from the Core/CLI of this checkout using the default Legacy engine, seed `Quercolia ventosa`, azimuth 31 degrees; auto-fit, not equal print scale.','')
    foreach ($r in ($rows | Where-Object Featured)) {
        $markdown += "![$($r.Caption)](docs/previews/$($r.Id).svg)"
        $markdown += ''
    }
    $markdown += '<!-- END GENERATED PREVIEWS -->'
    $markdown | Set-Content -LiteralPath (Join-Path $out 'README-snippet.md') -Encoding utf8
    $current = 'complete'
    $status = 'Passed'
} finally {
    $html = [Text.StringBuilder]::new()
    [void]$html.AppendLine('<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>ProceduralFlora R34F-D-R2 preview candidates</title><style>body{font:15px system-ui,sans-serif;background:#f3f1eb;color:#232722;margin:24px}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:16px}article{background:white;border:1px solid #d6d3ca;padding:12px}img{width:100%;height:340px;object-fit:contain;background:#f6f2e8}small{overflow-wrap:anywhere;display:block;color:#54574e}h2{font-size:16px}</style>')
    [void]$html.AppendLine("<h1>R34F-D-R2 - actual CLI preview candidates</h1><p>$(ConvertTo-HtmlText $status): $($rows.Count)/$($jobs.Count). Visual approval pending. Auto-fit pages, not equal print scale. Timings include CLI startup.</p><main>")
    foreach ($r in $rows) {
        $file = "previews/$($r.Id).svg"
        [void]$html.AppendLine("<article><h2>$(ConvertTo-HtmlText $r.Caption)</h2><a href='$file'><img loading='lazy' src='$file' alt='$(ConvertTo-HtmlText $r.Caption)'></a><small>$(ConvertTo-HtmlText $r.LocalDepth) | $($r.Polylines) polylines | $($r.Bytes) bytes | $($r.TotalMs) ms</small><small>$(ConvertTo-HtmlText $r.Arguments)</small></article>")
    }
    [void]$html.AppendLine('</main></html>')
    $html.ToString() | Set-Content -LiteralPath (Join-Path $out 'index.html') -Encoding utf8
    [pscustomobject]@{ Release='R34F-D-R2'; Status=$status; Expected=$jobs.Count; Completed=$rows.Count; LastCase=$current; VisualApproval='Pending' } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'status.json') -Encoding utf8
    $manifestLines = foreach ($file in (Get-ChildItem -LiteralPath $out -Recurse -File | Sort-Object FullName)) {
        $relative = $file.FullName.Substring($out.Length + 1).Replace('\','/')
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $relative"
    }
    $manifestLines | Set-Content -LiteralPath (Join-Path $out 'MANIFEST.sha256') -Encoding ascii
    Write-Host "Preview candidates: $out"
}
