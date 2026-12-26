# C# parity with the PowerShell module

One row per public function of the script module.

- **Status** rates the C# library: `match` (does the same, or differs on purpose as noted), `partial`, `missing`.
  It comes from reading both sides and offline tests with a fake client.
- **Live**: `no`, or the date and client version of a check on a real client. Until then `match` means "asks the client
  the same thing", not "works".
- `needs-client` marks questions that need a real client.

Current count: 51 match, 4 partial, 5 missing of 60. None checked live.

Left to the cmdlet layer for all functions: `ShouldProcess`, several computers, names or IDs per call, `ComputerName` on
results that are plain values, and warnings when nothing was found.

| PowerShell function | C# (on `CCMClient`) | Status | Live | Notes |
|---|---|---|---|---|
| ConvertFrom-CCMLogFile | none | missing | no | No parser for either log format. |
| ConvertFrom-CCMSchedule | none | missing | no | No schedule decoder. |
| ConvertTo-CCMLogFile | `CMTraceLog.Write` | partial | no | Formats entries; there is no type for parsed entries to write back. |
| Get-CCMApplication | `Applications.GetApplications` | match | no | Unknown states show as "Unknown (n)". |
| Get-CCMBaseline | `Baselines.GetBaselines` | match | no |  |
| Get-CCMCacheContent | `Cache.GetCacheContent` | match | no |  |
| Get-CCMCacheInfo | `Cache.GetCacheInfo` | match | no |  |
| Get-CCMCimInstance | `Connection.Query` | partial | no | WQL only; class name, filter and property list are for the cmdlet. |
| Get-CCMClientDirectory | `Info.GetClientDirectory` | match | no | A missing value gives null; PS writes an error. |
| Get-CCMClientInfo | `Info.GetClientInfo` | match | no | Grouped into objects; the cmdlet must flatten them to `DDR-LastReportDate` and so on, and write `Errors` as errors. |
| Get-CCMClientVersion | `Info.GetClientVersion` | match | no |  |
| Get-CCMCurrentManagementPoint | `Site.GetCurrentManagementPoint` | match | no |  |
| Get-CCMCurrentSoftwareUpdatePoint | `Site.GetCurrentSoftwareUpdatePoint` | match | no |  |
| Get-CCMCurrentWindowAvailableTime | `MaintenanceWindows.GetCurrentWindowAvailableTime` | match | no | One type per call. Returns a `TimeSpan`; the cmdlet formats it. The PS warning about a different fallback setting is for the cmdlet. |
| Get-CCMDNSSuffix | `Site.GetDnsSuffix` | match | no |  |
| Get-CCMExecStartupTime | `Info.GetExecStartup` | match | no | A stopped service is returned without a time; PS looks up process 0. |
| Get-CCMGUID | `Info.GetGuid` | match | no |  |
| Get-CCMLastHardwareInventory | `Info.GetLastInventory` | match | no |  |
| Get-CCMLastHeartbeat | `Info.GetLastInventory` | match | no |  |
| Get-CCMLastScheduleTrigger | `Actions.GetScheduleHistory` | match | no | With a wildcard, each ID is wrapped in % on its own; PS stops wrapping all of them if one has a %. |
| Get-CCMLastSoftwareInventory | `Info.GetLastInventory` | match | no |  |
| Get-CCMLoggingConfiguration | `Logging.GetLoggingConfiguration` | match | no |  |
| Get-CCMMaintenanceWindow | `MaintenanceWindows.GetMaintenanceWindows` | match | no | No windows gives an empty list; the cmdlet must write the PS placeholder object. |
| Get-CCMPackage | `SoftwareDistribution.GetPackages` | match | no | All WMI properties are in `Properties`. |
| Get-CCMPrimaryUser | `Info.GetPrimaryUsers` | match | no |  |
| Get-CCMProvisioningMode | `Info.GetProvisioningMode` | match | no |  |
| Get-CCMRegistryProperty | `Connection.GetRegistryValue` | partial | no | One named value; PS takes many, or all when omitted. |
| Get-CCMServiceWindow | `MaintenanceWindows.GetServiceWindows` | match | no | As Get-CCMMaintenanceWindow for no windows. |
| Get-CCMSite | `Site.GetSiteCode` | match | no |  |
| Get-CCMSoftwareUpdate | `SoftwareUpdates.GetSoftwareUpdates` | match | no |  |
| Get-CCMSoftwareUpdateGroup | `SoftwareUpdates.GetSoftwareUpdateGroups` | match | no | `UserUIExperience` is right for every group (see PowerShell bugs). |
| Get-CCMSoftwareUpdateSettings | `SoftwareUpdates.GetSoftwareUpdateSettings` | match | no |  |
| Get-CCMTaskSequence | `SoftwareDistribution.GetTaskSequences` | match | no | Several package IDs work (see PowerShell bugs). |
| Invoke-CCMApplication | `Applications.InvokeApplication` | match | no | One application per call. Refusal throws with the code; PS gives `AppMethodInvoked = $false`. |
| Invoke-CCMBaseline | `Baselines.InvokeBaseline` | match | no | One baseline per call. Refusal throws; PS gives `Invoked = $false`. |
| Invoke-CCMClientAction | `Actions.InvokeAction` | match | no | One action per call. |
| Invoke-CCMCommand | none | missing | no | No arbitrary script blocks. `RemoteCOMHelper` has the named pipe transport to build on. |
| Invoke-CCMPackage | `SoftwareDistribution.Invoke` | match | no | Takes items from `GetPackages`. No schedule gives an empty list; the cmdlet must warn. |
| Invoke-CCMResetPolicy | `Actions.ResetPolicy` | match | no |  |
| Invoke-CCMSoftwareUpdate | `SoftwareUpdates.InstallUpdates` | match | no | Checks `ReturnValue`; PS does not. An empty ID list installs nothing. |
| Invoke-CCMTaskSequence | `SoftwareDistribution.Invoke` | match | no | As Invoke-CCMPackage. |
| Invoke-CCMTriggerSchedule | `Actions.TriggerSchedule` | match | no | One ID per call. |
| Invoke-CIMPowerShell | none | missing | no | As Invoke-CCMCommand. |
| New-LoopAction | none | missing | no | Pure PowerShell control flow; needs only a cmdlet, if anything. |
| Remove-CCMCacheContent | `Cache.RemoveCacheContent` | match | no | Takes items from `GetCacheContent`, so "clear" is a loop over all of them. Assumes that WMI `CacheID` is the COM element ID, as Get-CCMCacheContent does. |
| Repair-CCMCacheLocation | `Cache.RepairCacheLocation` | match | no |  |
| Set-CCMCacheLocation | `Cache.SetCacheLocation` | match | no | Needs a path with a drive. A failed change throws; PS returns false. |
| Set-CCMCacheSize | `Cache.SetCacheSize` | match | no | A failed change throws; PS returns false. |
| Set-CCMClientAlwaysOnInternet | `Site.SetClientAlwaysOnInternet` | match | no |  |
| Set-CCMDNSSuffix | `Site.SetDnsSuffix` | match | no |  |
| Set-CCMLoggingConfiguration | `Logging.SetLoggingConfiguration` | partial | no | Writes DWORD, PS writes strings. Which one the client expects is `needs-client`. The restart warning is for the cmdlet. |
| Set-CCMManagementPoint | `Site.SetCurrentManagementPoint` | match | no |  |
| Set-CCMProvisioningMode | `Info.SetProvisioningMode`, `Info.SetProvisioningMaxMinutes` | match | no |  |
| Set-CCMRegistryProperty | `Connection.SetRegistryValue` | match | no | Without `force`, a value that does not exist gives false; the cmdlet must turn that into the PS warning. |
| Set-CCMSite | `Site.SetSiteCode` | match | no |  |
| Test-CCMIsClientAlwaysOnInternet | `Site.IsClientAlwaysOnInternet` | match | no |  |
| Test-CCMIsClientOnInternet | `Site.IsClientOnInternet` | match | no |  |
| Test-CCMIsWindowAvailableNow | `MaintenanceWindows.TestWindowAvailableNow` | match | no | As Get-CCMCurrentWindowAvailableTime. |
| Test-CCMStaleLog | `Logging.TestLog` | match | no | Compares with the current time, PS with midnight, so logs are stale earlier. Finds ccmsetup.log on the target's Windows drive. The fallback works (see PowerShell bugs). |
| Write-CCMLogEntry | `CMTraceLog.Write` | match | no | Rollover keeps every old file (see PowerShell bugs). |

## Open points in C#

- PS accepts CimSession and PSSession and reuses them. C# has one computer name with optional credentials over DCOM, no
  WinRM. `ICCMConnection` is the place to add another transport.
- An unreadable WMI date becomes null without an error (`WMIHelper.ConvertWmiDateTime`). Clients may store all-zero
  dates for "never", so check before making it throw.

## needs-client

- `SMS_Client` methods, `InstallUpdates` and `CCM_Application` methods on a remote client over DCOM. The project README
  says that some of them do not work well remotely over CIM.
- Whether `SMS_Client` methods return an output object through System.Management. C# throws if they do not.
- Whether `InstallUpdates` returns 0 on success, and accepts update instances from a query.
- Remote COM with and without explicit credentials: the pipe needs TCP 445 and a `LOGON32_LOGON_NEW_CREDENTIALS` token.
- Whether the cache COM object accepts the calls from a PowerShell that WMI started.
- WQL escapes a quote as `\'`; PS uses double quotes without escaping. Same result expected.
- Registry types of LogLevel, LogMaxSize and LogMaxHistory under `CCM\Logging\@Global`.
- WMI types of the model properties that are `object`.
- Whether the bias sign in log entries (`-300` for UTC-5) matches what the client writes.

## PowerShell bugs: do not port

- Set-CCMProvisioningMode.ps1:78-79: remote script block declares `$StatuSetProvisioningModeSplats` but splats `$SetProvisioningModeSplat`, so the remote `-Status` call has no arguments.
- Set-CCMSite.ps1:44-53: the remote branch never sets or emits `SiteSet`, and the catch (:55-58) sets it but does not emit it.
- Multiple `-PackageID` values join with `OR PRG_ProgramName =`, so the second and later IDs are compared with the wrong column: Invoke-CCMPackage.ps1:72, Get-CCMTaskSequence.ps1:44, Invoke-CCMTaskSequence.ps1:69. Get-CCMPackage.ps1:47 is correct.
- Get-CCMSoftwareUpdateGroup.ps1:104 reads `$xml_Reserved1` before it is assigned at :122, so `UserUIExperience` is empty for the first group and carries the previous group's value after that.
- Invoke-CCMApplication.ps1:73-74 casts the whole `Revision` and `IsMachineTarget` arrays rather than the matching element, so multi-ID calls send wrong values (a multi-element bool array is always true; tested).
- Invoke-CCMSoftwareUpdate.ps1:111-117 silently drops any CimException other than the known one; only `Invoked = $false` shows it.
- Invoke-CCMBaseline.ps1:129 passes `Arguments` to `Invoke-CCMCommand`, which only has `-ArgumentList` (Invoke-CCMCommand.ps1:10). Over a PSSession the call fails binding, the catch at :150 hides it, and `Invoked` is always false.
- `Remove-CCMCacheContent -Clear` deletes nothing: the outer loop is over `$ContentID`, which is empty (PS:63) [ran with a mock COM object].
- `Set-CCMLoggingConfiguration -LogLevel` never maps the name to a number: the switch at PS:32 lacks `-regex`, so `'^LogLevel$'` never matches and the text `Verbose` is written to the registry [ran with a mock]. It also ignores the result of Set-CCMRegistryProperty (PS:76-80).
- `Test-CCMIsWindowAvailableNow` fails for remote computers: it calls `Get-StringFromTimespan` (PS:151), which is not in FunctionsToLoad (PS:63).
- `Test-CCMStaleLog`: `.Where()` never returns null (PS:95-100), so a missing log does not reach the ccmsetup fallback; the null LastModified throws on conversion instead [ran, pattern only]. PS:116 also tests `$MEMCMClientInstallLogInfo`, which is never assigned.
- `CMLogEntry.ToString()` writes two offsets, e.g. `10:11:12.123+00+300` (CMLogEntry.ps1:84-85) [ran]. This affects ConvertTo-CCMLogFile.
- Get-CCMCurrentWindowAvailableTime (PS:87,109) and Test-CCMIsWindowAvailableNow (PS:100,122) switch on the whole `$MWType` array, not the current `$MW`. With two or more types the fallback value is an array, which converts to true.
- `Write-CCMLogEntry` rollover: `Sort-Object -InputObject` does not sort (PS:38) [ran], so `_1` is copied over `_2` before `_2` moves on, losing history.
- `New-LoopAction -Iterations` sleeps before the first run, because `$FirstRunDone` is never initialised for ForLoop (PS:59) [ran].
- `ConvertFrom-CCMSchedule`: a simple schedule (`00012000`) after a normal one reuses the previous StartTime and MinuteDuration, which are not reset per iteration (PS:67-71,119-121). By reading only.
- `Get-CCMLastScheduleTrigger` makes ConnectionPreference mandatory in both ComputerName sets (PS:72-75), unlike every other function.
- `ConvertFrom-CCMSchedule` rejects recurrence type 6 (issue #57, proposed fix in PR #60).
