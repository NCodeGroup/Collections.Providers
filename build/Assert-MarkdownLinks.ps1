# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Run the Markdown check that CI's Markdown checks job runs.

.DESCRIPTION
    Runs node .template/check-markdown.mjs from the repository root, which fails when a relative link or heading
    anchor in a Markdown file Git tracks or would add points to nothing, and exits with its exit code. build/gate.ps1
    runs it, so the local gate fails where CI's Markdown checks job would. Prints what to do and exits 1 when Node.js
    isn't on PATH.

.EXAMPLE
    ./build/Assert-MarkdownLinks.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if (-not (Get-Command node -CommandType Application -ErrorAction Ignore)) {
    'Assert-MarkdownLinks: Node.js is not on PATH, and the Markdown check CI runs, node .template/check-markdown.mjs,'
    'needs it. Install Node.js, or put it on PATH, and run the gate again.'
    exit 1
}
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    node .template/check-markdown.mjs
    exit $LASTEXITCODE
}
finally { Pop-Location }
