#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
  Verifies that documentation and script statements match computed truth from the tree: the
  package map tables every packable src project, the release README gate table lists every gate
  the release runner defines, the stated packable/dual-target/host-scenario counts equal the
  counts computed from src/ and the consumer-matrix script, every current-state version stamp
  equals the <Version> in Directory.Build.props, and every documentation page is reachable from
  docs/toc.yml or an incoming link.

.DESCRIPTION
  Historical records are intentionally out of scope because they describe what was true when
  they were written: CHANGELOG.md, ROADMAP.md, .github/release-notes, and the API-diff approval
  log (scripts/api/api-diff-approvals.json). Two further exemptions keep the version-stamp rule
  precise: stamps written with the git-tag form (v1.0.0-preview.N) reference historical tags,
  and lines that talk about publication are validated by check-readme-claims.ps1 against the
  CHANGELOG instead of against the working-tree version.

.PARAMETER RepositoryRoot
  Repository root. Defaults to <repo>.

.OUTPUTS
  Prints the computed truths, then a summary. Exits 1 if any statement does not match.

.EXAMPLE
  pwsh scripts/docs/check-doc-consistency.ps1
#>
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

$ErrorActionPreference = 'Stop'

$RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$failures = [System.Collections.Generic.List[string]]::new()

function Add-Failure {
    param([string]$Message)
    [void]$failures.Add($Message)
}

function Get-RelativePath {
    param([string]$FullPath)
    if ($FullPath.StartsWith($RepositoryRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $FullPath.Substring($RepositoryRoot.Length).TrimStart('\', '/').Replace('\', '/')
    }
    return $FullPath
}

function Test-ExcludedPath {
    param([string]$FullName)
    foreach ($needle in @('\bin\', '\obj\', '\node_modules\', '\_site\', '\.git\', '\.sonarqube\', '\private\', '\artifacts\', '\docs\api\')) {
        if ($FullName.IndexOf($needle, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
            return $true
        }
    }
    return $false
}

function Get-ScanFiles {
    param(
        [string]$Root,
        [string[]]$Extensions,
        [string[]]$TopLevelExclusions = @()
    )
    if (-not (Test-Path -LiteralPath $Root)) { return @() }
    $files = @(
        Get-ChildItem -LiteralPath $Root -Recurse -File -ErrorAction Stop |
            Where-Object { ($Extensions -contains $_.Extension) -and -not (Test-ExcludedPath $_.FullName) }
    )
    if ($TopLevelExclusions.Count -gt 0) {
        $files = @(
            $files | Where-Object {
                $relative = $_.FullName.Substring($Root.Length).TrimStart('\', '/')
                $blocked = $false
                foreach ($exclusion in $TopLevelExclusions) {
                    if ($relative.StartsWith($exclusion + '\', [System.StringComparison]::OrdinalIgnoreCase) -or
                        $relative.Equals($exclusion, [System.StringComparison]::OrdinalIgnoreCase)) {
                        $blocked = $true
                        break
                    }
                }
                -not $blocked
            }
        )
    }
    return $files
}

function ConvertFrom-ClaimNumber {
    param([string]$Token)
    $clean = $Token.ToLowerInvariant() -replace '-', ' '
    if ($clean -match '^\d+$') { return [int]$clean }
    $units = @{
        zero = 0; one = 1; two = 2; three = 3; four = 4; five = 5; six = 6; seven = 7; eight = 8
        nine = 9; ten = 10; eleven = 11; twelve = 12; thirteen = 13; fourteen = 14; fifteen = 15
        sixteen = 16; seventeen = 17; eighteen = 18; nineteen = 19
    }
    $tens = @{ twenty = 20; thirty = 30 }
    $parts = @($clean -split '\s+' | Where-Object { $_ })
    if ($parts.Count -eq 1) {
        if ($units.ContainsKey($parts[0])) { return [int]$units[$parts[0]] }
        if ($tens.ContainsKey($parts[0])) { return [int]$tens[$parts[0]] }
        return $null
    }
    if ($parts.Count -eq 2 -and $tens.ContainsKey($parts[0]) -and $units.ContainsKey($parts[1])) {
        return [int]($tens[$parts[0]] + $units[$parts[1]])
    }
    return $null
}

# ---------------------------------------------------------------- computed truth
$packableNames = [System.Collections.Generic.List[string]]::new()
$packableCount = 0
$dualTargetCount = 0
$runtimeTargetFrameworks = ''
$rootPropsPath = Join-Path $RepositoryRoot 'Directory.Build.props'
if (Test-Path -LiteralPath $rootPropsPath) {
    $runtimeMatch = [regex]::Match([System.IO.File]::ReadAllText($rootPropsPath), '<RuntimeTargetFrameworks>(?<tfms>[^<]+)</RuntimeTargetFrameworks>')
    if ($runtimeMatch.Success) { $runtimeTargetFrameworks = $runtimeMatch.Groups['tfms'].Value.Trim() }
}
if ([string]::IsNullOrWhiteSpace($runtimeTargetFrameworks)) {
    Add-Failure 'Directory.Build.props has no RuntimeTargetFrameworks value to resolve project target frameworks against'
}
foreach ($project in (Get-ScanFiles -Root (Join-Path $RepositoryRoot 'src') -Extensions @('.csproj'))) {
    $raw = [System.IO.File]::ReadAllText($project.FullName)
    if ($raw -notmatch '<IsPackable>true</IsPackable>') { continue }
    $packableCount++
    [void]$packableNames.Add($project.BaseName)
    if ($raw -match '<TargetFrameworks>(?<tfms>[^<]+)</TargetFrameworks>') {
        $resolvedTfms = $Matches['tfms'].Replace('$(RuntimeTargetFrameworks)', $runtimeTargetFrameworks)
        if ($resolvedTfms -like '*;*') { $dualTargetCount++ }
    }
}

$scenarioCount = 0
$matrixScriptPath = Join-Path $RepositoryRoot 'scripts/package/check-consumer-matrix.ps1'
if (Test-Path -LiteralPath $matrixScriptPath) {
    $scenarioCount = [regex]::Matches([System.IO.File]::ReadAllText($matrixScriptPath), '@\{\s*Name\s*=').Count
}
else {
    Add-Failure 'Consumer-matrix script not found: scripts/package/check-consumer-matrix.ps1'
}

$productVersion = $null
$propsPath = Join-Path $RepositoryRoot 'Directory.Build.props'
if (Test-Path -LiteralPath $propsPath) {
    $versionMatch = [regex]::Match([System.IO.File]::ReadAllText($propsPath), '<Version>(?<version>[^<]+)</Version>')
    if ($versionMatch.Success) {
        $productVersion = $versionMatch.Groups['version'].Value.Trim()
    }
}
if ([string]::IsNullOrWhiteSpace($productVersion)) {
    Add-Failure 'Directory.Build.props has no <Version> value to compare stamps against'
}

# ---------------------------------------------------------------- package-map completeness
$tabledPackageIds = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$packageMapPath = Join-Path $RepositoryRoot 'docs/en/appendix/02-package-map.md'
if (-not (Test-Path -LiteralPath $packageMapPath)) {
    Add-Failure 'Package map not found: docs/en/appendix/02-package-map.md'
}
else {
    foreach ($match in [regex]::Matches([System.IO.File]::ReadAllText($packageMapPath), '(?m)^\|\s*`(?<id>[^`]+)`\s*\|')) {
        [void]$tabledPackageIds.Add($match.Groups['id'].Value)
    }
    $packableSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
    foreach ($name in $packableNames) { [void]$packableSet.Add($name) }
    foreach ($name in $packableNames) {
        if (-not $tabledPackageIds.Contains($name)) {
            Add-Failure "Package map omits packable project '$name'."
        }
    }
    foreach ($id in ($tabledPackageIds | Sort-Object)) {
        if (-not $packableSet.Contains($id)) {
            Add-Failure "Package map tables '$id', which is not a packable src project."
        }
    }
}

# ---------------------------------------------------------------- release gate-table completeness
$definedGates = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$runnerPath = Join-Path $RepositoryRoot 'scripts/release/run-release-gates.ps1'
if (Test-Path -LiteralPath $runnerPath) {
    foreach ($match in [regex]::Matches([System.IO.File]::ReadAllText($runnerPath), "New-Gate -Name '(?<name>[a-z-]+)'")) {
        [void]$definedGates.Add($match.Groups['name'].Value)
    }
    if ($definedGates.Count -eq 0) {
        Add-Failure 'Release runner defines no gates (the New-Gate pattern was not found).'
    }
}
else {
    Add-Failure 'Release runner not found: scripts/release/run-release-gates.ps1'
}

$tabledGates = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$releaseReadmePath = Join-Path $RepositoryRoot 'scripts/release/README.md'
if (Test-Path -LiteralPath $releaseReadmePath) {
    $gatesSectionSeen = $false
    $inGatesSection = $false
    foreach ($line in ([System.IO.File]::ReadAllText($releaseReadmePath) -split "`r?`n")) {
        if ($line -match '^##\s+Gates\s*$') {
            $gatesSectionSeen = $true
            $inGatesSection = $true
            continue
        }
        if ($line -match '^##\s+') {
            $inGatesSection = $false
            continue
        }
        if ($inGatesSection) {
            $rowMatch = [regex]::Match($line, '^\|\s*`(?<name>[a-z-]+)`\s*\|')
            if ($rowMatch.Success) {
                [void]$tabledGates.Add($rowMatch.Groups['name'].Value)
            }
        }
    }
    if (-not $gatesSectionSeen) {
        Add-Failure 'Release README has no "## Gates" section to check the gate table in.'
    }
}
else {
    Add-Failure 'Release README not found: scripts/release/README.md'
}

if ($definedGates.Count -gt 0 -and $tabledGates.Count -gt 0) {
    foreach ($name in $definedGates) {
        if (-not $tabledGates.Contains($name)) {
            Add-Failure "Release README gate table omits gate '$name'."
        }
    }
    foreach ($name in $tabledGates) {
        if (-not $definedGates.Contains($name)) {
            Add-Failure "Release README gate table lists '$name', which the release runner does not define."
        }
    }
}

# ---------------------------------------------------------------- count claims
$truthValues = @{
    packable  = $packableCount
    dual      = $dualTargetCount
    scenarios = $scenarioCount
}
$truthLabels = @{
    packable  = 'packable packages'
    dual      = 'dual-target packages'
    scenarios = 'host scenarios'
}
$claimSites = @(
    @{ Path = 'README.md'; Label = 'builds **N packable projects**'; Pattern = 'builds \*\*(?<n>[\w-]+) packable projects\*\*'; Truth = 'packable' }
    @{ Path = 'CONTRIBUTING.md'; Label = 'as N packable packages'; Pattern = 'as (?<n>[\w-]+) packable packages'; Truth = 'packable' }
    @{ Path = 'docs/en/03-reference/06-compatibility-and-versions.md'; Label = 'ships N packable packages'; Pattern = 'ships (?<n>[\w-]+) packable packages'; Truth = 'packable' }
    @{ Path = 'scripts/release/README.md'; Label = 'Pack all N packages'; Pattern = 'Pack all (?<n>[\w-]+) packages'; Truth = 'packable' }
    @{ Path = 'scripts/release/README.md'; Label = 'N packages x 2 TFMs'; Pattern = '(?<n>[\w-]+) packages × 2 TFMs'; Truth = 'packable' }
    @{ Path = 'scripts/release/README.md'; Label = 'N host scenarios'; Pattern = '(?<n>[\w-]+) host scenarios'; Truth = 'scenarios' }
    @{ Path = 'scripts/package/README.md'; Label = 'covers all N packable packages'; Pattern = 'covers all (?<n>[\w-]+) packable packages'; Truth = 'packable' }
    @{ Path = 'scripts/package/README.md'; Label = 'builds N host scenarios'; Pattern = 'builds (?<n>[\w-]+) host scenarios'; Truth = 'scenarios' }
    @{ Path = 'scripts/api/README.md'; Label = 'covers all N packable projects'; Pattern = 'covers all (?<n>[\w-]+) packable projects'; Truth = 'packable' }
    @{ Path = 'scripts/api/README.md'; Label = 'for the N dual-target packages'; Pattern = 'for the (?<n>[\w-]+) dual-target packages'; Truth = 'dual' }
)

foreach ($site in $claimSites) {
    $sitePath = Join-Path $RepositoryRoot $site.Path
    if (-not (Test-Path -LiteralPath $sitePath)) {
        Add-Failure "Count-claim file not found: $($site.Path)"
        continue
    }
    $normalized = ([System.IO.File]::ReadAllText($sitePath)) -replace '\s+', ' '
    $claimMatch = [regex]::Match($normalized, $site.Pattern)
    if (-not $claimMatch.Success) {
        Add-Failure "Count claim not found in expected form: $($site.Path) ($($site.Label))."
        continue
    }
    $claimed = ConvertFrom-ClaimNumber -Token $claimMatch.Groups['n'].Value
    if ($null -eq $claimed) {
        Add-Failure "Count claim has an unparseable number in $($site.Path): '$($claimMatch.Groups['n'].Value)'."
        continue
    }
    $expected = [int]$truthValues[$site.Truth]
    if ($claimed -ne $expected) {
        Add-Failure "Count claim mismatch: $($site.Path) claims $claimed $($truthLabels[$site.Truth]), but the tree computes $expected."
    }
}

# ---------------------------------------------------------------- current-state version stamps
$stampPattern = [regex]'(?<![vV])(?<stamp>1\.0\.0-preview\.\d+)'
$stampExtensions = @('.md', '.ps1', '.csproj', '.props', '.json')
$stampScanSpecs = @(
    @{ Root = 'docs'; SkipTop = @('api') }
    @{ Root = 'src' }
    @{ Root = 'templates' }
    @{ Root = 'scripts' }
    @{ Root = 'client' }
)
$stampFiles = [System.Collections.Generic.List[string]]::new()
foreach ($spec in $stampScanSpecs) {
    $skipTop = @()
    if ($spec.ContainsKey('SkipTop')) { $skipTop = @($spec.SkipTop) }
    foreach ($file in (Get-ScanFiles -Root (Join-Path $RepositoryRoot $spec.Root) -Extensions $stampExtensions -TopLevelExclusions $skipTop)) {
        [void]$stampFiles.Add($file.FullName)
    }
}
foreach ($name in @('README.md', 'CONTRIBUTING.md')) {
    $path = Join-Path $RepositoryRoot $name
    if (Test-Path -LiteralPath $path) { [void]$stampFiles.Add($path) }
}

$scannedStampFiles = 0
if ($null -ne $productVersion) {
    foreach ($path in $stampFiles) {
        if ([System.IO.Path]::GetFileName($path) -eq 'api-diff-approvals.json') { continue }
        $scannedStampFiles++
        $lineNumber = 0
        foreach ($line in ([System.IO.File]::ReadAllText($path) -split "`r?`n")) {
            $lineNumber++
            if ($line -match 'published') { continue }
            $stamp = $stampPattern.Match($line)
            if ($stamp.Success -and $stamp.Groups['stamp'].Value -ne $productVersion) {
                Add-Failure "Version stamp mismatch: $(Get-RelativePath $path) line $lineNumber says $($stamp.Groups['stamp'].Value), but Directory.Build.props says $productVersion."
            }
        }
    }
}

# ---------------------------------------------------------------- documentation reachability
$tocTargets = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$tocPath = Join-Path $RepositoryRoot 'docs/toc.yml'
if (Test-Path -LiteralPath $tocPath) {
    foreach ($match in [regex]::Matches([System.IO.File]::ReadAllText($tocPath), 'href:\s*(?<h>[^\s#]+\.md)')) {
        try {
            $resolved = [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $tocPath) $match.Groups['h'].Value))
            [void]$tocTargets.Add($resolved)
        }
        catch {
            # Malformed href; check-doc-links.ps1 reports broken links separately.
        }
    }
}
else {
    Add-Failure 'Table of contents not found: docs/toc.yml'
}

$incomingTargets = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$inlineLinkPattern = [regex]'\[[^\]]*\]\((?<t>[^)\s#]+)(?:#[^)]*)?\)'
$referenceLinkPattern = [regex]'(?m)^\[[^\]]+\]:\s*(?<t2>\S+)'
$markdownRoots = [System.Collections.Generic.List[string]]::new()
foreach ($item in (Get-ChildItem -LiteralPath $RepositoryRoot -Force)) {
    if ($item.PSIsContainer) {
        if (Test-ExcludedPath ($item.FullName + [System.IO.Path]::DirectorySeparatorChar)) { continue }
        [void]$markdownRoots.Add($item.FullName)
    }
    elseif ($item.Extension -eq '.md') {
        [void]$markdownRoots.Add($item.FullName)
    }
}
$markdownFiles = foreach ($root in $markdownRoots) {
    if (Test-Path -LiteralPath $root -PathType Container) {
        Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.md' -ErrorAction SilentlyContinue |
            Where-Object { -not (Test-ExcludedPath $_.FullName) }
    }
    else {
        Get-Item -LiteralPath $root
    }
}
foreach ($source in @($markdownFiles)) {
    $text = [System.IO.File]::ReadAllText($source.FullName)
    $targets = [System.Collections.Generic.List[string]]::new()
    foreach ($match in $inlineLinkPattern.Matches($text)) { [void]$targets.Add($match.Groups['t'].Value) }
    foreach ($match in $referenceLinkPattern.Matches($text)) { [void]$targets.Add($match.Groups['t2'].Value) }
    foreach ($target in $targets) {
        if ([string]::IsNullOrWhiteSpace($target)) { continue }
        if ($target -match '^(https?:|mailto:)') { continue }
        $pathPart = ($target -split '#')[0]
        if ([string]::IsNullOrWhiteSpace($pathPart)) { continue }
        try {
            if ($pathPart.StartsWith('/')) {
                $resolved = [System.IO.Path]::GetFullPath((Join-Path $RepositoryRoot $pathPart.TrimStart('/')))
            }
            else {
                $resolved = [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $source.FullName) $pathPart))
            }
            [void]$incomingTargets.Add($resolved)
        }
        catch {
            # Malformed link target; check-doc-links.ps1 reports broken links separately.
        }
    }
}

$docPages = @(Get-ScanFiles -Root (Join-Path $RepositoryRoot 'docs/en') -Extensions @('.md'))
foreach ($page in $docPages) {
    if ($tocTargets.Contains($page.FullName)) { continue }
    if ($incomingTargets.Contains($page.FullName)) { continue }
    Add-Failure "Orphaned documentation page: $(Get-RelativePath $page.FullName) is neither listed in docs/toc.yml nor linked from any other document."
}

# ---------------------------------------------------------------- summary
Write-Host "Package map: $packableCount packable project(s); $($tabledPackageIds.Count) tabled package(s)."
Write-Host "Gate table: $($definedGates.Count) runner gate(s); $($tabledGates.Count) tabled row(s)."
Write-Host "Count claims: packable $packableCount, dual-target $dualTargetCount, host scenarios $scenarioCount across $($claimSites.Count) claim site(s)."
Write-Host "Version stamps: $scannedStampFiles file(s) checked against $productVersion."
Write-Host "Reachability: $($docPages.Count) documentation page(s); toc membership plus incoming links checked."

if ($failures.Count -gt 0) {
    Write-Host ''
    Write-Host "DOC CONSISTENCY FAILED ($($failures.Count) problem(s)):" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}

Write-Host 'Doc consistency OK: every checked statement matches the tree.' -ForegroundColor Green
