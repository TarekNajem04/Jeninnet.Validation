#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
  Proves the documentation consistency gate fails on each class of drift it exists to catch.

.DESCRIPTION
  Builds disposable fixture repositories from the current tree (project files, documentation,
  scripts, templates, and the client manifest), then runs check-doc-consistency.ps1 against
  them: the untouched fixture must pass, and five targeted mutations - a removed package-map
  row, a removed release gate-table row, a wrong packable-count claim, a stale version stamp,
  and an orphaned documentation page - must each fail with the matching message. Every fixture
  is removed afterwards.

.PARAMETER RepositoryRoot
  Authoritative repository root used to build the fixtures. Defaults to <repo>.

.EXAMPLE
  pwsh scripts/docs/test-doc-consistency-gate.ps1
#>

[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$checker = Join-Path $PSScriptRoot 'check-doc-consistency.ps1'
$pwshPath = (Get-Command pwsh -ErrorAction Stop).Source
$fixtureRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('doc-consistency-gate-' + [guid]::NewGuid().ToString('N'))

function Copy-RelativeFile {
    param([string]$SourceRoot, [string]$DestinationRoot, [string]$RelativePath)
    $source = Join-Path $SourceRoot $RelativePath
    $destination = Join-Path $DestinationRoot $RelativePath
    $directory = Split-Path -Parent $destination
    if (-not (Test-Path -LiteralPath $directory)) {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }
    Copy-Item -LiteralPath $source -Destination $destination -Force
}

function New-Fixture {
    param([string]$Destination)
    New-Item -ItemType Directory -Path $Destination -Force | Out-Null

    foreach ($rootFile in @('Directory.Build.props', 'README.md', 'CONTRIBUTING.md')) {
        Copy-RelativeFile -SourceRoot $RepositoryRoot -DestinationRoot $Destination -RelativePath $rootFile
    }

    $copySpecs = @(
        @{ Root = 'docs'; SkipTop = @('api', '_site') }
        @{ Root = 'src'; IncludeExtensions = @('*.csproj', '*.md') }
        @{ Root = 'scripts' }
        @{ Root = 'templates' }
        @{ Root = 'client' }
    )

    foreach ($spec in $copySpecs) {
        $sourceRoot = Join-Path $RepositoryRoot $spec.Root
        if (-not (Test-Path -LiteralPath $sourceRoot)) { continue }
        foreach ($file in (Get-ChildItem -LiteralPath $sourceRoot -Recurse -File)) {
            $relative = $file.FullName.Substring($sourceRoot.Length).TrimStart('\', '/')
            if ($relative -match '(^|[\\/])(bin|obj|node_modules|_site|\.git)([\\/])') { continue }
            if ($spec.ContainsKey('SkipTop')) {
                $blocked = $false
                foreach ($exclusion in $spec.SkipTop) {
                    if ($relative.StartsWith($exclusion + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
                        $blocked = $true
                    }
                }
                if ($blocked) { continue }
            }
            if ($spec.ContainsKey('IncludeExtensions')) {
                $matched = $false
                foreach ($pattern in $spec.IncludeExtensions) {
                    if ($file.Name -like $pattern) { $matched = $true }
                }
                if (-not $matched) { continue }
            }
            Copy-RelativeFile -SourceRoot $sourceRoot -DestinationRoot (Join-Path $Destination $spec.Root) -RelativePath $relative
        }
    }
}

function Invoke-ConsistencyGate {
    param([string]$Fixture)
    $output = & $pwshPath -NoProfile -File $checker -RepositoryRoot $Fixture 2>&1 | Out-String
    [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output }
}

function Assert-GateResult {
    param(
        [string]$Case,
        [pscustomobject]$Result,
        [string]$ExpectedMessagePattern
    )
    if ([string]::IsNullOrWhiteSpace($ExpectedMessagePattern)) {
        if ($Result.ExitCode -ne 0) {
            Write-Host "Doc consistency negative test FAILED: $Case should pass but exited $($Result.ExitCode):" -ForegroundColor Red
            Write-Host $Result.Output
            exit 1
        }
        Write-Host "$Case OK: pristine fixture passed." -ForegroundColor Green
        return
    }
    if ($Result.ExitCode -eq 0) {
        Write-Host "Doc consistency negative test FAILED: $Case should fail but passed." -ForegroundColor Red
        exit 1
    }
    if ($Result.Output -notmatch $ExpectedMessagePattern) {
        Write-Host "Doc consistency negative test FAILED: $Case failed without reporting '$ExpectedMessagePattern':" -ForegroundColor Red
        Write-Host $Result.Output
        exit 1
    }
    Write-Host "$Case OK: gate failed with '$ExpectedMessagePattern'." -ForegroundColor Green
}

function Write-MutatedFile {
    param([string]$Path, [string]$MutatedText)
    [System.IO.File]::WriteAllText($Path, $MutatedText, [System.Text.UTF8Encoding]::new($false))
}

try {
    $fixture = Join-Path $fixtureRoot 'pristine'
    New-Fixture -Destination $fixture
    Assert-GateResult -Case 'Untouched fixture' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern $null

    $fixture = Join-Path $fixtureRoot 'package-map'
    New-Fixture -Destination $fixture
    $mapPath = Join-Path $fixture 'docs/en/appendix/02-package-map.md'
    $mapText = [System.IO.File]::ReadAllText($mapPath)
    if ($mapText -notmatch '(?m)^\|\s*`Jeninnet\.Validation\.Rules\.Dynamic`') {
        throw 'Fixture precondition failed: the package-map row to remove was not found.'
    }
    Write-MutatedFile -Path $mapPath -MutatedText ($mapText -replace '(?m)^\|\s*`Jeninnet\.Validation\.Rules\.Dynamic`[^\r\n]*\r?\n', '')
    Assert-GateResult -Case 'Removed package-map row' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern 'Package map omits'

    $fixture = Join-Path $fixtureRoot 'gate-table'
    New-Fixture -Destination $fixture
    $gateReadmePath = Join-Path $fixture 'scripts/release/README.md'
    $gateReadmeText = [System.IO.File]::ReadAllText($gateReadmePath)
    if ($gateReadmeText -notmatch '(?m)^\|\s*`contract-fingerprint`\s*\|') {
        throw 'Fixture precondition failed: the gate-table row to remove was not found.'
    }
    Write-MutatedFile -Path $gateReadmePath -MutatedText ($gateReadmeText -replace '(?m)^\|\s*`contract-fingerprint`\s*\|[^\r\n]*\r?\n', '')
    Assert-GateResult -Case 'Removed gate-table row' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern 'gate table omits'

    $fixture = Join-Path $fixtureRoot 'count-claim'
    New-Fixture -Destination $fixture
    $countReadmePath = Join-Path $fixture 'README.md'
    $countReadmeText = [System.IO.File]::ReadAllText($countReadmePath)
    $countMatch = [regex]::Match($countReadmeText, 'builds \*\*(?<n>\d+) packable projects\*\*')
    if (-not $countMatch.Success) {
        throw 'Fixture precondition failed: the packable-count claim was not found.'
    }
    $wrongCount = [int]$countMatch.Groups['n'].Value - 1
    Write-MutatedFile -Path $countReadmePath -MutatedText $countReadmeText.Replace($countMatch.Value, "builds **$wrongCount packable projects**")
    Assert-GateResult -Case 'Wrong packable-count claim' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern 'Count claim mismatch'

    $fixture = Join-Path $fixtureRoot 'version-stamp'
    New-Fixture -Destination $fixture
    $installPath = Join-Path $fixture 'docs/en/01-getting-started/02-installation.md'
    $installText = [System.IO.File]::ReadAllText($installPath)
    $stampMatch = [regex]::Match($installText, '--version (?<stamp>1\.0\.0-preview\.\d+)')
    if (-not $stampMatch.Success) {
        throw 'Fixture precondition failed: the version stamp to mutate was not found.'
    }
    $lineStart = $installText.LastIndexOf("`n", $stampMatch.Index) + 1
    $lineEnd = $installText.IndexOf("`n", $stampMatch.Index)
    if ($lineEnd -lt 0) { $lineEnd = $installText.Length }
    if ($installText.Substring($lineStart, $lineEnd - $lineStart) -match 'published') {
        throw 'Fixture precondition failed: the version stamp sits on a publication line.'
    }
    $nextNumber = [int](($stampMatch.Groups['stamp'].Value -split '\.')[-1]) + 1
    Write-MutatedFile -Path $installPath -MutatedText $installText.Replace($stampMatch.Value, "--version 1.0.0-preview.$nextNumber")
    Assert-GateResult -Case 'Stale version stamp' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern 'Version stamp mismatch'

    $fixture = Join-Path $fixtureRoot 'orphan-page'
    New-Fixture -Destination $fixture
    $orphanPath = Join-Path $fixture 'docs/en/zz-orphan-self-test.md'
    [System.IO.File]::WriteAllText($orphanPath, "# Orphan self-test`r`n`r`nNot listed in the toc and not linked from anywhere.`r`n", [System.Text.UTF8Encoding]::new($false))
    Assert-GateResult -Case 'Orphaned documentation page' -Result (Invoke-ConsistencyGate -Fixture $fixture) -ExpectedMessagePattern 'Orphaned documentation page'

    Write-Host 'Doc consistency negative test OK: pristine fixture passed and 5 mutations failed the gate.' -ForegroundColor Green
    exit 0
}
finally {
    Remove-Item -LiteralPath $fixtureRoot -Recurse -Force -ErrorAction SilentlyContinue
}
