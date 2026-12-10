[CmdletBinding()]
param([switch]$SkipManifest, [switch]$XmlDocumentation)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$expectedTests = 361
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$results = Join-Path $root 'artifacts/test-results'
$run = Join-Path $results "R22-$stamp"
New-Item -ItemType Directory -Path $run -Force | Out-Null
$trx = Join-Path $run 'tests.trx'
$stage = 'initialization'
$status = 'Failed'
$transcribing = $false
# Keep the console visible while capturing native stdout/stderr independently of the transcript.
function Invoke-DotnetLogged {
    param([string]$LogName, [string[]]$DotnetArgs)
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & dotnet @DotnetArgs 2>&1 | ForEach-Object { $_.ToString() } | Tee-Object -FilePath (Join-Path $run $LogName) | Out-Host
        $nativeExit = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previousPreference
    }
    return $nativeExit
}
Push-Location $root
try {
    Start-Transcript -LiteralPath (Join-Path $run 'validation.txt') | Out-Null
    $transcribing = $true
    $stage = 'manifest'
    if (-not $SkipManifest) {
        $count = 0
        foreach ($line in Get-Content -LiteralPath 'MANIFEST.sha256') {
            if ($line -notmatch '^([0-9a-f]{64})  (.+)$') { throw "Invalid manifest entry: $line" }
            $expected = $Matches[1]
            $relative = $Matches[2]
            $path = Join-Path $root $relative
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing: $relative" }
            $actual = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
            if ($actual -ne $expected) { throw "SHA-256 mismatch: $relative" }
            $count++
        }
        Write-Host "Manifest: $count/$count SHA-256 verified"
    } else { Write-Warning 'Manifest verification explicitly skipped.' }
    $stage = 'SDK'
    $sdkExit = Invoke-DotnetLogged -LogName 'sdk.log' -DotnetArgs @('--info')
    if ($sdkExit -ne 0) { throw 'dotnet --info failed' }
    $stage = 'restore'
    $restoreExit = Invoke-DotnetLogged -LogName 'restore.log' -DotnetArgs @('restore','ProceduralFlora.sln')
    if ($restoreExit -ne 0) { throw 'Restore failed' }
    $stage = 'resolved dependencies'
    $projects = @(Get-ChildItem -LiteralPath (Join-Path $root 'src'), (Join-Path $root 'tests') -Recurse -Filter '*.csproj' -File | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
    $packages = foreach ($project in $projects) {
        $assets = Join-Path $project.DirectoryName 'obj/project.assets.json'
        if (-not (Test-Path -LiteralPath $assets -PathType Leaf)) { throw "Missing restore assets for $($project.Name)" }
        $data = Get-Content -LiteralPath $assets -Raw | ConvertFrom-Json
        foreach ($library in $data.libraries.PSObject.Properties) {
            if ($library.Value.type -eq 'package') {
                [pscustomobject]@{ Project = $project.BaseName; PackageVersion = $library.Name }
            }
        }
    }
    $packages | Sort-Object Project,PackageVersion | Export-Csv -LiteralPath (Join-Path $run 'resolved-packages.csv') -NoTypeInformation -Encoding UTF8
    $stage = 'build'
    $buildExit = Invoke-DotnetLogged -LogName 'build.log' -DotnetArgs @('build','ProceduralFlora.sln','-c','Release','--no-restore','-t:Rebuild')
    if ($buildExit -ne 0) { throw 'Build failed' }
    $stage = 'tests'
    $testExit = Invoke-DotnetLogged -LogName 'tests.log' -DotnetArgs @('test','tests/ProceduralFlora.Tests/ProceduralFlora.Tests.csproj','-c','Release','--no-build','--no-restore','--results-directory',$run,'--logger','trx;LogFileName=tests.trx')
    if (-not (Test-Path -LiteralPath $trx -PathType Leaf)) { throw "No TRX produced (exit $testExit)" }
    [xml]$testResult = Get-Content -LiteralPath $trx -Raw
    $counters = $testResult.SelectSingleNode("/*[local-name()='TestRun']/*[local-name()='ResultSummary']/*[local-name()='Counters']")
    if ($null -eq $counters) { throw 'TRX counters missing' }
    $counts = [ordered]@{}
    foreach ($key in @('total','executed','passed','failed')) {
        $value = 0
        if (-not [int]::TryParse($counters.GetAttribute($key), [ref]$value) -or $value -lt 0) { throw "Invalid TRX counter: $key" }
        $counts[$key] = $value
    }
    [pscustomobject]@{ Expected = $expectedTests; Total = $counts.total; Executed = $counts.executed; Passed = $counts.passed; Failed = $counts.failed; ExitCode = $testExit } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'test-summary.json') -Encoding UTF8
    Write-Host "TRX: $($counts.passed) passed / $($counts.total) total; expected $expectedTests; executed $($counts.executed); failed $($counts.failed)"
    if ($testExit -ne 0 -or $counts.total -ne $expectedTests -or $counts.executed -ne $expectedTests -or $counts.passed -ne $expectedTests -or $counts.failed -ne 0) { throw 'Test gate failed: exit code or TRX counters differ from expected full pass.' }
    if ($XmlDocumentation) {
        $stage = 'XML documentation build'
        # Do not suppress missing-comment warnings; this is a coverage and binding audit.
        $xmlExit = Invoke-DotnetLogged -LogName 'build-xml.log' -DotnetArgs @('build','ProceduralFlora.sln','-c','Release','--no-restore','-t:Rebuild','-p:GenerateDocumentationFile=true')
        if ($xmlExit -ne 0) { throw 'XML documentation build failed' }
        Write-Host 'XML documentation build completed. Review compiler warnings separately.'
    }
    $stage = 'complete'
    $status = 'Passed'
    Write-Host 'R22 build and automated tests passed. Visual validation is separate.'
} finally {
    [pscustomobject]@{ Release = 'R22'; Status = $status; LastStage = $stage; ManifestSkipped = [bool]$SkipManifest; XmlDocumentationRequested = [bool]$XmlDocumentation } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'gate-status.json') -Encoding UTF8
    Write-Host "Validation evidence: $run"
    if ($transcribing) { Stop-Transcript | Out-Null }
    Pop-Location
}
