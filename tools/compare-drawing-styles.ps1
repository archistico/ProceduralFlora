[CmdletBinding()]
param([ValidateSet('Quick','Full')][string]$Scope = 'Quick', [switch]$AllSeeds)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$out = Join-Path $root "artifacts/comparison-r26-$Scope-$stamp"
New-Item -ItemType Directory -Path $out | Out-Null
$gallery = Join-Path $PSScriptRoot 'review-gallery.ps1'
$jobs = @()
foreach ($style in @('BotanicalDetailed','DepthStudy','ArchitecturalOutline','OrganicSketch','ArchitecturalEngraving','FacetedSketch')) {
    $jobs += [pscustomobject]@{ Group = 'Elevation styles'; Id = "elevation-$style"; Drawing = $style; Plan = 'Inherit'; Lod = 'Illustrative'; PlanOnly = $false }
}
foreach ($plan in @('Inherit','CrownOutline','CrownAndBranches','BranchSkeleton','Stippled','BotanicalTexture')) {
    $jobs += [pscustomobject]@{ Group = 'Plan styles'; Id = "plan-$plan"; Drawing = 'BotanicalDetailed'; Plan = $plan; Lod = 'Illustrative'; PlanOnly = $true }
}
foreach ($lod in @('Symbolic','Architectural','Detailed')) {
    $jobs += [pscustomobject]@{ Group = 'Elevation styles'; Id = "lod-$lod"; Drawing = 'OrganicSketch'; Plan = 'Inherit'; Lod = $lod; PlanOnly = $false }
}
$expectedPerJob = $(if ($Scope -eq 'Quick') { 8 } else { 37 }) * $(if ($AllSeeds) { 3 } else { 1 })
$expected = $jobs.Count * $expectedPerJob
$rows = @()
$status = 'Failed'
$current = 'initialization'
function ConvertTo-HtmlText([string]$s) { [Net.WebUtility]::HtmlEncode($s) }
function Write-Index {
    $html = [Text.StringBuilder]::new()
    [void]$html.AppendLine('<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>ProceduralFlora R26 comparison</title><style>body{font:15px system-ui,sans-serif;background:#f3f1eb;color:#232722;margin:24px}h1{font-size:28px}h2{font-size:20px;margin-top:32px}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:12px}.sample{background:white;border:1px solid #d6d3ca;padding:10px;break-inside:avoid}.sample img{width:100%;height:280px;object-fit:contain;background:#f6f2e8}.meta{font-size:12px;color:#565a54;overflow-wrap:anywhere}a{color:#315d50}code{font-size:12px}</style><body>')
    [void]$html.AppendLine("<h1>ProceduralFlora R26 — comparative gallery</h1><p>$(ConvertTo-HtmlText $Scope): $($rows.Count)/$expected cases from completed batches. Structural generation status: $(ConvertTo-HtmlText $status). Visual approval remains separate.</p><p>Same seed, variant and azimuth 31 degrees; auto-fit pages may have different physical scales. Compare scale labels, not apparent thumbnail size. Times include CLI startup; not isolated rendering benchmarks.</p>")
    foreach ($group in ($rows | Group-Object -Property Group,Family,Variant,Seed,View)) {
        [void]$html.AppendLine("<h2>$(ConvertTo-HtmlText $group.Name)</h2><div class='grid'>")
        foreach ($row in $group.Group) {
            $svg = ConvertTo-HtmlText ($row.Batch + '/' + $row.Svg)
            $dxf = ConvertTo-HtmlText ($row.Batch + '/' + $row.Dxf)
            $caption = ConvertTo-HtmlText ("$($row.DrawingStyle) / $($row.PlanStyle) / $($row.DetailLevel)")
            [void]$html.AppendLine("<div class='sample'><strong>$caption</strong><a href='$svg'><img loading='lazy' src='$svg' alt='$caption'></a><div class='meta'>1:$(ConvertTo-HtmlText $row.SvgScale) · $(ConvertTo-HtmlText $row.PolylineCount) polylines · $(ConvertTo-HtmlText $row.FillPathCount) fills · $(ConvertTo-HtmlText $row.TotalMs) ms<br>SVG $(ConvertTo-HtmlText $row.SvgBytes) bytes · DXF $(ConvertTo-HtmlText $row.DxfBytes) bytes<br><a href='$svg'>SVG</a> · <a href='$dxf'>DXF</a></div></div>")
        }
        [void]$html.AppendLine('</div>')
    }
    [void]$html.AppendLine('</body></html>')
    $html.ToString() | Set-Content -LiteralPath (Join-Path $out 'index.html') -Encoding UTF8
}
try {
    foreach ($job in $jobs) {
        $current = $job.Id
        $dir = Join-Path $out $job.Id
        $arguments = @{ DrawingStyle = $job.Drawing; PlanStyle = $job.Plan; DetailLevel = $job.Lod; PlanOnly = $job.PlanOnly; OutputDirectory = $dir; Representative = ($Scope -eq 'Quick'); AllSeeds = [bool]$AllSeeds }
        & $gallery @arguments
        $result = Get-Content -LiteralPath (Join-Path $dir 'gallery-status.json') -Raw | ConvertFrom-Json
        $batch = @(Import-Csv -LiteralPath (Join-Path $dir 'gallery.csv'))
        if ($result.Status -ne 'Passed' -or $result.Completed -ne $expectedPerJob -or $batch.Count -ne $expectedPerJob) { throw "Unexpected gallery result for $current" }
        foreach ($entry in $batch) {
            foreach ($kind in @('Svg','Dxf')) {
                $path = Join-Path $dir ($entry.$kind)
                $hashColumn = $kind + 'Sha256'
                if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.$hashColumn) { throw "Hash mismatch: $path" }
            }
            $entry | Add-Member -NotePropertyName Batch -NotePropertyValue $job.Id
            $entry | Add-Member -NotePropertyName Group -NotePropertyValue $job.Group
        }
        $rows += $batch
        $rows | Export-Csv -LiteralPath (Join-Path $out 'comparison.csv') -NoTypeInformation -Encoding UTF8
        Write-Index
    }
    if ($rows.Count -ne $expected) { throw 'Unexpected total comparison case count' }
    $status = 'Passed'
} finally {
    [pscustomobject]@{ Release='R26'; Status=$status; Scope=$Scope; Expected=$expected; Completed=$rows.Count; LastBatch=$current; VisualApproval='Pending' } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'comparison-status.json') -Encoding UTF8
    Write-Index
    Write-Host "Comparison evidence: $out"
}
