[CmdletBinding()]
param([ValidateSet('VerifyR1','TestR1')][string]$Mode = 'TestR1',
    [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedR1Hash)
$ErrorActionPreference = 'Stop'
$historicalManifest = Join-Path (Split-Path -Parent $PSScriptRoot) 'MANIFEST.sha256'
if ((Get-FileHash -LiteralPath $historicalManifest -Algorithm SHA256).Hash -ne '9ea930b972b03446f3140cd8a4fb8ba5dcc6015b86f722e300330a0d9e85569c') { throw 'This checkout contains intentional Enhanced geometry changes after LE08. Run this historical LE08 parity check in the unmodified LE08-CANDIDATE archive.' }
$root = Split-Path -Parent $PSScriptRoot
if ($env:OS -ne 'Windows_NT') { throw 'Run on the Windows reference machine.' }
$reference = Join-Path $root 'tests/reference/le07-r1/le08-parity.sha256'
if (!(Test-Path -LiteralPath $reference -PathType Leaf) -or (Get-FileHash -LiteralPath $reference -Algorithm SHA256).Hash -ne $ExpectedR1Hash) { throw 'Missing or changed R1 reference; capture only in the archived LE07-R1 release.' }
$previous = $env:PROCEDURALFLORA_PARITY_ROOT
$previousBaseline = $env:PROCEDURALFLORA_PARITY_BASELINE
$previousPin = $env:PROCEDURALFLORA_R1_REFERENCE_SHA256
Push-Location $root
try {
    $env:PROCEDURALFLORA_PARITY_ROOT = $root
    $env:PROCEDURALFLORA_PARITY_BASELINE = 'LE07-R1'
    $env:PROCEDURALFLORA_R1_REFERENCE_SHA256 = $ExpectedR1Hash
    if ($Mode -eq 'TestR1') {
        & dotnet test tools/LE08Parity.Tests/LE08Parity.Tests.csproj -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Parity test failed.' }
    } else {
        & dotnet build tools/LE08Parity/LE08Parity.csproj -c Release -t:Rebuild
        if ($LASTEXITCODE -ne 0) { throw 'Parity tool build failed.' }
        & dotnet run --project tools/LE08Parity/LE08Parity.csproj -c Release --no-build -- VerifyR1 $root
        if ($LASTEXITCODE -ne 0) { throw 'Parity verification failed.' }
    }
    if ((Get-FileHash -LiteralPath $reference -Algorithm SHA256).Hash -ne $ExpectedR1Hash) { throw 'Reference changed.' }
} finally {
    $env:PROCEDURALFLORA_PARITY_ROOT = $previous
    $env:PROCEDURALFLORA_PARITY_BASELINE = $previousBaseline
    $env:PROCEDURALFLORA_R1_REFERENCE_SHA256 = $previousPin
    Pop-Location
}
