# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Prove that build/gate.ps1 runs its stages in order, stops at the first that fails, and passes its arguments and
    dod.ps1's exit code through.

.DESCRIPTION
    Copies build/gate.ps1 into a fixture in a temporary folder whose stage scripts and build/dod.ps1 are fakes that
    record their calls, and runs it: with no arguments it runs every stage in the order gate.ps1 lists them, then
    dod.ps1; -Fast and -Filter reach dod.ps1; dod.ps1's exit code is the gate's; a stage that fails stops the gate,
    which names the failing stage, so no later stage and no dod.ps1 runs. The stage names and scripts are read from
    gate.ps1, so adding a stage needs no change here. Prints "Test-Gate: PASSED" and exits 0 when every case holds,
    else names each failed case and exits 1. Deletes the fixture either way.

.EXAMPLE
    ./build/Test-Gate.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$gate = Join-Path $PSScriptRoot 'gate.ps1'
$found = @([regex]::Matches((Get-Content -Raw -LiteralPath $gate), "Name = '([^']+)'; Script = '(build/[^']+)'"))
$names = @($found | ForEach-Object { $_.Groups[1].Value })
$stages = @($found | ForEach-Object { $_.Groups[2].Value })
if (-not $stages -or $names.Count -ne $stages.Count) {
    'FAILED: build/gate.ps1 names no stage.'
    exit 1
}

$fixture = Join-Path ([IO.Path]::GetTempPath()) "test-gate-$([guid]::NewGuid().ToString('N'))"
$calls = Join-Path $fixture 'calls.txt'
$failFile = Join-Path $fixture 'fail.txt'
$dodExitFile = Join-Path $fixture 'dod-exit.txt'
$failures = @()

function Invoke-Gate([string[]]$Arguments = @()) {
    Remove-Item -LiteralPath $calls -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $calls) { throw "Test-Gate: could not delete $calls before a case." }
    $output = pwsh -NoProfile -File (Join-Path $fixture 'build/gate.ps1') @Arguments 2>&1
    [pscustomobject]@{
        ExitCode = $LASTEXITCODE
        Output   = ($output -join "`n")
        Calls    = @(if (Test-Path -LiteralPath $calls) { Get-Content -LiteralPath $calls })
    }
}

New-Item -ItemType Directory -Path (Join-Path $fixture 'build') | Out-Null
try {
    Copy-Item -LiteralPath $gate -Destination (Join-Path $fixture 'build/gate.ps1')
    foreach ($stage in $stages) {
        $fake = @'
$fixture = Split-Path -Parent $PSScriptRoot
Add-Content -LiteralPath (Join-Path $fixture 'calls.txt') -Value '__STAGE__'
$failPath = Join-Path $fixture 'fail.txt'
if ((Test-Path -LiteralPath $failPath) -and ((Get-Content -Raw -LiteralPath $failPath).Trim() -eq '__STAGE__')) { exit 1 }
exit 0
'@.Replace('__STAGE__', $stage)
        Set-Content -LiteralPath (Join-Path $fixture $stage) -Value $fake
    }
    Set-Content -LiteralPath (Join-Path $fixture 'build/dod.ps1') -Value @'
param([switch]$Fast, [string]$Filter)
$fixture = Split-Path -Parent $PSScriptRoot
Add-Content -LiteralPath (Join-Path $fixture 'calls.txt') -Value "build/dod.ps1 Fast=$Fast Filter=$Filter"
'Definition of Done: PASSED'
$exitPath = Join-Path $fixture 'dod-exit.txt'
if (Test-Path -LiteralPath $exitPath) { exit ([int](Get-Content -Raw -LiteralPath $exitPath).Trim()) }
exit 0
'@

    $result = Invoke-Gate
    $expected = @($stages) + 'build/dod.ps1 Fast=False Filter='
    if ($result.ExitCode -ne 0 -or ($result.Calls -join '|') -ne ($expected -join '|')) {
        $failures += "With no arguments the gate runs every stage in order, then dod.ps1, and exits 0: exit $($result.ExitCode), calls $($result.Calls -join '|')`n$($result.Output)"
    }

    $result = Invoke-Gate @('-Fast', '-Filter', 'FullyQualifiedName~Sample')
    if ($result.ExitCode -ne 0 -or @($result.Calls)[-1] -ne 'build/dod.ps1 Fast=True Filter=FullyQualifiedName~Sample') {
        $failures += "-Fast and -Filter reach dod.ps1: exit $($result.ExitCode), calls $($result.Calls -join '|')`n$($result.Output)"
    }

    Set-Content -LiteralPath $dodExitFile -Value '3'
    $result = Invoke-Gate
    Remove-Item -LiteralPath $dodExitFile -Force
    if ($result.ExitCode -ne 3) {
        $failures += "The gate exits with dod.ps1's exit code: exit $($result.ExitCode)`n$($result.Output)"
    }

    Set-Content -LiteralPath $failFile -Value $stages[0]
    $result = Invoke-Gate
    if ($result.ExitCode -ne 1 -or -not $result.Output.Contains("Gate: FAILED at $($names[0])") -or ($result.Calls -join '|') -ne $stages[0]) {
        $failures += "A failing first stage stops the gate, which names it: exit $($result.ExitCode), calls $($result.Calls -join '|')`n$($result.Output)"
    }

    Set-Content -LiteralPath $failFile -Value $stages[-1]
    $result = Invoke-Gate
    if ($result.ExitCode -ne 1 -or -not $result.Output.Contains("Gate: FAILED at $($names[-1])") -or ($result.Calls -join '|') -ne ($stages -join '|')) {
        $failures += "A failing last stage stops the gate before dod.ps1, which names the stage: exit $($result.ExitCode), calls $($result.Calls -join '|')`n$($result.Output)"
    }
}
finally { Remove-Item -LiteralPath $fixture -Recurse -Force }

if ($failures) {
    foreach ($failure in $failures) { "FAILED: $failure" }
    exit 1
}
'Test-Gate: PASSED'
exit 0
