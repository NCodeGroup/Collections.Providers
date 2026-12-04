# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Prove that build/Assert-Markdown.ps1 fails when a Markdown sample differs from its test.

.DESCRIPTION
    Builds a fixture in a temporary folder, the repository's mdsnippets.json, a C# file with one snippet and a README.md
    that names it, and runs build/Assert-Markdown.ps1 against it: -Fix copies the sample in, the check then passes,
    fails once the snippet's code changes and leaves README.md as it was, and fails for a snippet no source file
    defines. The same cases hold for a README.md with CRLF line endings, and the check fails for an empty root and for a
    root whose Markdown files hold no snippet marker, naming the root, and for a snippet line that sits inside a code
    fence, inside a longer fence after a shorter backtick run, inside a fence that never closes, inside a tilde fence,
    or after a fence line with text after its run, which closes no fence. A snippet line after a backtick run whose
    info string holds a backtick, which opens no fence, counts as a marker. Prints "Test-AssertMarkdown: PASSED" and
    exits 0 when every case holds, else names each failed case and exits 1. Deletes the fixture either way.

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

function Invoke-Assert([string[]]$Arguments, [string]$Root = $fixture) {
    $output = pwsh -NoProfile -File $assert -Root $Root @Arguments 2>&1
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

    $crlf = $expected -replace "\r?\n", "`r`n"
    Set-Content -LiteralPath $readme -Value $crlf -NoNewline
    $result = Invoke-Assert @()
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('README.md: a sample differs from its test.')) {
        $failures += "A CRLF README that differs from its sample fails: exit $($result.ExitCode)`n$($result.Output)"
    }
    if ((Get-Content -Raw -LiteralPath $readme) -ne $crlf) { $failures += 'A failed check leaves a CRLF README.md as it was' }

    Set-Content -LiteralPath $sample -Value "// begin-snippet: Sample`nvar value = 1;`n// end-snippet`n" -NoNewline
    $result = Invoke-Assert @()
    if ($result.ExitCode -ne 0) { $failures += "A CRLF README that matches its sample passes: exit $($result.ExitCode)`n$($result.Output)" }
    if ((Get-Content -Raw -LiteralPath $readme) -ne $crlf) { $failures += 'A passing check leaves a CRLF README.md as it was' }

    Set-Content -LiteralPath $readme -Value "# Fixture`n`nsnippet: Missing`n" -NoNewline
    $result = Invoke-Assert @()
    if ($result.ExitCode -eq 0) { $failures += "A README that names a missing snippet fails: exit 0`n$($result.Output)" }

    $empty = Join-Path $fixture 'empty'
    New-Item -ItemType Directory -Path $empty | Out-Null
    $result = Invoke-Assert @() -Root $empty
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains("no Markdown file found under $empty")) {
        $failures += "An empty root fails and names it: exit $($result.ExitCode)`n$($result.Output)"
    }

    $plain = Join-Path $fixture 'plain'
    New-Item -ItemType Directory -Path $plain | Out-Null
    Set-Content -LiteralPath (Join-Path $plain 'README.md') -Value "# Plain`n" -NoNewline
    $result = Invoke-Assert @() -Root $plain
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker') -or -not $result.Output.Contains($plain)) {
        $failures += "A root with no snippet marker fails and names it: exit $($result.ExitCode)`n$($result.Output)"
    }

    $fenced = Join-Path $fixture 'fenced'
    New-Item -ItemType Directory -Path $fenced | Out-Null
    Set-Content -LiteralPath (Join-Path $fenced 'README.md') -Value "# Fenced`n`n``````md`nsnippet: Sample`n```````n" -NoNewline
    $result = Invoke-Assert @() -Root $fenced
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker')) {
        $failures += "A snippet line inside a code fence is no marker: exit $($result.ExitCode)`n$($result.Output)"
    }

    $three = '`' * 3
    $four = '`' * 4
    $longFence = Join-Path $fixture 'long-fence'
    New-Item -ItemType Directory -Path $longFence | Out-Null
    Set-Content -LiteralPath (Join-Path $longFence 'README.md') -Value "# Long`n`n${four}md`n${three}`nsnippet: Sample`n${four}`n" -NoNewline
    $result = Invoke-Assert @() -Root $longFence
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker')) {
        $failures += "A longer fence isn't closed by a shorter run: exit $($result.ExitCode)`n$($result.Output)"
    }

    $openFence = Join-Path $fixture 'open-fence'
    New-Item -ItemType Directory -Path $openFence | Out-Null
    Set-Content -LiteralPath (Join-Path $openFence 'README.md') -Value "# Open`n`n${three}md`nsnippet: Sample`n" -NoNewline
    $result = Invoke-Assert @() -Root $openFence
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker')) {
        $failures += "An unclosed fence runs to the end of the file: exit $($result.ExitCode)`n$($result.Output)"
    }

    $tildeFence = Join-Path $fixture 'tilde-fence'
    New-Item -ItemType Directory -Path $tildeFence | Out-Null
    Set-Content -LiteralPath (Join-Path $tildeFence 'README.md') -Value "# Tilde`n`n~~~md`nsnippet: Sample`n~~~`n" -NoNewline
    $result = Invoke-Assert @() -Root $tildeFence
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker')) {
        $failures += "A snippet line inside a tilde fence is no marker: exit $($result.ExitCode)`n$($result.Output)"
    }

    $textCloser = Join-Path $fixture 'text-closer'
    New-Item -ItemType Directory -Path $textCloser | Out-Null
    Set-Content -LiteralPath (Join-Path $textCloser 'README.md') -Value "# Text`n`n${three}md`n${three} x`nsnippet: Sample`n" -NoNewline
    $result = Invoke-Assert @() -Root $textCloser
    if ($result.ExitCode -eq 0 -or -not $result.Output.Contains('no snippet marker')) {
        $failures += "A fence line with text after its run closes no fence: exit $($result.ExitCode)`n$($result.Output)"
    }

    $inlineRun = Join-Path $fixture 'inline-run'
    New-Item -ItemType Directory -Path $inlineRun | Out-Null
    Set-Content -LiteralPath (Join-Path $inlineRun 'README.md') -Value "# Inline`n`n${three}a``b`nsnippet: Sample`n" -NoNewline
    $result = Invoke-Assert @() -Root $inlineRun
    if ($result.Output.Contains('no snippet marker')) {
        $failures += "A backtick run whose info string holds a backtick opens no fence: exit $($result.ExitCode)`n$($result.Output)"
    }
}
finally { Remove-Item -LiteralPath $fixture -Recurse -Force }

if ($failures) {
    foreach ($failure in $failures) { "FAILED: $failure" }
    exit 1
}
'Test-AssertMarkdown: PASSED'
exit 0
