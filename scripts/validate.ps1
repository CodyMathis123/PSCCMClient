<#
.SYNOPSIS
    Offline validation: builds the C# solution, runs the xUnit tests and the Pester tests.
.DESCRIPTION
    Works on Linux, macOS and Windows. Needs the .NET 8 SDK and Pester 5.
    Live tests stay skipped unless PSCCM_LIVE_TESTS / PSCCM_LIVE_MUTATING are set. See AGENTS.md.
#>
[CmdletBinding()]
param([string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot -Parent
$Failed = @()

dotnet build "$Root/PSCCMClient.sln" -c $Configuration --nologo -v quiet -clp:ErrorsOnly
if ($LASTEXITCODE) { $Failed += 'dotnet build' }
else {
    dotnet test "$Root/PSCCMClient.sln" -c $Configuration --no-build --nologo
    if ($LASTEXITCODE) { $Failed += 'dotnet test' }
}

Import-Module Pester -MinimumVersion 5.0 -MaximumVersion 5.99
$Result = Invoke-Pester -Path "$Root/tests/PowerShell" -PassThru
if ($Result.Result -ne 'Passed') { $Failed += 'Pester' }

if ($Failed) { Write-Host "FAILED: $($Failed -join ', ')"; exit 1 }
Write-Host 'All offline checks passed'
