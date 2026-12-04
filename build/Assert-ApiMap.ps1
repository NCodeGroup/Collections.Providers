# Copyright (c) 2026 NCode Group
# SPDX-License-Identifier: Apache-2.0

<#
.SYNOPSIS
    Check that the documentation site's API map lists exactly the public API.

.DESCRIPTION
    docs/site/reference/api-map.mdx is a hand-written list of every public type and member (ADR-1012). The current
    public API is each src/*/PublicAPI.Shipped.txt plus its PublicAPI.Unshipped.txt, minus each line the Unshipped
    file marks with *REMOVED*.

    This script reduces each API line to a type and a member, as the map writes them: without namespace, parameters or
    accessor, and without a delegate's Invoke. In the map, a top-level list item that opens with a code span names a
    type and a nested item that opens with a code span names a member of the type above it; frontmatter and fenced
    blocks are skipped. It prints each entry missing from the map or absent from the public API, and exits 1; it exits
    0 when both agree.

.PARAMETER Root
    The folder that holds src/ and the map. Defaults to the repository root.

.PARAMETER Map
    The API map, relative to -Root. Defaults to docs/site/reference/api-map.mdx.

.EXAMPLE
    ./build/Assert-ApiMap.ps1
#>
[CmdletBinding()]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot),
    [string]$Map = 'docs/site/reference/api-map.mdx'
)
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path -LiteralPath $Root).Path
$errors = @()

$api = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$shippedFiles = Get-ChildItem -Path (Join-Path $Root 'src') -Recurse -File -Filter 'PublicAPI.Shipped.txt' |
    Where-Object { [IO.Path]::GetRelativePath($Root, $_.FullName) -notmatch '(^|[\\/])(bin|obj)[\\/]' }
foreach ($shipped in $shippedFiles) {
    $unshipped = Join-Path $shipped.DirectoryName 'PublicAPI.Unshipped.txt'
    $lines = @(Get-Content -LiteralPath $shipped.FullName)
    if (Test-Path -LiteralPath $unshipped) { $lines += @(Get-Content -LiteralPath $unshipped) }

    $removed = @{}
    foreach ($line in $lines) {
        if ($line.StartsWith('*REMOVED*')) { $removed[$line.Substring(9)] = $true }
    }
    foreach ($line in $lines) {
        if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith('#') -or $line.StartsWith('*REMOVED*') -or $removed.ContainsKey($line)) { continue }

        $text = $line.Trim()
        while ($text -match '^(abstract|static|virtual|override|sealed|const|readonly|new) ') { $text = $text -replace '^(abstract|static|virtual|override|sealed|const|readonly|new) ', '' }
        $arrow = $text.IndexOf(' -> ', [StringComparison]::Ordinal)
        if ($arrow -ge 0) { $text = $text.Substring(0, $arrow) }
        if ($text -match '\.extension[<(]') { continue }
        $paren = $text.IndexOf('(')
        if ($paren -ge 0) { $text = $text.Substring(0, $paren) }
        $text = $text -replace '\.(get|set|init)$', ''
        $text = $text -replace '^NCode\.LiveCollections(\.DataSources|\.PeriodicPolling)?\.', ''
        if ($text -notmatch '^([A-Za-z0-9_]+(<[^>]*>)?)(\.([A-Za-z0-9_]+)(<[^>]*>)?)?$') {
            $errors += "Unrecognized public API line: $line"
            continue
        }
        $type = $Matches[1]
        $member = $Matches[4]
        [void]$api.Add($type)
        if ($member -and $member -ne 'Invoke') { [void]$api.Add("$type.$member") }
    }
}

$mapPath = Join-Path $Root $Map
$listed = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$inFrontmatter = $false
$inFence = $false
$lineNumber = 0
$type = $null
foreach ($line in Get-Content -LiteralPath $mapPath) {
    $lineNumber++
    if ($lineNumber -eq 1 -and $line -eq '---') { $inFrontmatter = $true; continue }
    if ($inFrontmatter) {
        if ($line -eq '---') { $inFrontmatter = $false }
        continue
    }
    if ($line -match '^\s*(```|~~~)') { $inFence = -not $inFence; continue }
    if ($inFence) { continue }
    if ($line -match '^- `([^`]+)`') {
        $type = $Matches[1]
        [void]$listed.Add($type)
    }
    elseif ($line -match '^\s+- `([^`]+)`') {
        if (-not $type) { $errors += "${Map}:${lineNumber}: a member has no type above it."; continue }
        [void]$listed.Add("$type.$($Matches[1])")
    }
}

foreach ($entry in $api | Sort-Object) {
    if (-not $listed.Contains($entry)) { $errors += "Missing from the API map: $entry" }
}
foreach ($entry in $listed | Sort-Object) {
    if (-not $api.Contains($entry)) { $errors += "Not in the public API: $entry" }
}

if ($errors) {
    $errors
    exit 1
}
'Assert-ApiMap: the API map matches the public API.'
exit 0
