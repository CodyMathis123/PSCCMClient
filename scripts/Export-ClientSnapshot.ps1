<#
.SYNOPSIS
    Runs the read-only PSCCMClient functions on a real ConfigMgr client and saves each result as JSON.
.DESCRIPTION
    The snapshot is the reference for checking the C# port. Nothing on the client is changed.
    Output holds host, user and site names: it goes to the git-ignored Output folder. Never commit it.
.EXAMPLE
    ./scripts/Export-ClientSnapshot.ps1
#>
[CmdletBinding()]
param([string]$Path = (Join-Path (Split-Path $PSScriptRoot -Parent) 'Output/snapshot'))

Import-Module (Join-Path (Split-Path $PSScriptRoot -Parent) 'Source/PSCCMClient.psd1') -Force -ErrorAction Stop
$null = New-Item -Path $Path -ItemType Directory -Force

# Skipped: functions that need arguments
$Skip = 'Get-CCMCimInstance', 'Get-CCMRegistryProperty', 'Get-CCMLastScheduleTrigger'
$Functions = (Get-Command -Module PSCCMClient -CommandType Function).Name |
    Where-Object { ($_ -like 'Get-CCM*' -or $_ -like 'Test-CCMIs*') -and $_ -notin $Skip }

foreach ($Function in $Functions) {
    $Errors = $null
    try { $Output = @(& $Function -ErrorVariable Errors -ErrorAction SilentlyContinue) }
    catch { $Output = @(); $Errors = @($_) }
    [ordered]@{
        Function = $Function
        Errors   = @($Errors | ForEach-Object { "$_" })
        Output   = $Output
    } | ConvertTo-Json -Depth 6 | Set-Content -Path (Join-Path $Path "$Function.json") -Encoding utf8
    [pscustomobject]@{ Function = $Function; Items = $Output.Count; Errors = @($Errors).Count }
}
