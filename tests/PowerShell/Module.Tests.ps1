# Offline tests: no Windows, WMI or ConfigMgr client needed.
BeforeDiscovery {
    $Root = Resolve-Path "$PSScriptRoot/../.."
    $PublicFunctions = (Get-ChildItem "$Root/Source/Public/*.ps1").BaseName
}

BeforeAll {
    $Root = Resolve-Path "$PSScriptRoot/../.."
    $script:Module = Import-Module "$Root/Source/PSCCMClient.psd1" -Force -PassThru -ErrorAction Stop
    $script:Parity = Get-Content "$Root/dev/PARITY.md"
}

Describe 'Public function <_>' -ForEach $PublicFunctions {
    It 'is exported' { $Module.ExportedFunctions.Keys | Should -Contain $_ }
    It 'has a docs page' { "$Root/docs/$_.md" | Should -Exist }
    It 'has exactly one row in dev/PARITY.md' {
        @($Parity -match "^\| $([regex]::Escape($_)) \|").Count | Should -Be 1
    }
}

Describe 'Module manifest' {
    It 'exports nothing that has no source file' {
        $Module.ExportedFunctions.Keys | ForEach-Object { "$Root/Source/Public/$_.ps1" | Should -Exist }
    }
    It 'exports the function aliases' {
        $Module.ExportedAliases.Keys | Should -Contain 'Get-CCMUpdate'
        $Module.ExportedAliases.Keys | Should -Contain 'Get-CCMLogFile'
    }
}

Describe 'ConvertFrom-CCMSchedule' {
    It 'decodes <Schedule> as <Type>' -ForEach @(
        @{ Schedule = '02C159C0381A2000'; Type = 'SMS_ST_RecurWeekly'; Expected = @{ Day = 2; ForNumberOfWeeks = 1; HourDuration = 7 } }
        @{ Schedule = '02C159C038222000'; Type = 'SMS_ST_RecurMonthlyByWeekday'; Expected = @{ Day = 2; ForNumberOfMonths = 2; WeekOrder = 0 } }
        @{ Schedule = '02C159C0382A2000'; Type = 'SMS_ST_RecurMonthlyByDate'; Expected = @{ MonthDay = 8; ForNumberOfMonths = 8 } }
    ) {
        $Result = ConvertFrom-CCMSchedule -ScheduleString $Schedule
        $Result.SmsProviderObjectPath | Should -Be $Type
        $Result.StartTime | Should -Be ([datetime]'2009-05-01T22:00:00')
        foreach ($Key in $Expected.Keys) { $Result.$Key | Should -Be $Expected[$Key] }
    }
    It 'splits concatenated schedules' {
        @(ConvertFrom-CCMSchedule -ScheduleString '02C159C0381A200002C159C0382A2000').Count | Should -Be 2
    }
}

Describe 'Log files' {
    It 'reads back what Write-CCMLogEntry wrote' {
        Write-CCMLogEntry -Value 'first', 'second' -Severity Warning -Component Test -Folder $TestDrive -FileName a.log
        $Entries = @(ConvertFrom-CCMLogFile -Path (Join-Path $TestDrive a.log))
        $Entries.Message | Should -Be @('first', 'second')
        $Entries[0].Component | Should -Be 'Test'
        "$($Entries[0].Type)" | Should -Be 'Warning'
        $Entries[0].Timestamp.Date | Should -Be ([datetime]::Today)
    }
}
