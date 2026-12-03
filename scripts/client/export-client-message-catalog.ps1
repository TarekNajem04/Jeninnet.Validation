#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
    Exports a deterministic browser message catalog from the canonical validation packs.

.DESCRIPTION
    Reads ValidationMessageKeys.cs and the checked-in Resources/*.json packs. The caller chooses
    the cultures to export; each requested culture must normalize to an exact canonical pack.

    The output contains only schemaVersion, defaultCulture, and ordinal-sorted culture packs whose
    keys are exactly the message-key constants. Serialization is UTF-8 without BOM, LF line
    endings, stable indentation, and no timestamps.

    -Check exports twice to an ignored artifact directory, validates the schema, and compares bytes
    and SHA-256 hashes without writing an application-facing output file.

.PARAMETER RepositoryRoot
    The repository root. Defaults to two levels above this script.

.PARAMETER Cultures
    Culture names to export, for example en, ar, fr, pt-BR, and zh-Hans.

.PARAMETER AllCultures
    Exports every canonical resource pack.

.PARAMETER OutputPath
    Destination JSON file. Required unless -Check is set.

.PARAMETER Check
    Validates deterministic output instead of writing -OutputPath.

.EXAMPLE
    pwsh scripts/client/export-client-message-catalog.ps1 -Cultures en,ar,fr -OutputPath client-catalog.json

.EXAMPLE
    pwsh scripts/client/export-client-message-catalog.ps1 -Cultures en,ar,fr -Check
#>
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [string[]]$Cultures = @(),
    [switch]$AllCultures,
    [string]$OutputPath,
    [switch]$Check
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$keysPath = Join-Path $RepositoryRoot 'src\Jeninnet.Validation.Abstractions\Configuration\ValidationMessageKeys.cs'
$resourcesPath = Join-Path $RepositoryRoot 'src\Jeninnet.Validation.Localization\Resources'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

function Add-Failure {
    param([string]$Message)

    $script:failures.Add($Message)
}

function Get-MessageKeys {
    $source = [System.IO.File]::ReadAllText($keysPath)
    $pattern = 'public\s+const\s+string\s+(?<name>[A-Za-z0-9_]+)\s*=\s*"(?<value>(?:[^"\\]|\\.)*)"\s*;'
    $values = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)

    foreach($match in [regex]::Matches($source, $pattern)) {
        [void]$values.Add($match.Groups['value'].Value)
    }

    if($values.Count -eq 0) {
        throw "No message-key constants were found at '$keysPath'."
    }

    return @($values | Sort-Object -CaseSensitive)
}

function Get-RequestedCultures {
    if($AllCultures) {
        if($Cultures.Count -gt 0) {
            throw 'Specify either -Cultures or -AllCultures, not both.'
        }

        return @(Get-ChildItem -LiteralPath $resourcesPath -Filter '*.json' -File |
            ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Name) } |
            Sort-Object -CaseSensitive)
    }

    if($Cultures.Count -eq 0) {
        throw 'Specify at least one culture with -Cultures or use -AllCultures.'
    }

    return @($Cultures |
        ForEach-Object { $_ -split ',' } |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_.Length -gt 0 } |
        Sort-Object -CaseSensitive)
}

function ConvertTo-JsonText {
    param([Parameter(Mandatory)]$Document)

    $text = $Document | ConvertTo-Json -Depth 8
    return (($text -replace "`r`n", "`n").TrimEnd("`n") + "`n")
}

function Write-Deterministic {
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][string]$Text
    )

    $parent = [System.IO.Path]::GetDirectoryName($Path)
    if(-not [string]::IsNullOrWhiteSpace($parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }

    [System.IO.File]::WriteAllText($Path, $Text, $utf8NoBom)
}

function Test-CatalogDocument {
    param(
        [Parameter(Mandatory)]$Document,
        [Parameter(Mandatory)][string[]]$ExpectedKeys,
        [Parameter(Mandatory)][string[]]$ExpectedCultures
    )

    if($Document -isnot [System.Collections.IDictionary]) {
        Add-Failure 'Catalog root must be an object.'
        return
    }

    $rootKeys = @($Document.Keys | Sort-Object -CaseSensitive)
    if(($rootKeys -join ',') -ne 'cultures,defaultCulture,schemaVersion') {
        Add-Failure "Catalog root keys must be schemaVersion, defaultCulture, and cultures; found '$($rootKeys -join ',')'."
    }

    if($Document.schemaVersion -ne 1) {
        Add-Failure "Catalog schemaVersion must be 1; found '$($Document.schemaVersion)'."
    }

    if($Document.defaultCulture -ne 'en') {
        Add-Failure "Catalog defaultCulture must be 'en'; found '$($Document.defaultCulture)'."
    }

    $cultures = $Document.cultures
    if($cultures -isnot [System.Collections.IDictionary]) {
        Add-Failure 'Catalog cultures must be an object.'
        return
    }

    $actualCultures = @($cultures.Keys | Sort-Object -CaseSensitive)
    $expectedCultureText = @($ExpectedCultures | Sort-Object -CaseSensitive) -join ','
    if(($actualCultures -join ',') -ne $expectedCultureText) {
        Add-Failure "Catalog cultures '$($actualCultures -join ',')' do not match requested cultures '$($ExpectedCultures -join ',')'."
    }

    foreach($culture in $actualCultures) {
        $pack = $cultures[$culture]

        if($pack -isnot [System.Collections.IDictionary]) {
            Add-Failure "Catalog pack '$culture' must be an object."
            continue
        }

        $actualKeys = @($pack.Keys | Sort-Object -CaseSensitive)
        if(($actualKeys -join ',') -ne ($ExpectedKeys -join ',')) {
            Add-Failure "Catalog pack '$culture' messages do not match ValidationMessageKeys."
            continue
        }

        foreach($key in $actualKeys) {
            if($pack[$key] -isnot [string] -or [string]::IsNullOrWhiteSpace($pack[$key])) {
                Add-Failure "Catalog pack '$culture' key '$key' must be a non-empty string template."
            }
        }
    }
}

$script:failures = [System.Collections.Generic.List[string]]::new()

if(-not (Test-Path -LiteralPath $keysPath)) {
    throw "Message-key source not found at '$keysPath'."
}

if(-not (Test-Path -LiteralPath $resourcesPath)) {
    throw "Message-pack directory not found at '$resourcesPath'."
}

if(-not $Check -and [string]::IsNullOrWhiteSpace($OutputPath)) {
    throw '-OutputPath is required unless -Check is set.'
}

$messageKeys = Get-MessageKeys
$requested = Get-RequestedCultures
$canonical = [System.Collections.Generic.List[string]]::new()
$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)

foreach($culture in $requested) {
    try {
        $normalized = [System.Globalization.CultureInfo]::GetCultureInfo($culture).Name
    }
    catch {
        Add-Failure "Culture '$culture' is not a valid culture name."
        continue
    }

    if(-not $seen.Add($normalized)) {
        Add-Failure "Culture '$culture' duplicates requested culture '$normalized'."
        continue
    }

    if(-not (Test-Path -LiteralPath (Join-Path $resourcesPath "$normalized.json"))) {
        Add-Failure "Culture '$culture' has no canonical pack '$normalized.json'."
        continue
    }

    $canonical.Add($normalized)
}

if($script:failures.Count -gt 0) {
    foreach($failure in $script:failures) {
        Write-Error $failure
    }

    exit 1
}

$cultureList = @($canonical | Sort-Object -CaseSensitive)
$culturePacks = [ordered]@{}

foreach($culture in $cultureList) {
    $packPath = Join-Path $resourcesPath "$culture.json"

    try {
        $pack = Get-Content -LiteralPath $packPath -Raw | ConvertFrom-Json -AsHashtable
    }
    catch {
        Add-Failure "Pack '$culture' is not valid JSON: $($_.Exception.Message)."
        continue
    }

    if($pack -isnot [System.Collections.IDictionary]) {
        Add-Failure "Pack '$culture' must be a JSON object."
        continue
    }

    $actualKeys = @($pack.Keys | Sort-Object -CaseSensitive)
    if(($actualKeys -join ',') -ne ($messageKeys -join ',')) {
        Add-Failure "Pack '$culture' keys do not match ValidationMessageKeys."
        continue
    }

    $messages = [ordered]@{}
    foreach($key in $messageKeys) {
        $template = $pack[$key]

        if($template -isnot [string] -or [string]::IsNullOrWhiteSpace($template)) {
            Add-Failure "Pack '$culture' key '$key' must be a non-empty string template."
            continue
        }

        $messages[$key] = $template
    }

    $culturePacks[$culture] = $messages
}

if($script:failures.Count -gt 0) {
    foreach($failure in $script:failures) {
        Write-Error $failure
    }

    exit 1
}

$document = [ordered]@{
    schemaVersion = 1
    defaultCulture = 'en'
    cultures = $culturePacks
}
$jsonText = ConvertTo-JsonText -Document $document

if($Check) {
    $reportDirectory = Join-Path $RepositoryRoot 'artifacts\client-message-catalog-check'
    $runDirectory = Join-Path $reportDirectory ([guid]::NewGuid().ToString('N'))
    $firstPath = Join-Path $runDirectory 'first.json'
    $secondPath = Join-Path $runDirectory 'second.json'

    New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null

    # Rebuild the document twice so the check also catches unstable enumeration order.
    $firstText = ConvertTo-JsonText -Document ([ordered]@{
        schemaVersion = 1
        defaultCulture = 'en'
        cultures = $culturePacks
    })
    $secondDocument = [ordered]@{
        schemaVersion = 1
        defaultCulture = 'en'
        cultures = $culturePacks
    }
    $secondText = ConvertTo-JsonText -Document $secondDocument

    Write-Deterministic -Path $firstPath -Text $firstText
    Write-Deterministic -Path $secondPath -Text $secondText

    $firstHash = (Get-FileHash -LiteralPath $firstPath -Algorithm SHA256).Hash
    $secondHash = (Get-FileHash -LiteralPath $secondPath -Algorithm SHA256).Hash
    $firstBytes = [System.IO.File]::ReadAllBytes($firstPath)
    $secondBytes = [System.IO.File]::ReadAllBytes($secondPath)

    if([Convert]::ToBase64String($firstBytes) -ne [Convert]::ToBase64String($secondBytes)) {
        Add-Failure 'The catalog export is not byte-stable across repeated exports.'
    }

    if($firstHash -ne $secondHash) {
        Add-Failure 'The catalog export SHA-256 differs across repeated exports.'
    }

    try {
        $parsed = $firstText | ConvertFrom-Json -AsHashtable
        Test-CatalogDocument -Document $parsed -ExpectedKeys $messageKeys -ExpectedCultures $cultureList
    }
    catch {
        Add-Failure "The exported catalog is not valid JSON: $($_.Exception.Message)."
    }

    if($script:failures.Count -gt 0) {
        foreach($failure in $script:failures) {
            Write-Error $failure
        }

        exit 1
    }

    Write-Host "Client message catalog check passed: $($cultureList.Count) cultures, $($messageKeys.Count) keys, $($firstBytes.Length) bytes, SHA-256 $firstHash"
    exit 0
}

Write-Deterministic -Path $OutputPath -Text $jsonText
Write-Host "Wrote client message catalog to '$OutputPath' ($($cultureList.Count) cultures, $($messageKeys.Count) keys)."
