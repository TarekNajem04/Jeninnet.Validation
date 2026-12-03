#
# Copyright (c) Jeninnet.
# Part of the Jeninnet Platform.
# Repository: https://github.com/TarekNajem04/Jeninnet.Validation
# Licensed under the MIT License.
#

#requires -Version 7
<#
.SYNOPSIS
    Instantiates the local rule-pack template in an isolated hive and verifies the generated output.

.DESCRIPTION
    Installs templates/jeninnet-rulepack into a temporary custom template hive, creates a sample
    pack, and runs format, restore, build, test, pack, and consumer checks with the central product
    version. Raw output stays under the ignored artifacts tree; optional evidence logs can be copied
    to a private evidence directory with -EvidenceDir.

.PARAMETER RepositoryRoot
    The repository root. Defaults to two levels above this script.

.PARAMETER EvidenceDir
    Optional directory for template-build.log and consumer.log.

.OUTPUTS
    Exits 0 when all checks pass; throws and exits non-zero on the first failure.

.EXAMPLE
    pwsh scripts/templates/verify-rulepack-template.ps1

.EXAMPLE
    pwsh scripts/templates/verify-rulepack-template.ps1 -EvidenceDir private/tasks/1.0.0-preview.4/evidence/P4-006
#>
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [string]$EvidenceDir = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$originalNuGetPackages = $env:NUGET_PACKAGES

$repositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$templateDirectory = Join-Path $repositoryRoot 'templates\jeninnet-rulepack'
$propsPath = Join-Path $repositoryRoot 'Directory.Build.props'
$artifactRoot = Join-Path $repositoryRoot 'artifacts\templates\P4-006'
$runDirectory = Join-Path $artifactRoot ('run-' + [guid]::NewGuid().ToString('N'))

if(-not (Test-Path -LiteralPath $templateDirectory -PathType Container)) {
    throw "Rule-pack template not found at '$templateDirectory'."
}

if(-not (Test-Path -LiteralPath $propsPath -PathType Leaf)) {
    throw "Directory.Build.props not found at '$propsPath'."
}

$propsText = Get-Content -LiteralPath $propsPath -Raw
$versionMatch = [regex]::Match($propsText, '<Version>\s*([^<\s]+)\s*</Version>')
if(-not $versionMatch.Success) {
    throw "Could not read the central product version from '$propsPath'."
}

$productVersion = $versionMatch.Groups[1].Value
$evidenceDirectory = if([string]::IsNullOrWhiteSpace($EvidenceDir)) {
    $artifactRoot
}
else {
    (New-Item -ItemType Directory -Path $EvidenceDir -Force).FullName
}

New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $evidenceDirectory -Force | Out-Null

$buildLog = Join-Path $evidenceDirectory 'template-build.log'
$consumerLog = Join-Path $evidenceDirectory 'consumer.log'
foreach($logPath in @($buildLog, $consumerLog)) {
    if(Test-Path -LiteralPath $logPath) {
        Remove-Item -LiteralPath $logPath -Force
    }
}

function Add-LogLine {
    param(
        [string]$Path,
        [string]$Line
    )

    Add-Content -LiteralPath $Path -Value $Line -Encoding utf8
}

function Invoke-Step {
    param(
        [string]$Name,
        [string]$LogPath,
        [string[]]$Arguments,
        [string]$OutputLogPath = $LogPath
    )

    Write-Host "==> $Name"
    Add-LogLine -Path $LogPath -Line "==> $Name"
    Add-LogLine -Path $LogPath -Line "dotnet $($Arguments -join ' ')"

    & dotnet @Arguments 2>&1 | ForEach-Object {
        $line = $_.ToString()
        Write-Host $line
        Add-LogLine -Path $LogPath -Line $line
    }

    $exitCode = $LASTEXITCODE
    if($exitCode -ne 0) {
        throw "$Name failed with exit code $exitCode. See '$LogPath'."
    }

    if($OutputLogPath -ne $LogPath) {
        Add-LogLine -Path $OutputLogPath -Line "==> $Name (see template-build.log)"
    }
}

try {
    $hiveDirectory = Join-Path $runDirectory 'hive'
    $outputDirectory = Join-Path $runDirectory 'RulePackSmoke'
    $feedDirectory = Join-Path $runDirectory 'feed'
    $packageOutputDirectory = Join-Path $runDirectory 'package'
    $versionArguments = @("-p:Version=$productVersion", "-p:PackageVersion=$productVersion")
    New-Item -ItemType Directory -Path $feedDirectory -Force | Out-Null
    New-Item -ItemType Directory -Path $packageOutputDirectory -Force | Out-Null

    foreach($sourceProject in @(
        'src\Jeninnet.Validation.Abstractions\Jeninnet.Validation.Abstractions.csproj',
        'src\Jeninnet.Validation\Jeninnet.Validation.csproj',
        'src\Jeninnet.Validation.Analyzers\Jeninnet.Validation.Analyzers.csproj'
    )) {
        Invoke-Step -Name "pack $sourceProject for local verification feed" -LogPath $buildLog -Arguments (
            @('pack', (Join-Path $repositoryRoot $sourceProject), '-c', 'Release', '-o', $feedDirectory) + $versionArguments
        )
    }

    $env:NUGET_PACKAGES = Join-Path $runDirectory 'nuget-packages'

    Invoke-Step -Name 'install rule-pack template in isolated hive' -LogPath $buildLog -Arguments @(
        'new', 'install', $templateDirectory, '--force', '--debug:custom-hive', $hiveDirectory
    )

    Invoke-Step -Name 'create sample rule pack' -LogPath $buildLog -Arguments @(
        'new', 'jeninnet-rulepack', '-n', 'RulePackSmoke', '-o', $outputDirectory,
        '--productVersion', $productVersion,
        '--debug:custom-hive', $hiveDirectory
    )

    $packProject = Join-Path $outputDirectory 'src\RulePackSmoke\RulePackSmoke.csproj'
    $testProject = Join-Path $outputDirectory 'tests\RulePackSmoke.Tests\RulePackSmoke.Tests.csproj'
    $consumerProject = Join-Path $outputDirectory 'samples\RulePackSmoke.Consumer\RulePackSmoke.Consumer.csproj'

    foreach($project in @($packProject, $testProject, $consumerProject)) {
        if(-not (Test-Path -LiteralPath $project -PathType Leaf)) {
            throw "Generated project not found at '$project'."
        }
    }

    $nugetConfigPath = Join-Path $outputDirectory 'NuGet.config'
    $localFeedUri = $feedDirectory.Replace('\', '/')
    @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$localFeedUri" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
"@ | Set-Content -LiteralPath $nugetConfigPath -Encoding utf8

    $restoreArguments = @('--configfile', $nugetConfigPath)
    Invoke-Step -Name 'restore generated projects' -LogPath $buildLog -Arguments (@('restore', $packProject) + $restoreArguments + $versionArguments)
    Invoke-Step -Name 'restore generated tests' -LogPath $buildLog -Arguments (@('restore', $testProject) + $restoreArguments + $versionArguments)
    Invoke-Step -Name 'restore generated consumer' -LogPath $buildLog -Arguments (@('restore', $consumerProject) + $restoreArguments + $versionArguments)

    Invoke-Step -Name 'format generated pack' -LogPath $buildLog -Arguments @(
        'format', $packProject, '--verify-no-changes', '--no-restore'
    )
    Invoke-Step -Name 'format generated tests' -LogPath $buildLog -Arguments @(
        'format', $testProject, '--verify-no-changes', '--no-restore'
    )
    Invoke-Step -Name 'format generated consumer' -LogPath $buildLog -Arguments @(
        'format', $consumerProject, '--verify-no-changes', '--no-restore'
    )

    Invoke-Step -Name 'build generated pack' -LogPath $buildLog -Arguments (@('build', $packProject, '-c', 'Release', '--no-restore') + $versionArguments)
    Invoke-Step -Name 'build generated tests' -LogPath $buildLog -Arguments (@('build', $testProject, '-c', 'Release', '--no-restore') + $versionArguments)
    Invoke-Step -Name 'test generated pack' -LogPath $buildLog -Arguments (@('test', $testProject, '-c', 'Release', '--no-build', '--no-restore') + $versionArguments)
    Invoke-Step -Name 'pack generated rule pack' -LogPath $buildLog -Arguments (@('pack', $packProject, '-c', 'Release', '--no-build', '--no-restore', '-o', $packageOutputDirectory) + $versionArguments)

    $package = @(Get-ChildItem -LiteralPath $packageOutputDirectory -Filter 'RulePackSmoke.*.nupkg' -File)
    if($package.Count -ne 1) {
        throw "Expected one generated package, found $($package.Count)."
    }

    $expectedName = "RulePackSmoke.$productVersion.nupkg"
    if($package[0].Name -ne $expectedName) {
        throw "Generated package is '$($package[0].Name)'; expected '$expectedName'."
    }

    Invoke-Step -Name 'build separate consumer' -LogPath $consumerLog -Arguments (@('build', $consumerProject, '-c', 'Release', '--no-restore') + $versionArguments)
    Invoke-Step -Name 'run separate consumer' -LogPath $consumerLog -Arguments @(
        'run', '--project', $consumerProject, '-c', 'Release', '--no-build', '--no-restore'
    )

    Write-Host "Rule-pack template verification passed at version $productVersion."
    Write-Host "Logs: $buildLog"
    Write-Host "      $consumerLog"
}
finally {
    if($null -eq $originalNuGetPackages) {
        Remove-Item Env:NUGET_PACKAGES -ErrorAction SilentlyContinue
    }
    else {
        $env:NUGET_PACKAGES = $originalNuGetPackages
    }

    if(Test-Path -LiteralPath $runDirectory) {
        Remove-Item -LiteralPath $runDirectory -Recurse -Force
    }
}
