#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
    Compares the binary API surface of the packed packages with a published baseline.

.DESCRIPTION
    Extracts the public and protected contract (types, base types, interfaces, fields,
    methods, properties, and events) from every managed assembly inside each .nupkg of
    -PackagesPath and compares it, per package and target framework, with the baseline
    packages of -BaselineTag. Assemblies under tools/ (dotnet tools) are not part of the
    library surface and are not compared.

    Every removed entry and every changed signature fails the gate because compiled
    consumers of the baseline would break. Added entries are reported but do not fail the
    gate. The baseline is always derived from package artifacts (downloaded .nupkg files
    or -BaselinePackagesPath); it is never hand-written.

    The report is written to <OutputRoot>/<version>/ as Markdown and JSON, together with
    the full baseline and current surface dumps per package.

.PARAMETER BaselineTag
    Release tag of the baseline. The leading "v" is stripped to obtain the package
    version. Defaults to v1.0.0-preview.6.

.PARAMETER BaselinePackagesPath
    Local folder that holds the baseline .nupkg files. When omitted, the packages are
    downloaded from the NuGet flat container into artifacts/api-binary/baseline/<version>.

.PARAMETER PackagesPath
    Folder with the .nupkg files of the current build. Defaults to artifacts/packages.

.PARAMETER OutputRoot
    Report root. Defaults to artifacts/api-binary-diff.

.PARAMETER Version
    Report label. Defaults to the product version evaluated from MSBuild.

.PARAMETER RepositoryRoot
    Repository root. Defaults to two levels above this script.

.EXAMPLE
    pwsh scripts/api/compare-binary-api.ps1

.EXAMPLE
    pwsh scripts/api/compare-binary-api.ps1 -BaselineTag v1.0.0-preview.4 -OutputRoot artifacts/api-binary-diff
#>

[CmdletBinding()]
param(
    [string]$BaselineTag = 'v1.0.0-preview.6',
    [string]$BaselinePackagesPath,
    [string]$PackagesPath = 'artifacts/packages',
    [string]$OutputRoot = 'artifacts/api-binary-diff',
    [string]$Version,
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$errors = [System.Collections.Generic.List[string]]::new()
$notes = [System.Collections.Generic.List[string]]::new()
$changes = [System.Collections.Generic.List[object]]::new()
$packageRows = [System.Collections.Generic.List[object]]::new()

function Resolve-RepoPath {
    param([Parameter(Mandatory)][string]$Path)

    if ([System.IO.Path]::IsPathRooted($Path)) {
        return $Path
    }

    return Join-Path $repositoryRoot $Path
}

function Get-ToolPath {
    param([Parameter(Mandatory)][string]$Name)

    $command = Get-Command $Name -ErrorAction SilentlyContinue

    if (-not $command) {
        throw "Required tool '$Name' was not found on PATH."
    }

    return $command.Source
}

function Get-ProductVersion {
    param([Parameter(Mandatory)][string]$DotnetPath)

    $project = Join-Path $repositoryRoot 'src/Jeninnet.Validation/Jeninnet.Validation.csproj'
    $value = & $DotnetPath msbuild $project -getProperty:Version -nologo

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet msbuild failed with exit code $LASTEXITCODE."
    }

    $text = ($value | Out-String).Trim()

    if ([string]::IsNullOrWhiteSpace($text)) {
        throw 'The evaluated MSBuild Version is empty.'
    }

    return $text
}

function Get-SafePathSegment {
    param([Parameter(Mandatory)][string]$Value)

    $safe = ($Value -replace '[^A-Za-z0-9._-]', '-').Trim('-', '.')

    if ([string]::IsNullOrWhiteSpace($safe)) {
        return 'unknown'
    }

    return $safe
}

function Get-RelativePath {
    param([Parameter(Mandatory)][string]$Path)

    return ([System.IO.Path]::GetRelativePath($repositoryRoot, $Path) -replace '\\', '/')
}

function Import-BinarySurface {
    if ('BinarySurface' -as [type]) {
        return
    }

    $sourcePath = Join-Path $PSScriptRoot 'BinarySurface.cs'

    if (-not (Test-Path -LiteralPath $sourcePath)) {
        throw "Binary surface extractor not found: $sourcePath"
    }

    Add-Type -Path $sourcePath
}

function Get-PackageIdentity {
    param([Parameter(Mandatory)][System.IO.FileInfo]$File)

    $archive = [System.IO.Compression.ZipFile]::OpenRead($File.FullName)

    try {
        $nuspec = $archive.Entries |
            Where-Object { $_.FullName.EndsWith('.nuspec', [System.StringComparison]::OrdinalIgnoreCase) } |
            Select-Object -First 1

        if ($null -eq $nuspec) {
            throw "Package '$($File.Name)' has no .nuspec entry."
        }

        return [System.IO.Path]::GetFileNameWithoutExtension($nuspec.FullName)
    }
    finally {
        $archive.Dispose()
    }
}

function Get-PackageMap {
    param([Parameter(Mandatory)][string]$Directory)

    $map = [System.Collections.Generic.SortedDictionary[string, System.IO.FileInfo]]::new([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($file in Get-ChildItem -LiteralPath $Directory -Filter '*.nupkg' -File) {
        $id = Get-PackageIdentity -File $file

        if ($map.ContainsKey($id)) {
            throw "Duplicate package '$id' found in '$Directory'."
        }

        $map[$id] = $file
    }

    return $map
}

function Get-BaselinePackageDirectory {
    param(
        [Parameter(Mandatory)][string[]]$Ids,
        [Parameter(Mandatory)][string]$BaselineVersion
    )

    $cacheDirectory = Join-Path $repositoryRoot ('artifacts/api-binary/baseline/' + (Get-SafePathSegment $BaselineVersion))
    New-Item -ItemType Directory -Force -Path $cacheDirectory | Out-Null

    foreach ($id in $Ids) {
        $target = Join-Path $cacheDirectory "$id.$BaselineVersion.nupkg"

        if (Test-Path -LiteralPath $target) {
            continue
        }

        $lower = $id.ToLowerInvariant()
        $uri = "https://api.nuget.org/v3-flatcontainer/$lower/$BaselineVersion/$lower.$BaselineVersion.nupkg"

        try {
            Invoke-WebRequest -Uri $uri -OutFile $target -TimeoutSec 180
            Write-Host "Downloaded baseline package: $id $BaselineVersion"
        }
        catch {
            Remove-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue
            $status = $null

            if ($_.Exception.Response) {
                $status = [int]$_.Exception.Response.StatusCode
            }

            if ($status -eq 404) {
                [void]$notes.Add("Package '$id' does not exist in the baseline '$BaselineVersion' (new package).")
                continue
            }

            [void]$errors.Add("Baseline package '$id $BaselineVersion' could not be downloaded from '$uri': $($_.Exception.Message)")
        }
    }

    return $cacheDirectory
}

function Get-SurfaceGroups {
    param([string[]]$Rows)

    $groups = @{}

    foreach ($row in $Rows) {
        if ($null -eq $row) {
            continue
        }

        $parts = $row -split "`t"

        if ($parts.Count -lt 4) {
            continue
        }

        $tfm = $parts[0]

        if (-not $groups.ContainsKey($tfm)) {
            $groups[$tfm] = [System.Collections.Generic.List[string]]::new()
        }

        [void]$groups[$tfm].Add((($parts | Select-Object -Skip 1) -join "`t"))
    }

    return $groups
}

function Get-MemberKey {
    param([Parameter(Mandatory)][string]$Signature)

    $parts = $Signature -split "`t"

    if ($parts.Count -lt 2) {
        return $Signature
    }

    return $parts[0] + '|' + $parts[1]
}

function New-Change {
    param(
        [Parameter(Mandatory)][string]$Package,
        [Parameter(Mandatory)][string]$Tfm,
        [Parameter(Mandatory)][string]$Kind,
        [Parameter(Mandatory)][string]$Signature,
        [string]$PreviousSignature
    )

    return [pscustomobject]@{
        Package           = $Package
        Tfm               = $Tfm
        Kind              = $Kind
        Breaking          = $Kind -ne 'added'
        Signature         = $Signature
        PreviousSignature = $PreviousSignature
    }
}

function Write-Report {
    param(
        [Parameter(Mandatory)][string]$ReportDirectory,
        [Parameter(Mandatory)][string]$ReportVersion,
        [Parameter(Mandatory)][string]$BaselineTag,
        [Parameter(Mandatory)][string]$BaselineVersion,
        [Parameter(Mandatory)][string]$BaselineDirectory,
        [Parameter(Mandatory)][string]$PackagesDirectory,
        [Parameter(Mandatory)][string]$OverallStatus,
        [Parameter(Mandatory)][hashtable]$Summary
    )

    $breaking = @($changes | Where-Object Breaking)
    $jsonPath = Join-Path $ReportDirectory 'binary-api-diff.json'
    $markdownPath = Join-Path $ReportDirectory 'binary-api-diff.md'
    $document = [ordered]@{
        schemaVersion   = 1
        version         = $ReportVersion
        baselineTag     = $BaselineTag
        baselineVersion = $BaselineVersion
        baselineSource  = Get-RelativePath $BaselineDirectory
        packagesSource  = Get-RelativePath $PackagesDirectory
        generatedAtUtc  = [DateTime]::UtcNow.ToString('o')
        overallStatus   = $OverallStatus
        summary         = [ordered]@{
            packages       = $Summary.packages
            packageTfmRows = $Summary.packageTfmRows
            baselineEntries = $Summary.baselineEntries
            currentEntries  = $Summary.currentEntries
            added           = $Summary.added
            removed         = $Summary.removed
            changed         = $Summary.changed
            breaking        = $Summary.breaking
        }
        packageTfm      = @($packageRows)
        changes         = @($changes)
        notes           = @($notes)
        errors          = @($errors)
    }

    $changeTable = foreach ($change in @($changes | Sort-Object Package, Tfm, Kind, Signature)) {
        $signature = ($change.Signature -replace "`t", ' ') -replace '\|', '\|'
        $previous = if ([string]::IsNullOrWhiteSpace($change.PreviousSignature)) { '' } else { ($change.PreviousSignature -replace "`t", ' ') -replace '\|', '\|' }
        "| $($change.Package) | $($change.Tfm) | $($change.Kind) | $($change.Breaking) | ``$signature`` | ``$previous`` |"
    }

    $packageTable = foreach ($row in $packageRows) {
        "| $($row.Package) | $($row.Tfm) | $($row.BaselineEntries) | $($row.CurrentEntries) | $($row.Added) | $($row.Removed) | $($row.Changed) |"
    }

    $markdown = [System.Text.StringBuilder]::new()
    [void]$markdown.AppendLine("# Binary API diff - $ReportVersion")
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine("- **Baseline:** ``$BaselineTag`` (``$BaselineVersion``)")
    [void]$markdown.AppendLine("- **Baseline packages:** ``$(Get-RelativePath $BaselineDirectory)``")
    [void]$markdown.AppendLine("- **Current packages:** ``$(Get-RelativePath $PackagesDirectory)``")
    [void]$markdown.AppendLine("- **Generated:** $([DateTime]::UtcNow.ToString('u'))")
    [void]$markdown.AppendLine("- **Overall:** **$($OverallStatus.ToUpperInvariant())**")
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Summary')
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('| Packages | Package/TFM rows | Baseline entries | Current entries | Added | Removed | Changed | Breaking |')
    [void]$markdown.AppendLine('|---:|---:|---:|---:|---:|---:|---:|---:|')
    [void]$markdown.AppendLine("| $($Summary.packages) | $($Summary.packageTfmRows) | $($Summary.baselineEntries) | $($Summary.currentEntries) | $($Summary.added) | $($Summary.removed) | $($Summary.changed) | $($Summary.breaking) |")
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Package/TFM coverage')
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('| Package | TFM | Baseline entries | Current entries | Added | Removed | Changed |')
    [void]$markdown.AppendLine('|---|---|---:|---:|---:|---:|---:|')
    [void]$markdown.AppendLine(($packageTable -join [Environment]::NewLine))
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Changes')
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('| Package | TFM | Kind | Breaking | Signature | Previous signature |')
    [void]$markdown.AppendLine('|---|---|---|---|---|---|')
    [void]$markdown.AppendLine(($changeTable -join [Environment]::NewLine))
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Notes')
    [void]$markdown.AppendLine()

    if ($notes.Count -eq 0) {
        [void]$markdown.AppendLine('No notes.')
    }
    else {
        foreach ($note in $notes) {
            [void]$markdown.AppendLine("- $note")
        }
    }

    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Errors')
    [void]$markdown.AppendLine()

    if ($errors.Count -eq 0) {
        [void]$markdown.AppendLine('No errors.')
    }
    else {
        foreach ($errorMessage in $errors) {
            [void]$markdown.AppendLine("- $errorMessage")
        }
    }

    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine('## Report files')
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine("- Markdown: ``$(Get-RelativePath $markdownPath)``")
    [void]$markdown.AppendLine("- JSON: ``$(Get-RelativePath $jsonPath)``")
    [void]$markdown.AppendLine("- Surfaces: ``$(Get-RelativePath (Join-Path $ReportDirectory 'surfaces'))``")

    $document | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $jsonPath -Encoding utf8
    Set-Content -LiteralPath $markdownPath -Value $markdown.ToString() -Encoding utf8

    return [pscustomobject]@{
        MarkdownPath = $markdownPath
        JsonPath     = $jsonPath
    }
}

try {
    $dotnet = Get-ToolPath 'dotnet'
    Import-BinarySurface

    $baselineVersion = ($BaselineTag -replace '^[vV]', '').Trim()

    if ([string]::IsNullOrWhiteSpace($baselineVersion)) {
        throw "Baseline tag '$BaselineTag' does not contain a version."
    }

    $productVersion = if ([string]::IsNullOrWhiteSpace($Version)) { Get-ProductVersion -DotnetPath $dotnet } else { $Version }
    $reportVersion = $productVersion
    $packagesDirectory = Resolve-RepoPath $PackagesPath

    if (-not (Test-Path -LiteralPath $packagesDirectory)) {
        throw "Packages folder not found: $packagesDirectory"
    }

    $currentMap = Get-PackageMap -Directory $packagesDirectory

    if ($currentMap.Count -eq 0) {
        throw "No .nupkg files were found in '$packagesDirectory'. Run the package-pack step first."
    }

    $baselineDirectory = if ([string]::IsNullOrWhiteSpace($BaselinePackagesPath)) {
        Get-BaselinePackageDirectory -Ids @($currentMap.Keys) -BaselineVersion $baselineVersion
    }
    else {
        Resolve-RepoPath $BaselinePackagesPath
    }

    if (-not (Test-Path -LiteralPath $baselineDirectory)) {
        throw "Baseline packages folder not found: $baselineDirectory"
    }

    $baselineMap = Get-PackageMap -Directory $baselineDirectory
    $ids = @(@($baselineMap.Keys) + @($currentMap.Keys) | Sort-Object -Unique)

    $reportDirectory = Join-Path (Resolve-RepoPath $OutputRoot) (Get-SafePathSegment $reportVersion)
    $baselineSurfaceDirectory = Join-Path $reportDirectory 'surfaces/baseline'
    $currentSurfaceDirectory = Join-Path $reportDirectory 'surfaces/current'

    if (Test-Path -LiteralPath $reportDirectory) {
        Remove-Item -LiteralPath $reportDirectory -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $baselineSurfaceDirectory, $currentSurfaceDirectory | Out-Null

    $baselineSurfaces = @{}
    $currentSurfaces = @{}

    foreach ($id in $ids) {
        if ($baselineMap.ContainsKey($id)) {
            $rows = [BinarySurface]::DumpPackage($baselineMap[$id].FullName)
            $baselineSurfaces[$id] = $rows
            [System.IO.File]::WriteAllLines((Join-Path $baselineSurfaceDirectory "$id.txt"), [string[]]$rows, [System.Text.UTF8Encoding]::new($false))
        }

        if ($currentMap.ContainsKey($id)) {
            $rows = [BinarySurface]::DumpPackage($currentMap[$id].FullName)
            $currentSurfaces[$id] = $rows
            [System.IO.File]::WriteAllLines((Join-Path $currentSurfaceDirectory "$id.txt"), [string[]]$rows, [System.Text.UTF8Encoding]::new($false))
        }
    }

    $summary = @{
        packages = 0
        packageTfmRows = 0
        baselineEntries = 0
        currentEntries = 0
        added = 0
        removed = 0
        changed = 0
        breaking = 0
    }

    foreach ($id in $ids) {
        $summary.packages++

        $baselineGroups = Get-SurfaceGroups -Rows @($baselineSurfaces[$id])
        $currentGroups = Get-SurfaceGroups -Rows @($currentSurfaces[$id])

        if ($baselineGroups.Count -eq 0 -and $currentGroups.Count -eq 0) {
            [void]$notes.Add("Package '$id' has no managed library surface under lib/, ref/, or analyzers/; it contributes no entries.")
        }

        $tfms = @(@($baselineGroups.Keys) + @($currentGroups.Keys) | Sort-Object -Unique)

        foreach ($tfm in $tfms) {
            $summary.packageTfmRows++
            $baselineLines = if ($baselineGroups.ContainsKey($tfm)) { @($baselineGroups[$tfm]) } else { @() }
            $currentLines = if ($currentGroups.ContainsKey($tfm)) { @($currentGroups[$tfm]) } else { @() }
            $baselineSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
            $currentSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)

            foreach ($line in $baselineLines) { [void]$baselineSet.Add($line) }
            foreach ($line in $currentLines) { [void]$currentSet.Add($line) }

            $added = @($currentLines | Where-Object { -not $baselineSet.Contains($_) })
            $removed = @($baselineLines | Where-Object { -not $currentSet.Contains($_) })
            $addedBuckets = @{}

            foreach ($line in $added) {
                $key = Get-MemberKey -Signature $line

                if (-not $addedBuckets.ContainsKey($key)) {
                    $addedBuckets[$key] = [System.Collections.Generic.List[string]]::new()
                }

                [void]$addedBuckets[$key].Add($line)
            }

            $consumedAdded = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
            $finalRemoved = [System.Collections.Generic.List[string]]::new()
            $changedCount = 0

            foreach ($line in $removed) {
                $key = Get-MemberKey -Signature $line
                $match = $null

                if ($addedBuckets.ContainsKey($key)) {
                    foreach ($candidate in $addedBuckets[$key]) {
                        if (-not $consumedAdded.Contains($candidate)) {
                            $match = $candidate
                            break
                        }
                    }
                }

                if ($null -ne $match) {
                    [void]$consumedAdded.Add($match)
                    [void]$changes.Add((New-Change -Package $id -Tfm $tfm -Kind 'changed' -Signature $match -PreviousSignature $line))
                    $changedCount++
                }
                else {
                    [void]$finalRemoved.Add($line)
                }
            }

            foreach ($line in $finalRemoved) {
                [void]$changes.Add((New-Change -Package $id -Tfm $tfm -Kind 'removed' -Signature $line -PreviousSignature $null))
            }

            foreach ($line in $added) {
                if (-not $consumedAdded.Contains($line)) {
                    [void]$changes.Add((New-Change -Package $id -Tfm $tfm -Kind 'added' -Signature $line -PreviousSignature $null))
                }
            }

            [void]$packageRows.Add([pscustomobject]@{
                Package         = $id
                Tfm             = $tfm
                BaselineEntries = $baselineLines.Count
                CurrentEntries  = $currentLines.Count
                Added           = $added.Count
                Removed         = $finalRemoved.Count
                Changed         = $changedCount
            })

            $summary.baselineEntries += $baselineLines.Count
            $summary.currentEntries += $currentLines.Count
            $summary.added += $added.Count
            $summary.removed += $finalRemoved.Count
            $summary.changed += $changedCount
        }
    }

    $summary.breaking = $summary.removed + $summary.changed
    $overall = if ($errors.Count -gt 0 -or $summary.breaking -gt 0) { 'failed' } else { 'passed' }
    $report = Write-Report -ReportDirectory $reportDirectory -ReportVersion $reportVersion -BaselineTag $BaselineTag -BaselineVersion $baselineVersion -BaselineDirectory $baselineDirectory -PackagesDirectory $packagesDirectory -OverallStatus $overall -Summary $summary

    Write-Host ''
    Write-Host "Binary API diff: $($overall.ToUpperInvariant())" -ForegroundColor $(if ($overall -eq 'passed') { 'Green' } else { 'Red' })
    Write-Host "Baseline: $BaselineTag ($baselineVersion)"
    Write-Host "Packages: $($summary.packages); package/TFM rows: $($summary.packageTfmRows); entries: $($summary.baselineEntries) baseline, $($summary.currentEntries) current"
    Write-Host "Changes: added $($summary.added), removed $($summary.removed), changed $($summary.changed) (breaking $($summary.breaking))"

    foreach ($note in $notes) {
        Write-Host "Note: $note"
    }

    foreach ($errorMessage in $errors) {
        Write-Host "Error: $errorMessage" -ForegroundColor Red
    }

    Write-Host "Report: $($report.MarkdownPath)"
    Write-Host "JSON  : $($report.JsonPath)"

    if ($overall -eq 'passed') {
        exit 0
    }

    exit 1
}
catch {
    Write-Host ''
    Write-Host "Binary API diff failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
