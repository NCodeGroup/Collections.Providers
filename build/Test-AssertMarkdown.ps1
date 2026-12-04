# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Prove that build/Assert-Markdown.ps1 fails when a Markdown sample differs from its test.

.DESCRIPTION
    Builds a fixture in a temporary folder, the repository's mdsnippets.json, a C# file with one snippet and a
    README.md that names it, and runs build/Assert-Markdown.ps1 against it: -Fix copies the sample in, the check then
    passes, fails once the snippet's code changes and leaves README.md as it was, and fails for a snippet no source file
    defines. Prints "Test-AssertMarkdown: PASSED" and exits 0 when every case holds, else names each failed case and
    exits 1. Deletes the fixture either way.

.EXAMPLE
    ./build/Test-AssertMarkdown.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$assert = Join-Path $PSScriptRoot 'Assert-Markdown.ps1'
$fixture = Join-Path ([IO.Path]::GetTempPath()) "assert-markdown-$([guid]::NewGuid().ToString('N'))"
$readme = Join-Path $fixture 'README.md'
$sample = Join-Path $fixture 'Sample.cs'
$failures = @()

function Invoke-Assert([string[]]$Arguments) {
    $output = pwsh -NoProfile -File $assert -Root $fixture @Arguments 2>&1
    [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output -join "`n") }
}

New-Item -ItemType Directory -Path $fixture | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $repository 'mdsnippets.json') -Destination $fixture
    Set-Content -LiteralPath $sample -Value "// begin-snippet: Sample`nvar value = 1;`n// end-snippet`n" -NoNewline
    Set-Content -LiteralPath $readme -Value "# Fixture`n`nsnippet: Sample`n" -NoNewline

    $result = Invoke-Assert @('-Fix')
    if ($result.ExitCode -ne 0 -or -not (Get-Content -Raw -LiteralPath $readme).Contains('var value = 1;')) {
        $failures += "-Fix copies the sample into README.md: exit $($result.ExitCode)`n$($result.Output)"
    }

    $result = Invoke-Assert @()
    if ($result.ExitCode -ne 0) { $failures += "A README that matches its sample passes: exit $($result.ExitCode)`n$($result.Output)" }

    Set-Content -LiteralPath $sample -Value "// begin-snippet: Sample`nvar value = 2;`n// end-snippet`n" -NoNewline
    $expected = Get-Content -Raw -LiteralPath $readme
    $result = Invoke-Assert @()
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('README.md: a sample differs from its test.')) {
        $failures += "A README that differs from its sample fails: exit $($result.ExitCode)`n$($result.Output)"
    }
    if ((Get-Content -Raw -LiteralPath $readme) -ne $expected) { $failures += 'A failed check leaves README.md as it was.' }

    Set-Content -LiteralPath $readme -Value "# Fixture`n`nsnippet: Missing`n" -NoNewline
    $result = Invoke-Assert @()
    if ($result.ExitCode -eq 0) { $failures += "A README that names a missing snippet fails: exit 0`n$($result.Output)" }
}
finally { Remove-Item -LiteralPath $fixture -Recurse -Force }

if ($failures) {
    foreach ($failure in $failures) { "FAILED: $failure" }
    exit 1
}
'Test-AssertMarkdown: PASSED'
exit 0
