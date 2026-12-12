#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
Verifies the migration-fixtures migration fixtures: report shape, applied output, and idempotency.

.DESCRIPTION
Copies tests/fixtures/migration/before into a temporary workspace, runs analyze and apply,
compares the normalized JSON report with expected-report.json, rewrites the checked-in after
fixtures, and confirms a second apply writes nothing.

.PARAMETER UpdateExpected
Regenerate expected-report.json from the current tool output.

.PARAMETER EvidenceDir
Optional directory for idempotency.log and fixture-report.json copies.
#>
param(
    [switch]$UpdateExpected,
    [string]$EvidenceDir
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$fixtureRoot = Join-Path $repositoryRoot 'tests/fixtures/migration'
$beforeDirectory = Join-Path $fixtureRoot 'before'
$afterDirectory = Join-Path $fixtureRoot 'after'
$expectedReport = Join-Path $fixtureRoot 'expected-report.json'
$project = Join-Path $repositoryRoot 'src/Jeninnet.Validation.Migration/Jeninnet.Validation.Migration.csproj'

& dotnet build $project --nologo -v:quiet | Out-Null
if($LASTEXITCODE -ne 0) {
    throw "Building the migration tool failed with exit code $LASTEXITCODE."
}

$workspace = Join-Path ([System.IO.Path]::GetTempPath()) ('Jeninnet.MigrationFixtures.' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $workspace | Out-Null

try {
    Get-ChildItem -LiteralPath $beforeDirectory -Filter '*.cs' -File | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $workspace $_.Name)
    }

    $actualReport = Join-Path $workspace 'actual-report.json'
    & dotnet run --project $project --framework net10.0 --no-build -- migrate analyze $workspace --format json --output $actualReport | Out-Null
    if($LASTEXITCODE -ne 0) {
        throw "analyze failed with exit code $LASTEXITCODE."
    }

    $report = [System.IO.File]::ReadAllText($actualReport)
    $escapedWorkspace = $workspace.Replace('\', '\\')
    $report = $report.Replace(($escapedWorkspace + '\\'), 'tests/fixtures/migration/before/')
    $normalizedReport = $report -replace "`r`n", "`n"

    if($UpdateExpected) {
        Set-Content -LiteralPath $expectedReport -Value $normalizedReport -Encoding utf8 -NoNewline
    }
    elseif(-not (Test-Path -LiteralPath $expectedReport)) {
        throw "Missing expected-report.json. Re-run with -UpdateExpected once."
    }
    else {
        $expected = ([System.IO.File]::ReadAllText($expectedReport) -replace "`r`n", "`n")
        if(-not [string]::Equals($expected, $normalizedReport, [System.StringComparison]::Ordinal)) {
            throw 'The generated report does not match tests/fixtures/migration/expected-report.json.'
        }
    }

    & dotnet run --project $project --framework net10.0 --no-build -- migrate apply $workspace | Tee-Object -Variable applyOutput | Out-Null
    if($LASTEXITCODE -ne 0) {
        throw "The first apply failed with exit code $LASTEXITCODE."
    }

    if(Test-Path -LiteralPath $afterDirectory) {
        Remove-Item -LiteralPath $afterDirectory -Recurse -Force
    }
    New-Item -ItemType Directory -Path $afterDirectory | Out-Null

    Get-ChildItem -LiteralPath $workspace -Filter '*.cs' -File | Sort-Object Name | ForEach-Object {
        $text = [System.IO.File]::ReadAllText($_.FullName) -replace "`r`n", "`n"
        $text = $text -replace "`n", "`r`n"
        [System.IO.File]::WriteAllText(
            (Join-Path $afterDirectory $_.Name), $text, [System.Text.UTF8Encoding]::new($true))
    }

    & dotnet run --project $project --framework net10.0 --no-build -- migrate apply $workspace --check | Out-Null
    $checkExit = $LASTEXITCODE
    if($checkExit -ne 0) {
        throw "apply --check failed on the migrated fixture with exit code $checkExit."
    }

    $secondOutput = (& dotnet run --project $project --framework net10.0 --no-build -- migrate apply $workspace) -join [Environment]::NewLine
    if($LASTEXITCODE -ne 0) {
        throw "The second apply failed with exit code $LASTEXITCODE."
    }
    if($secondOutput -notmatch 'Done: 0 file\(s\) changed') {
        throw "The second apply was not a no-op: $secondOutput"
    }

    if($EvidenceDir) {
        New-Item -ItemType Directory -Path $EvidenceDir -Force | Out-Null
        $log = @(
            'migration-fixtures fixture verification',
            "Generated: $([DateTime]::UtcNow.ToString('u'))",
            "Files: $((Get-ChildItem -LiteralPath $beforeDirectory -Filter '*.cs' -File).Count)",
            ($applyOutput -join [Environment]::NewLine),
            "Second apply: $secondOutput",
            'apply --check after migration: exit 0',
            'Result: idempotent; no silent rewrites'
        ) -join [Environment]::NewLine
        Set-Content -LiteralPath (Join-Path $EvidenceDir 'idempotency.log') -Value $log -Encoding utf8
        Set-Content -LiteralPath (Join-Path $EvidenceDir 'fixture-report.json') -Value $normalizedReport -Encoding utf8 -NoNewline
    }

    Write-Host 'migration-fixtures fixture verification passed: report matches, after sources updated, second apply is a no-op.'
}
finally {
    Remove-Item -LiteralPath $workspace -Recurse -Force -ErrorAction SilentlyContinue
}
