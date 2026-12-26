#region PSCCMClient Module

# Get public and private function definition files
$Public = @(Get-ChildItem -Path $PSScriptRoot\Public\*.ps1 -ErrorAction SilentlyContinue)
$Private = @(Get-ChildItem -Path $PSScriptRoot\Private\*.ps1 -ErrorAction SilentlyContinue)
$Classes = @(Get-ChildItem -Path $PSScriptRoot\Classes\*.ps1 -ErrorAction SilentlyContinue)
$Enums = @(Get-ChildItem -Path $PSScriptRoot\Enum\*.ps1 -ErrorAction SilentlyContinue)

# Dot source the files. Enums go first: CMLogEntry uses [Severity] and [CMLogType] at parse time
foreach ($Import in @($Enums + $Classes + $Private + $Public)) {
    try {
        . $Import.FullName
    }
    catch {
        Write-Error -Message "Failed to import function $($Import.FullName): $_"
    }
}

# Export the public functions, plus the aliases they declare with [Alias()]
Export-ModuleMember -Function $Public.BaseName -Alias *

#endregion PSCCMClient Module
