#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
    Proves that the binary API diff gate fails on a removed public member.

.DESCRIPTION
    Builds two tiny fixture assemblies that differ by exactly one public method, packs
    each into its own .nupkg, and runs compare-binary-api.ps1 with the richer assembly as
    the baseline and the reduced one as the current build. The gate must fail and its
    JSON report must contain a removed change for the dropped member. A second run with
    identical baseline and current packages must pass, so the test proves both
    directions. Every temporary file is removed in a finally block.

.PARAMETER RepositoryRoot
    Repository root. Defaults to two levels above this script.

.PARAMETER KeepArtifacts
    Keeps the temporary fixture and report directories and prints their paths.

.EXAMPLE
    pwsh scripts/api/test-binary-api-gate.ps1
#>

[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [switch]$KeepArtifacts
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$compareScript = Join-Path $PSScriptRoot 'compare-binary-api.ps1'
$extractorSource = Join-Path $PSScriptRoot 'BinarySurface.cs'
$pwshPath = (Get-Command pwsh -ErrorAction Stop).Source
$fixtureId = 'Jeninnet.BinaryApiFixture'
$fixtureVersion = '1.0.0-fixture'
$temporaryRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('jeninnet-binary-api-' + [guid]::NewGuid().ToString('N'))

function New-FixtureAssembly {
    param(
        [Parameter(Mandatory)][string]$SourcePath,
        [Parameter(Mandatory)][string]$OutputAssembly
    )

    & $pwshPath -NoProfile -NonInteractive -Command "[void](Add-Type -Path '$SourcePath' -OutputAssembly '$OutputAssembly')"

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $OutputAssembly)) {
        throw "Fixture assembly '$OutputAssembly' could not be compiled."
    }
}

function New-FixturePackage {
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][string]$AssemblyPath
    )

    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Force
    }

    $archive = [System.IO.Compression.ZipFile]::Open($Path, [System.IO.Compression.ZipArchiveMode]::Create)

    try {
        $assemblyEntry = $archive.CreateEntry("lib/net10.0/$fixtureId.dll")
        $assemblyStream = $assemblyEntry.Open()
        $assemblyBytes = [System.IO.File]::ReadAllBytes($AssemblyPath)

        try {
            $assemblyStream.Write($assemblyBytes, 0, $assemblyBytes.Length)
        }
        finally {
            $assemblyStream.Dispose()
        }

        $nuspecEntry = $archive.CreateEntry("$fixtureId.nuspec")
        $nuspecStream = $nuspecEntry.Open()
        $nuspecWriter = [System.IO.StreamWriter]::new($nuspecStream, [System.Text.UTF8Encoding]::new($false))

        try {
            $nuspecWriter.Write("<?xml version=`"1.0`"?><package><metadata><id>$fixtureId</id><version>$fixtureVersion</version></metadata></package>")
        }
        finally {
            $nuspecWriter.Dispose()
        }
    }
    finally {
        $archive.Dispose()
    }
}

try {
    if (-not (Test-Path -LiteralPath $compareScript)) {
        throw "Comparison script not found: $compareScript"
    }

    if (-not (Test-Path -LiteralPath $extractorSource)) {
        throw "Extractor source not found: $extractorSource"
    }

    $baselineDirectory = Join-Path $temporaryRoot 'baseline'
    $currentDirectory = Join-Path $temporaryRoot 'current'
    $sourceDirectory = Join-Path $temporaryRoot 'source'
    $reportRoot = Join-Path $temporaryRoot 'report'
    New-Item -ItemType Directory -Force -Path $baselineDirectory, $currentDirectory, $sourceDirectory | Out-Null

    $baselineSource = Join-Path $sourceDirectory 'Baseline.cs'
    $currentSource = Join-Path $sourceDirectory 'Current.cs'
    [System.IO.File]::WriteAllText($baselineSource, @'
public static class SurfaceFixture
{
    public static int Kept() { return 1; }

    public static int Removed() { return 2; }
}
'@, [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::WriteAllText($currentSource, @'
public static class SurfaceFixture
{
    public static int Kept() { return 1; }
}
'@, [System.Text.UTF8Encoding]::new($false))

    $baselineAssembly = Join-Path $temporaryRoot 'Baseline.dll'
    $currentAssembly = Join-Path $temporaryRoot 'Current.dll'
    New-FixtureAssembly -SourcePath $baselineSource -OutputAssembly $baselineAssembly
    New-FixtureAssembly -SourcePath $currentSource -OutputAssembly $currentAssembly

    $baselinePackage = Join-Path $baselineDirectory "$fixtureId.$fixtureVersion.nupkg"
    $currentPackage = Join-Path $currentDirectory "$fixtureId.$fixtureVersion.nupkg"
    New-FixturePackage -Path $baselinePackage -AssemblyPath $baselineAssembly
    New-FixturePackage -Path $currentPackage -AssemblyPath $currentAssembly

    & $pwshPath -NoProfile -File $compareScript `
        -BaselinePackagesPath $baselineDirectory `
        -PackagesPath $currentDirectory `
        -OutputRoot $reportRoot `
        -Version $fixtureVersion

    $exitCode = $LASTEXITCODE

    if ($exitCode -eq 0) {
        throw 'The binary API diff gate did not fail for a removed public member.'
    }

    $report = Get-ChildItem -LiteralPath $reportRoot -Recurse -Filter 'binary-api-diff.json' -File |
        Select-Object -First 1

    if ($null -eq $report) {
        throw "The gate failed but produced no JSON report under '$reportRoot'."
    }

    $document = Get-Content -LiteralPath $report.FullName -Raw | ConvertFrom-Json
    $removedChanges = @($document.changes | Where-Object { $_.Kind -eq 'removed' -and $_.Signature -match 'Removed' })

    if ($document.overallStatus -ne 'failed') {
        throw "Expected overallStatus 'failed', found '$($document.overallStatus)'."
    }

    if ($removedChanges.Count -eq 0) {
        throw 'The report did not contain a removed change for the dropped member.'
    }

    & $pwshPath -NoProfile -File $compareScript `
        -BaselinePackagesPath $baselineDirectory `
        -PackagesPath $baselineDirectory `
        -OutputRoot $reportRoot `
        -Version $fixtureVersion

    if ($LASTEXITCODE -ne 0) {
        throw 'The binary API diff gate failed for identical baseline and current packages.'
    }

    $document = Get-Content -LiteralPath $report.FullName -Raw | ConvertFrom-Json

    if ($document.overallStatus -ne 'passed') {
        throw "Expected overallStatus 'passed' for identical packages, found '$($document.overallStatus)'."
    }

    Write-Host 'Binary API negative test OK: a removed public member failed the gate and identical packages passed.' -ForegroundColor Green
    Write-Host "Removed member: $($removedChanges[0].Signature)"
    Write-Host "Report: $($report.FullName)"
    exit 0
}
finally {
    if (-not $KeepArtifacts -and (Test-Path -LiteralPath $temporaryRoot)) {
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
    elseif ($KeepArtifacts) {
        Write-Host "Kept temporary artifacts at: $temporaryRoot"
    }
}
