# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Prove that build/Assert-MarkdownLinks.ps1 fails without Node.js and passes on the Markdown check's exit code.

.DESCRIPTION
    Copies build/Assert-MarkdownLinks.ps1 into a fixture in a temporary folder and runs it in a child pwsh whose PATH
    holds a fake node, or none: without node it exits 1 and says Node.js is not on PATH; with a fake node that exits
    0 or 3 it exits with that code, and the fake ran in the fixture's root with .template/check-markdown.mjs as its
    argument. Prints "Test-AssertMarkdownLinks: PASSED" and exits 0 when every case holds, else names each failed
    case and exits 1. Deletes the fixture either way.

.EXAMPLE
    ./build/Test-AssertMarkdownLinks.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$pwsh = (Get-Process -Id $PID).Path
$fixture = Join-Path ([IO.Path]::GetTempPath()) "assert-markdownlinks-$([guid]::NewGuid().ToString('N'))"
$script = Join-Path $fixture 'build/Assert-MarkdownLinks.ps1'
$called = Join-Path $fixture 'called.txt'
$failures = @()

function New-FakeNode([string]$Folder, [int]$ExitCode) {
    New-Item -ItemType Directory -Path $Folder | Out-Null
    if ($IsWindows) {
        Set-Content -LiteralPath (Join-Path $Folder 'node.cmd') -NoNewline `
            -Value "@echo %1> called.txt`r`n@exit /b $ExitCode`r`n"
    }
    else {
        $file = Join-Path $Folder 'node'
        Set-Content -LiteralPath $file -NoNewline -Value "#!/bin/sh`necho `"`$1`" > called.txt`nexit $ExitCode`n"
        chmod +x $file
    }
}

function Invoke-Check([string]$Folder) {
    $saved = $env:PATH
    try {
        $env:PATH = if ($IsWindows) { "$Folder;$([Environment]::SystemDirectory)" } else { $Folder }
        $node = Get-Command node -CommandType Application -ErrorAction Ignore | Select-Object -First 1
        $output = & $pwsh -NoProfile -File $script 2>&1
        [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = ($output -join "`n"); Node = $node.Source }
    }
    finally { $env:PATH = $saved }
}

New-Item -ItemType Directory -Path (Join-Path $fixture 'build'), (Join-Path $fixture 'none') | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Assert-MarkdownLinks.ps1') -Destination $script
    New-FakeNode (Join-Path $fixture 'pass') 0
    New-FakeNode (Join-Path $fixture 'fail') 3

    $r = Invoke-Check (Join-Path $fixture 'none')
    if ($r.Node) { $failures += "no node: node still resolves to $($r.Node)" }
    elseif ($r.ExitCode -ne 1 -or -not $r.Output.Contains('Node.js is not on PATH')) {
        $failures += "no node: expected exit 1 and the Node.js message, got $($r.ExitCode): $($r.Output)"
    }

    foreach ($case in @(@{ Name = 'pass'; ExitCode = 0 }, @{ Name = 'fail'; ExitCode = 3 })) {
        Remove-Item -LiteralPath $called -ErrorAction Ignore
        $folder = Join-Path $fixture $case.Name
        $r = Invoke-Check $folder
        if (-not $r.Node -or (Split-Path -Parent $r.Node) -ne $folder) {
            $failures += "$($case.Name): node resolves to $($r.Node), not the fake in $folder"
            continue
        }
        if ($r.ExitCode -ne $case.ExitCode) {
            $failures += "$($case.Name): expected exit $($case.ExitCode), got $($r.ExitCode): $($r.Output)"
        }
        if (-not (Test-Path -LiteralPath $called) -or
            (Get-Content -Raw -LiteralPath $called).Trim() -ne '.template/check-markdown.mjs') {
            $failures += "$($case.Name): the fake node didn't run in the root with .template/check-markdown.mjs"
        }
    }
}
finally { Remove-Item -LiteralPath $fixture -Recurse -Force -ErrorAction Ignore }

if ($failures) {
    $failures | ForEach-Object { "Test-AssertMarkdownLinks: $_" }
    exit 1
}
'Test-AssertMarkdownLinks: PASSED'
