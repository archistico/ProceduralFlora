[CmdletBinding()]
param([switch]$SkipManifest, [switch]$XmlDocumentation)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$expectedTests = 303
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$results = Join-Path $root 'artifacts/test-results'
$run = Join-Path $results "R14-$stamp"
New-Item -ItemType Directory -Path $run -Force | Out-Null
$trx = Join-Path $run 'tests.trx'
$stage = 'initialization'
$status = 'Failed'
$transcribing = $false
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
    & dotnet --info
    if ($LASTEXITCODE -ne 0) { throw 'dotnet --info failed' }
    $stage = 'restore'
    & dotnet restore ProceduralFlora.sln
    if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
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
    & dotnet build ProceduralFlora.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $stage = 'tests'
    & dotnet test tests/ProceduralFlora.Tests/ProceduralFlora.Tests.csproj -c Release --no-build --no-restore --results-directory $run --logger 'trx;LogFileName=tests.trx'
    $testExit = $LASTEXITCODE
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
        & dotnet build ProceduralFlora.sln -c Release --no-restore -t:Rebuild -p:GenerateDocumentationFile=true
        if ($LASTEXITCODE -ne 0) { throw 'XML documentation build failed' }
        Write-Host 'XML documentation build completed. Review compiler warnings separately.'
    }
    $stage = 'complete'
    $status = 'Passed'
    Write-Host 'R14 build and automated tests passed. Visual validation is separate.'
} finally {
    [pscustomobject]@{ Release = 'R14'; Status = $status; LastStage = $stage; ManifestSkipped = [bool]$SkipManifest; XmlDocumentationRequested = [bool]$XmlDocumentation } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'gate-status.json') -Encoding UTF8
    Write-Host "Validation evidence: $run"
    if ($transcribing) { Stop-Transcript | Out-Null }
    Pop-Location
}
