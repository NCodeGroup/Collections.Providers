# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Check that every C# sample in the repository's Markdown matches the test it is copied from.

.DESCRIPTION
    The C# samples in README.md and the package readmes are compiled and run as tests in
    tests/NCode.LiveCollections.Tests/ReadmeSamplesTests.cs, between "// begin-snippet: <Name>" and "// end-snippet"
    lines, and MarkdownSnippets (mdsnippets, pinned in .config/dotnet-tools.json and set up by mdsnippets.json) copies
    each one into the Markdown in place of its snippet line (ADR-1006).

    This script restores the tool, runs mdsnippets over -Root and compares every Markdown file with what it held
    before, ignoring line endings. Without -Fix it puts each file back as it was, names each file that differs, and
    exits 1, as it does when mdsnippets fails, such as for a snippet no source file defines; with -Fix it keeps what
    mdsnippets wrote. It exits 0 when every sample matches. It exits 1, naming -Root, when it finds no Markdown file
    or no snippet marker, so a wrong -Root can't pass.

.PARAMETER Root
    The folder mdsnippets runs over, which holds its mdsnippets.json. Defaults to the repository root.

.PARAMETER Fix
    Keep the Markdown mdsnippets writes, copying each changed sample into its file.

.EXAMPLE
    ./build/Assert-Markdown.ps1

.EXAMPLE
    ./build/Assert-Markdown.ps1 -Fix
#>
[CmdletBinding()]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot),
    [switch]$Fix
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$Root = (Resolve-Path -LiteralPath $Root).Path

function Get-Text([byte[]]$Bytes) {
    [Text.Encoding]::UTF8.GetString($Bytes) -replace "`r`n", "`n"
}

function Remove-CodeFence([string]$Text) {
    $kept = [Collections.Generic.List[string]]::new()
    $character = $null
    $length = 0
    foreach ($line in $Text -split "`n") {
        if ($null -eq $character) {
            if ($line -match '^ {0,3}(`{3,}|~{3,})(.*)$') {
                $run = $Matches[1]
                $rest = $Matches[2]
                if (-not ($run[0] -eq '`' -and $rest.Contains('`'))) {
                    $character = [string]$run[0]
                    $length = $run.Length
                    continue
                }
            }
            $kept.Add($line)
        }
        elseif ($line -match "^ {0,3}($([regex]::Escape($character)){$length,})[ \t]*$") {
            $character = $null
        }
    }
    $kept -join "`n"
}

$files = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter '*.md' |
    Where-Object { [IO.Path]::GetRelativePath($Root, $_.FullName) -notmatch '(^|[\\/])(\.git|\.claude|artifacts|bin|obj|node_modules)[\\/]' })
$before = @{}
foreach ($file in $files) { $before[$file.FullName] = [IO.File]::ReadAllBytes($file.FullName) }

if ($files.Count -eq 0) {
    "Assert-Markdown: no Markdown file found under $Root."
    exit 1
}
$hasMarker = $false
foreach ($file in $files) {
    $text = Remove-CodeFence (Get-Text $before[$file.FullName])
    if ($text -match '(?m)^[ \t]*(<!-- )?snippet:[ \t]+\S') { $hasMarker = $true; break }
}
if (-not $hasMarker) {
    "Assert-Markdown: no snippet marker (a 'snippet: <Name>' line) found in the Markdown under $Root."
    exit 1
}

Push-Location $repository
try {
    $restore = dotnet tool restore 2>&1
    if ($LASTEXITCODE) {
        $restore
        'Assert-Markdown: dotnet tool restore failed.'
        exit 1
    }
    $output = dotnet tool run mdsnippets --target-directory $Root 2>&1
    $failed = [bool]$LASTEXITCODE
}
finally { Pop-Location }

$changed = @()
foreach ($path in $before.Keys | Sort-Object) {
    $after = [IO.File]::ReadAllBytes($path)
    if ((Get-Text $after) -ne (Get-Text $before[$path])) { $changed += $path }
    if (-not $Fix -and -not [Linq.Enumerable]::SequenceEqual($after, $before[$path])) {
        [IO.File]::WriteAllBytes($path, $before[$path])
    }
}

if ($failed) {
    $output
    'Assert-Markdown: mdsnippets failed, such as for a snippet no source file defines.'
    exit 1
}
foreach ($path in $changed) {
    $name = [IO.Path]::GetRelativePath($Root, $path)
    if ($Fix) { "Updated ${name}." } else { "${name}: a sample differs from its test." }
}
if ($changed -and -not $Fix) {
    'Run: ./build/Assert-Markdown.ps1 -Fix'
    exit 1
}
'Assert-Markdown: every sample matches its test.'
exit 0
