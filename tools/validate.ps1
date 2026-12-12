[CmdletBinding()]
param([switch]$SkipManifest, [switch]$XmlDocumentation,
    [ValidateSet("Full","Quick")][string]$Scope = "Full")
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$expectedTests = @{ Full = 575; Quick = 575 }[$Scope]
$filter = @{ Full = ""; Quick = "" }[$Scope]
$stamp = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8)
$results = Join-Path $root 'artifacts/test-results'
$run = Join-Path $results "LE11C2-$Scope-$stamp"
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
    $buildExit = Invoke-DotnetLogged -LogName 'build.log' -DotnetArgs @('build','ProceduralFlora.sln','-c','Release','--no-restore','-t:Rebuild','-warnaserror')
    if ($buildExit -ne 0) { throw 'Build failed' }
    $stage = 'tests'
    $testArgs = @('test','tests/ProceduralFlora.Tests/ProceduralFlora.Tests.csproj','-c','Release','--no-build','--no-restore','--results-directory',$run,'--logger','trx;LogFileName=tests.trx')
    if ($filter) { $testArgs += @('--filter',$filter) }
    Write-Host "Scope: $Scope; expected cases: $expectedTests"
    $testExit = Invoke-DotnetLogged -LogName 'tests.log' -DotnetArgs $testArgs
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
    [pscustomobject]@{ Scope = $Scope; FullGate = ($Scope -eq "Full"); Expected = $expectedTests; Total = $counts.total; Executed = $counts.executed; Passed = $counts.passed; Failed = $counts.failed; ExitCode = $testExit } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'test-summary.json') -Encoding UTF8
    Write-Host "TRX: $($counts.passed) passed / $($counts.total) total; expected $expectedTests; executed $($counts.executed); failed $($counts.failed)"
    if ($testExit -ne 0 -or $counts.total -ne $expectedTests -or $counts.executed -ne $expectedTests -or $counts.passed -ne $expectedTests -or $counts.failed -ne 0) { throw 'Test gate failed: exit code or TRX counters differ from expected full pass.' }
    $stage = 'test identity'
    $expectedNames = @(Get-Content -LiteralPath 'tests/reference/audit/le10-expected-tests.txt' -Encoding UTF8 | Sort-Object)
    $actualNames = @($testResult.SelectNodes("//*[local-name()='UnitTestResult']") | ForEach-Object { $_.GetAttribute('testName') } | Sort-Object)
    if ($actualNames.Count -ne $expectedNames.Count -or @(Compare-Object -ReferenceObject $expectedNames -DifferenceObject $actualNames -CaseSensitive).Count -ne 0) { throw 'Test identity gate failed; inspect the original mapping and TRX.' }
    Write-Host "Test identities: $($actualNames.Count)/$($expectedNames.Count) matched"
    $stage = 'CLI compatibility'
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $cliLines = @(& dotnet 'src/ProceduralFlora.Cli/bin/Release/net10.0/flora.dll' --massengine Catalog --verbose 2>&1 | ForEach-Object { $_.ToString() })
        $cliExit = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previousPreference }
    if ($cliExit -ne 2 -or $cliLines.Count -ne 1 -or $cliLines[0] -cne 'Catalog engine removed in LE08; use Legacy or LegacyEnhanced') { throw 'Retired CLI contract failed.' }
    Write-Host 'Retired CLI contract: exit 2, exact one-line diagnostic.'
    if ($XmlDocumentation) {
        $stage = 'XML documentation build'
        # Do not suppress missing-comment warnings; this is a coverage and binding audit.
        $xmlExit = Invoke-DotnetLogged -LogName 'build-xml.log' -DotnetArgs @('build','ProceduralFlora.sln','-c','Release','--no-restore','-t:Rebuild','-p:GenerateDocumentationFile=true','-warnaserror')
        # Keep the original complete build log. A filtered companion makes XML issues easy to review.
        $xmlWarnings = @(Get-Content -LiteralPath (Join-Path $run 'build-xml.log') | Where-Object {
            $_ -match '(?i)warning\s+CS(?:1570|1571|1572|1573|1574|1580|1581|1584|1587|1589|1590|1591|1658|1710|1711|1712|1734|1735):'
        } | Sort-Object -Unique)
        Set-Content -LiteralPath (Join-Path $run 'xml-documentation-warnings.txt') -Value ($xmlWarnings -join [Environment]::NewLine) -Encoding UTF8
        Write-Host "XML documentation warning lines (unique): $($xmlWarnings.Count). Review the full build log as well."
        if ($xmlExit -ne 0) { throw 'XML documentation build failed' }
        if ($xmlWarnings.Count -ne 0) { throw 'XML warnings are not permitted.' }
        Write-Host 'XML documentation build completed without reported XML warnings.'
    }
    $stage = 'warning audit'
    $warningLines = @(Get-ChildItem -LiteralPath $run -Filter '*.log' | Where-Object { $_.Name -in @('restore.log','build.log','tests.log','build-xml.log') } | Select-String -Pattern '(?i)\b(?:warning|avviso)\s+[a-z]+[0-9]+\s*:' | ForEach-Object { $_.Line } | Sort-Object -Unique)
    if ($warningLines.Count -ne 0) { throw "Warning gate failed: $($warningLines.Count) unique coded warnings." }
    $stage = 'complete' 
    $status = 'Passed'
    if ($Scope -eq "Full") { Write-Host "LE11C2 full build and automated gate passed. Visual validation is separate." }
    else { Write-Host "LE11C2 $Scope subset passed; this is NOT the full cumulative gate." }
} finally {
    [pscustomobject]@{ Release = 'LE11C2'; Scope = $Scope; FullGate = ($Scope -eq 'Full'); Status = $status; LastStage = $stage; ManifestSkipped = [bool]$SkipManifest; XmlDocumentationRequested = [bool]$XmlDocumentation } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $run 'gate-status.json') -Encoding UTF8
    Write-Host "Validation evidence: $run"
    if ($transcribing) { Stop-Transcript | Out-Null }
    Pop-Location
}
