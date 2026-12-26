# C# parity with the PowerShell module

One row per public function. PowerShell in `Source/` defines correct behaviour.

- **Status** rates the C# library: `match`, `partial` (main result right, with gaps), `wrong` (main result or
  reported outcome is wrong), `missing`.
- **Live**: `no`, or the date and client version of a check on a real client. Nothing has been checked live since this
  file was started, so even `match` means "reads the same", not "works".
- `needs-client` marks claims that need a real client to settle, `docs` marks claims taken from Microsoft's SDK reference.

The first version came from a static audit in December 2026. File and line references date from then and will
drift; trust the code. Remove a defect when it is fixed.

Current count: 3 match, 26 partial, 24 wrong, 7 missing of 60.

| PowerShell function | C# equivalent | Status | Live | Gaps |
|---|---|---|---|---|
| ConvertFrom-CCMLogFile | none | missing | no | No parser for either log format (PS:42, PS:132), and no Severity, Filter, ParseSMSTS or timestamp filters. No CMLogEntry type. |
| ConvertFrom-CCMSchedule | none | missing | no | No schedule token decoder (PS:55-195). `Schedules` from GetServiceWindows is an opaque string. |
| ConvertTo-CCMLogFile | none | missing | no | No writer for a set of entries (PS:6-10). |
| Get-CCMApplication | `CCMApplicationService.GetApplications` / `GetApplicationsByName` | partial | no | Namespace, class and unfiltered query match (PS :26-27; Svc/CCMApplicationService.cs:62-63). Name is a case-insensitive regex, PS is exact `-eq` (PS :85; cs:142). No `-ApplicationID` (PS :87-89) and no multi-name. No `-IncludeIcon`: `Icon` is declared, never set (PS :133-137; Mdl/CCMApplication.cs:207). Array-valued `AllowedActions`, `InProgressActions`, `AppDTs` are flattened with `ToString()` (PS :130; cs:81,97,105); array types needs-client. All 38 default PS properties are present by name. Null bool/int become false/0. Dates via `ConvertWmiDateTime`: OK. |
| Get-CCMBaseline | `CCMBaselineService.GetBaselines` | partial | no | Namespace, class, filter, all 5 output properties and status map match (PS :22,55,87-90; Svc/CCMBaselineService.cs:52-69,143-150). Single name only (PS :6). Null status: PS `[int]$null` = 0 = "Non-Compliant" (PS :89), C# "Unknown" (cs:141); C# is arguably better. Unmapped status: PS null, C# "Unknown". |
| Get-CCMCacheContent | Cache.GetCacheContent | match | no | Same class and all 8 mapped properties (Cache:92-107, PS:50-57). Minor: nulls become ""/0/false; bad dates become null silently (WMI:122-125). Model says ContentSize is bytes (CCMCacheModels.cs:61); unit is `needs-client`. |
| Get-CCMCacheInfo | Cache.GetCacheInfo | match | no | Same namespace/class (Cache:51-52, PS:18-19) and properties. Minor: no instance gives `null` (Cache:69) vs an object with null Location/Size (PS:55-59); null Size becomes 0 (Cache:60). |
| Get-CCMCimInstance | none on a service; `WMIHelper.QueryObjects` (public static) | partial | no | Raw WQL only, WMIHelper.cs:167-172. No `-ClassName`/`-Filter` (Get-CCMCimInstance.ps1:9,13), no `root\cimv2` default (:5), no CimSession/PSSession (:20,:29). Caller builds the remote path. Dates stay DMTF strings; Get-CimInstance gives DateTime. |
| Get-CCMClientDirectory | `CCMClientInfoService.GetClientDirectory` | partial | no | Hive/key/value and `TrimEnd('\')` match: Get-CCMClientDirectory.ps1:18-20,42 vs CCMClientInfoService.cs:183-190. Credentials dropped: `new CCMRegistryService(_computerName)` :182 (C6). Missing value returns "", PS writes an error (Get-CCMRegistryProperty.ps1:111). |
| Get-CCMClientInfo | `CCMClientInfoService.GetClientInfo` (`CCMClient.GetClientInfo`) | partial | no | `ClientGUIDChangeDate` always null (C8). DDR/HINV/SINV `LastMajorReportVersion`/`LastMinorReportVersion` missing: Get-CCMClientInfo.ps1:77-78,85-86,93-94 vs CCMClientInfoService.cs:90-109, CCMClientInfoModels.cs:72-97. Remote `SiteCode`, `DNSSuffix`, both internet flags come from WMI properties PS never reads (C7). Failures become ""/0/false (bare catches at CCMClientInfoService.cs:308,323,338,356,391,411,449,655,684). Registry fields drop credentials (C6). MP, SUP, cache and logging sources do match PS (:317, :332, :346, :420-438). |
| Get-CCMClientVersion | `CCMClientInfoService.GetClientVersion` | match | no | Same namespace and WQL: Get-CCMClientVersion.ps1:18-19 vs CCMClientInfoService.cs:152-153. Plain string, no ComputerName. Shares the swallowed-error defect: unreachable host gives "" (C5). |
| Get-CCMCurrentManagementPoint | `CCMSiteService.GetCurrentManagementPoint` | wrong | no | PS `SMS_Authority.CurrentManagementPoint` (Get-CCMCurrentManagementPoint.ps1:19-20); C# `CCM_Authority WHERE CurrentManagementPoint = TRUE`, returns `Name` (CCMSiteService.cs:115,122). `Version`, `Type` are extra (:123-124) (C3). The correct query exists but is private: CCMClientInfoService.cs:317. |
| Get-CCMCurrentSoftwareUpdatePoint | `CCMSiteService.GetCurrentSoftwareUpdatePoint` | wrong | no | PS `root\ccm\SoftwareUpdates\WUAHandler` `CCM_UpdateSource.ContentLocation` (Get-CCMCurrentSoftwareUpdatePoint.ps1:19-20); C# `CCM_SoftwareUpdatesClientConfig.WSUSLocationServer` + `Port`, `UseSSL` (CCMSiteService.cs:181-191) (C3). Correct query is private: CCMClientInfoService.cs:332. |
| Get-CCMCurrentWindowAvailableTime | MaintenanceWindows.GetCurrentWindowAvailableTime | wrong | no | Missing arguments and invented output names (A3a). |
| Get-CCMDNSSuffix | `CCMSiteService.GetDNSSuffix` | partial | no | Same COM method: Get-CCMDNSSuffix.ps1:18-19 vs CCMSiteService.cs:221. Remote always "" (C1). COM failure returns "", so the catch at :229 is dead. |
| Get-CCMExecStartupTime | `CCMClientInfoService.GetExecStartupTime`; `CCMRegistryService.GetExecStartupTime` | partial | no | ClientInfo version: same Win32_Service to Win32_Process chain and date conversion (Get-CCMExecStartupTime.ps1:18,49 vs CCMClientInfoService.cs:252-264); `ServiceState` missing (PS :60). Registry version: `root\CCM` `CCM_Service.ProcessStartTime`, CCMRegistryService.cs:295-304 (C11). |
| Get-CCMGUID | `CCMRegistryService.GetGuid` | partial | no | Same class and properties: Get-CCMGUID.ps1:18-19 vs CCMRegistryService.cs:219-228. No ComputerName (CCMClientInfoModels.cs:138-154). PS passes `ClientIDChangeDate` through untouched (:51); C# parses it as a DMTF datetime (:227) and returns null if the property is a plain string (`needs-client`, C8). |
| Get-CCMLastHardwareInventory | `CCMClientInfoService.GetLastHardwareInventory` | partial | no | Namespace, class, `{...0001}` filter match (Get-CCMLastHardwareInventory.ps1:19-20 vs CCMClientInfoService.cs:577); dates converted. Missing `LastMajorReportVersion`, `LastMinorReportVersion` (PS :53-54), ComputerName (CCMClientInfoModels.cs:159-170). |
| Get-CCMLastHeartbeat | `CCMClientInfoService.GetLastHeartbeat` | partial | no | `{...0003}` filter matches (Get-CCMLastHeartbeat.ps1:20 vs CCMClientInfoService.cs:543). Same missing properties. |
| Get-CCMLastScheduleTrigger | none | missing | no | No C# reference to `root\CCM\Scheduler` / `CCM_Scheduler_History` (PS:144-160). The 46-entry name map (PS:81-128), ScheduleID, ForceWildcard and the 10 output properties are all unported. |
| Get-CCMLastSoftwareInventory | `CCMClientInfoService.GetLastSoftwareInventory` | partial | no | `{...0002}` filter matches (Get-CCMLastSoftwareInventory.ps1:20 vs CCMClientInfoService.cs:611). Same missing properties. |
| Get-CCMLoggingConfiguration | Logging.GetLoggingConfiguration | partial | no | WMI class matches (Log:51-52, PS:18-19), registry key/value match (Log:60-61, PS:23-25). Registry read ignores credentials and swallows errors, giving LogDirectory "" (A3). Null values become 0/false. No instance gives null vs an object of nulls (PS:64-71). |
| Get-CCMMaintenanceWindow | MaintenanceWindows.GetMaintenanceWindows | wrong | no | Wrong TimeZone for remote targets, no type filter, different DurationDescription (A10). No-window case gives an empty list vs one placeholder object (PS:97-105). Class, UTC conversion and type map match (MW:55-72, MW:243-252). |
| Get-CCMPackage | `CCMPackageService.GetPackages` / `GetPackagesByName` | wrong | no | Class and namespace match (PS :25,64; Svc/CCMPackageService.cs:62-63). Model reads `PKG_Publisher` and `PRG_LastRunTime`, never read by PS and believed not to exist (Mdl/CCMPackage.cs:32,34). Name is `LIKE '%x%'`, PS exact (PS :50; cs:95). No PackageID or ProgramName filter (PS :46-54). PS returns the whole instance (PS :75); C# keeps 7 renamed fields and drops all `ADV_*`, including `ADV_AdvertisementID`. `Version` holds `PKG_SourceVersion` (Mdl:31). Date parser drops UTC offset (Mdl:47-51). |
| Get-CCMPrimaryUser | `CCMClientInfoService.GetPrimaryUser`; `CCMRegistryService.GetPrimaryUser` | partial | no | ClientInfo version: right class (Get-CCMPrimaryUser.ps1:19-20 vs CCMClientInfoService.cs:220-221), first user only; PS returns all (:51) (C12). Registry version: different class, `CCM_UserAffinity.ConsoleUser` plus `Sources`, CCMRegistryService.cs:258-266 (C11). |
| Get-CCMProvisioningMode | `CCMRegistryService.GetProvisioningMode` | wrong | no | PS reads `HKLM\Software\Microsoft\CCM\CcmExec` `ProvisioningMode`, `ProvisioningEnabledTime` (Unix seconds to local), `ProvisioningMaxMinutes` (Get-CCMProvisioningMode.ps1:18-20,45-49). C# reads `CCM_Client.IsInProvisioningMode` / `ProvisioningModeStartTime` (CCMRegistryService.cs:150-158) (C3). `ProvisioningMaxMinutes` missing (CCMRegistryModels.cs:43-59). |
| Get-CCMRegistryProperty | `CCMRegistryService.GetRegistryProperty` | partial | no | One named value only; PS takes many, or all when omitted (Get-CCMRegistryProperty.ps1:11,98-105). REG_EXPAND_SZ read with `GetStringValue` (C9). Unknown hive becomes HKLM (C4). Missing value/key/connection failure all return null; PS errors (:111,:128). Credentials dropped (C6). |
| Get-CCMServiceWindow | MaintenanceWindows.GetServiceWindows | partial | no | Class and properties match (MW:103-113, PS:41-42, 74-76). No SWType parameter; PS defaults to types 1 and 4 (PS:12,38), C# returns all. Empty list vs placeholder (PS:80-85). `Schedules` is flattened with ToString (MW:111); breaks if the property is an array: `needs-client`. |
| Get-CCMSite | `CCMSiteService.GetSite` | wrong | no | PS COM `GetAssignedSite()` (Get-CCMSite.ps1:18-19); C# WMI `CCM_Client.ClientSite` (CCMSiteService.cs:50,57) (C3). |
| Get-CCMSoftwareUpdate | `CCMSoftwareUpdateService.GetSoftwareUpdates` | partial | no | Namespace, class, both filters, all 24 properties and both state maps match (PS :20-72,102-125; Svc/CCMSoftwareUpdateService.cs:52-89,255-304). `ErrorCode` is uint32 (docs) converted with `ToInt32`, which overflows on HRESULTs (cs:72; Mdl/CCMSoftwareUpdateModels.cs:47). Null state: PS maps to 0 ("None"/"NotPresent"), C# "Unknown" (PS :104,109; cs:257,291). |
| Get-CCMSoftwareUpdateGroup | `CCMSoftwareUpdateService.GetSoftwareUpdateGroups` | wrong | no | PS: `CCM_UpdateCIAssignment` in `ActualConfig` plus `CCM_AssignmentCompliance` in `ROOT\ccm\SoftwareUpdates\DeploymentAgent` (PS :23,26,70,85). C#: `CCM_UpdateStore` in `ClientSDK` (cs:120-121). `GroupName`, `Description`, `UpdateCount` (cs:128-130) have no PS counterpart. Every PS output property except ComputerName is missing (PS :82-141), as are AssignmentName and AssignmentID filters (PS :55-60). |
| Get-CCMSoftwareUpdateSettings | `CCMSoftwareUpdateService.GetSoftwareUpdateSettings` | wrong | no | Namespace, class and all 30 PS properties present (PS :18-19,49-78; cs:159-196). C# also reads 9 "legacy" properties PS never reads and believed absent (cs:198-206). A missing one makes the whole call throw. All uint32-style fields use `ToInt32`; string typing of `ExpressVersion`/`SiteSettingsKey` needs-client. Returns first instance only (cs:164; PS :48). |
| Get-CCMTaskSequence | `CCMTaskSequenceService.GetTaskSequences` / `GetTaskSequence` / `GetTaskSequencesByName` | wrong | no | PS: `CCM_TaskSequence` in `root\CCM\Policy\Machine\ActualConfig` (PS :23,58). C#: `CCM_Program WHERE PackageType = 4` in `root\CCM\ClientSDK` (Svc/CCMTaskSequenceService.cs:52-53,107,201). Output is a different schema (no `PKG_*`/`ADV_*`); suspect properties `ScheduledMessageID`, `State`, `RunningState`, `NextRunTime`, `RerunBehavior`, `PackageType` (cs:64-72) needs-client. Name is `LIKE`, PS exact (PS :47; cs:201). No PackageID-only lookup (PS :44; cs:101). |
| Invoke-CCMApplication | `CCMApplicationService.InstallApplication` / `UninstallApplication` | partial | no | No `Repair` (PS :12). ID, Revision, IsMachineTarget, EnforcePreference (uint32), Priority, IsRebootIfNeeded all passed with matching types and defaults (PS Invoke-CCMApplication.ps1:45-49,72-74; cs:206-211,288-293). `isMachineTarget` defaults to true, mandatory in PS (PS :7-8; cs:198,280). Priority and EnforcePreference are not validated (PS :16-20; cs:199). No batch IDs. Success = ReturnValue 0 on both sides. |
| Invoke-CCMBaseline | `CCMBaselineService.InvokeBaseline` | partial | no | Class, method and the 5 candidate arguments match (PS :24-29,45; cs:100-127). Only the first match is evaluated (cs:128), PS runs all (PS :93). Cannot run all baselines or several names (PS :61-69). Returns bool; PS returns name, version, status, last eval time, Invoked (PS :95-122). Failed argument copy is swallowed (cs:121-124). Called on the instance, PS on the class (PS :125; cs:127): needs-client. |
| Invoke-CCMClientAction | ClientActions.InvokeClientAction / InvokeClientActions | partial | no | All 11 GUIDs, namespace, class, method and argument match (see GUID table). Credentials not used for the parameter lookup (A2). Full-inventory delete errors swallowed (A13). Batch call turns every exception into `false` with no reason (Action:96-103); PS warns or errors with the message (PS:136-141). Returns bool / Dictionary, no ComputerName/Action/Invoked object (PS:50-56,146). Enum names differ: `HardwareInventory`, `FullHardwareInventory`, `SoftwareInventory` vs `HardwareInv`, `FullHardwareInv`, `SoftwareInv` (ClientAction.cs:8-10, PS:6). |
| Invoke-CCMCommand | none (RemoteCOMHelper is a COM-only substitute) | missing | no | No arbitrary script block, ArgumentList, FunctionsToLoad, Timeout or PSSession (PS:5-24). See RemoteCOMHelper section and A1. |
| Invoke-CCMPackage | `CCMPackageService.InvokePackage` | wrong | no | Different mechanism: PS finds the advertisement's `ScheduledMessageID` and calls `sms_client.TriggerSchedule` (PS :124-134); C# calls `CCM_ProgramsManager.ExecuteProgram` (cs:137-143). No `-Force` rerun (PS :28-33,101-123). No PackageName filter, no "all"; both packageId and programName are required (PS :4-12; cs:133). |
| Invoke-CCMResetPolicy | ClientActions.ResetPolicy | partial | no | uFlags match: Purge=1, ForceFull=0 (Action:179-182, PS:20-27). Any unknown type silently purges (A12). A2 applies (Action:188). Returns bool, not ComputerName/PolicyReset. |
| Invoke-CCMSoftwareUpdate | `CCMSoftwareUpdateService.InvokeSoftwareUpdate` | wrong | no | PS: `CCM_SoftwareUpdatesManager.InstallUpdates(CCMUpdates = CCM_SoftwareUpdate[])` (PS :20-24,75-78). C#: `CCM_SoftwareUpdate.Install`, which does not exist per docs (cs:242-243). Key is UpdateID, PS uses ArticleID[] (PS :6,51; cs:238). No "install all missing" (PS :54). No `ComplianceState = 0` filter (PS :51; cs:238). Known error 0x8033801a is success in PS (PS :111-116), not handled in C#. |
| Invoke-CCMTaskSequence | `CCMTaskSequenceService.InvokeTaskSequence` | wrong | no | PS triggers the schedule (PS :118-128). C# calls instance method `CCM_Program.Execute`, which does not exist per docs (cs:160-166). No `-Force` (PS :25-30,95-117), no name filter, no "all". Not found returns false with no reason (cs:175; PS warns :136). |
| Invoke-CCMTriggerSchedule | ClientActions.TriggerSchedule | partial | no | Same WMI call. A2 applies (Action:139). C# rejects non-GUID IDs (Action:130); PS accepts any string (PS:6). One ID per call; PS takes an array. Returns bool, not ComputerName/Invoked. |
| Invoke-CIMPowerShell | none | missing | no | Named pipe runner (PS:33-83) has no equivalent. |
| New-LoopAction | none | missing | no | Pure PowerShell control flow; probably needs no Core equivalent, only a cmdlet if parity is wanted. |
| Remove-CCMCacheContent | Cache.RemoveCacheContent | wrong | no | WMI delete instead of COM, first match only, no Force, no Clear, no ContentID array (A4). |
| Repair-CCMCacheLocation | Cache.RepairCacheLocation | wrong | no | Local directory creation for remote targets, case-sensitive repair, unverified set (A6, A5). |
| Set-CCMCacheLocation | Cache.SetCacheLocation | wrong | no | WMI Put vs COM, no `ccmcache` normalisation, no trailing-backslash check, no verification (A5). |
| Set-CCMCacheSize | Cache.SetCacheSize | partial | no | WMI Put on `CacheConfig.Size` (Cache:179-181) vs COM `TotalSize` (PS:25). No 1-99999 range check (PS:5). Reports true without re-reading (A11). Whether the Put takes effect without a CcmExec restart is `needs-client`. |
| Set-CCMClientAlwaysOnInternet | `CCMSiteService.SetClientAlwaysOnInternet`; `CCMClientInfoService.SetClientAlwaysOnInternet` | partial | no | Key, value, DWORD 1/0 match (Set-CCMClientAlwaysOnInternet.ps1:28-35 vs CCMSiteService.cs:345-353, CCMClientInfoService.cs:510-518). Credentials dropped (C6). Failure returns false, reason lost (RegistryHelper.cs:342-345). |
| Set-CCMDNSSuffix | `CCMSiteService.SetDNSSuffix` | wrong | no | PS COM `SetDNSSuffix("x")` (Set-CCMDNSSuffix.ps1:19); C# writes `CCM_Client.DNSSuffix` and `Put()` (CCMSiteService.cs:255-260) (C3). No ShouldProcess (PS :41). |
| Set-CCMLoggingConfiguration | Logging.SetLoggingConfiguration | wrong | no | Failures reported as success, wrong level meanings documented, different registry type (A8). No restart warning (PS:79). |
| Set-CCMManagementPoint | `CCMSiteService.SetManagementPoint` | wrong | no | COM method and args match (`SetCurrentManagementPoint(fqdn, 1)`): Set-CCMManagementPoint.ps1:20 vs CCMSiteService.cs:156. Same return defect as SetSite (C2). No ShouldProcess (PS :44). |
| Set-CCMProvisioningMode | `CCMRegistryService.SetProvisioningMode` | partial | no | `SMS_Client.SetClientProvisioningMode(bEnable)` matches: Set-CCMProvisioningMode.ps1:32-37 vs CCMRegistryService.cs:189-194. "Result object exists" = success on both sides (PS :85), so neither checks ReturnValue. Missing `-ProvisioningMaxMinutes` (>= 60, DWORD): PS :8-9,39-46,90-96. No ShouldProcess (PS :67). |
| Set-CCMRegistryProperty | `CCMRegistryService.SetRegistryProperty` | wrong | no | Only String and DWORD work; the other four types are written as REG_SZ (C4). No `-Force` guard (C10). Credentials dropped (C6). No ShouldProcess (PS :102). |
| Set-CCMSite | `CCMSiteService.SetSite` | wrong | no | COM method and args match (`SetAssignedSite(code, 0)`): Set-CCMSite.ps1:19 vs CCMSiteService.cs:89. Return value misreports success; errors swallowed (C2). No ShouldProcess/WhatIf (PS :42). |
| Test-CCMIsClientAlwaysOnInternet | `CCMSiteService.TestIsClientAlwaysOnInternet`; `CCMClientInfoService.IsClientAlwaysOnInternet` | partial | no | Same COM method locally (Test-CCMIsClientAlwaysOnInternet.ps1:18-19 vs CCMSiteService.cs:316, CCMClientInfoService.cs:668). Remote always false via Site (C1); via ClientInfo uses `CCM_Client.AlwaysInternet` (:678-681) (C7). |
| Test-CCMIsClientOnInternet | `CCMSiteService.TestIsClientOnInternet`; `CCMClientInfoService.IsClientOnInternet` | partial | no | Same COM method locally (Test-CCMIsClientOnInternet.ps1:18-19 vs CCMSiteService.cs:290, CCMClientInfoService.cs:637). Remote always false via Site (C1); via ClientInfo uses unverified `CCM_ClientUtilities` (:647-652) (C7). Failure = false; PS errors (:54). |
| Test-CCMIsWindowAvailableNow | MaintenanceWindows.TestIsWindowAvailableNow | wrong | no | Never calls `IsWindowAvailableNow` (A3b). |
| Test-CCMStaleLog | Logging.TestStaleLogs | wrong | no | Reads the caller's disk, different question and output (A9). Missing LogFileName, DaysStale, MinutesStale, DisableCCMSetupFallback (PS:5-14) and ccmsetup fallback (PS:114-131). |
| Write-CCMLogEntry | Logging.WriteLogEntry | wrong | no | Not CMTrace format, wrong machine for remote (A7). Missing Folder, Bias, MaxLogFileSize, LogsToKeep, context, thread, rollover (PS:12-19, 25-67). |

## Defects

### Client info, site and registry

C# files are in `src/PSCCMClient.Core/Services/` and its `Infrastructure/` folder.

"Confirmed" = follows from the code alone. `needs-client` = depends on the ConfigMgr WMI/COM schema.

**C1. Remote COM calls never return a result.** Confirmed.
RemoteCOMHelper.cs:208-243: `ReadRemoteFileViaWMI` returns `""` on every path (:237 is hard-coded), so `ParseResult` returns null (:276-277). For any remote target: `GetDNSSuffix` = "", `TestIsClientOnInternet` and `TestIsClientAlwaysOnInternet` = false, `SetSite` and `SetManagementPoint` = false even when the remote process did make the change.
PS returns the real value through a named pipe or PSSession (Invoke-CCMCommand.ps1:121-143).

**C2. `SetSite` and `SetManagementPoint` report failure on success, and hide real failures.**
CCMSiteService.cs:89,156 convert the COM return value with `Convert.ToBoolean(result ?? false)` (CCMServiceBase.cs:145-146), so null or 0 gives false. PS ignores the return value and treats "did not throw" as success (Set-CCMSite.ps1:46-47; Set-CCMManagementPoint.ps1:48,54).
Confirmed: exceptions are swallowed at CCMServiceBase.cs:153-156, so the catches at CCMSiteService.cs:91,158 are dead and false covers both outcomes. `needs-client`: that both methods return nothing (expected), which makes the result false on every call.

**C3. Five public methods use a different WMI source from PS.** The source mismatch is confirmed; the runtime outcome is `needs-client`. I believe the properties marked * do not exist. System.Management throws when reading or setting an absent property, so those would surface as InvalidOperationException.
- `SetDNSSuffix`: `CCM_Client.DNSSuffix`* and `Put()` (CCMSiteService.cs:255-260). PS: COM `SetDNSSuffix` (Set-CCMDNSSuffix.ps1:19).
- `GetSite`: `CCM_Client.ClientSite`* (CCMSiteService.cs:50,57). PS: COM `GetAssignedSite` (Get-CCMSite.ps1:19).
- `GetProvisioningMode`: `CCM_Client.IsInProvisioningMode`*, `ProvisioningModeStartTime`* (CCMRegistryService.cs:150-158). PS: registry, epoch seconds (Get-CCMProvisioningMode.ps1:18-20,45).
- `GetCurrentManagementPoint`: `CCM_Authority WHERE CurrentManagementPoint = TRUE` (CCMSiteService.cs:115). PS shows it is a value on `SMS_Authority`, not a flag (Get-CCMCurrentManagementPoint.ps1:20,50). Expected result is null, because query errors are swallowed (C5). A match would return the authority `Name`, not the MP.
- `GetCurrentSoftwareUpdatePoint`: `CCM_SoftwareUpdatesClientConfig.WSUSLocationServer`*, `WSUSLocationServerPort`*, `UseSSL`* (CCMSiteService.cs:181-191). PS: `CCM_UpdateSource.ContentLocation` (Get-CCMCurrentSoftwareUpdatePoint.ps1:19-20). The class itself is real (PS uses it in Get-CCMSoftwareUpdateSettings.ps1:19).

**C4. Registry writes can land with the wrong type or in the wrong hive, and return true.** Confirmed.
- Type: CCMRegistryService.cs:119-124 sends every type except DWORD to `SetStringValue`. QWORD, Binary, MultiString and ExpandedString are written as REG_SZ; arrays become the literal text `System.String[]` / `System.Byte[]`. PS has a method per type (Set-CCMRegistryProperty.ps1:45-52,67-83).
- Hive: RegistryHelper.cs:43 maps any unrecognised hive, including `HKEY_DYN_DATA` or a typo, to HKLM. PS rejects unknown names with ValidateSet and maps DYN_DATA itself (Set-CCMRegistryProperty.ps1:6,39).

**C5. WMI query failures look like "no data".** Confirmed.
WMIHelper.cs:150-155 catches everything and returns null, so access denied, host down, bad namespace and invalid WQL are indistinguishable from an empty result. The `catch { throw CreateException }` blocks around these queries cannot see a query failure (e.g. CCMClientInfoService.cs:157,225,269,553,587,621). PS reports CIM errors, and warns separately when nothing is found (Get-CCMClientVersion.ps1:53-60).
RegistryHelper.cs:103,138,173,208,243,278,311,342 has the same pattern.

**C6. Credentials are ignored for all registry access.** Confirmed.
RegistryHelper has no credential parameters (RegistryHelper.cs:55,295,326); calls at :63,67 and the rest run as the current process identity. Affects `GetRegistryProperty`, `SetRegistryProperty`, `SetClientAlwaysOnInternet` (both), `GetClientDirectory`, and `LogDirectory` in client info, on a service built with credentials. The failure is then hidden by C5. PS uses the supplied session for registry calls (Get-CCMRegistryProperty.ps1:96,119; Set-CCMRegistryProperty.ps1:119,184).

**C7. Remote fallbacks in `CCMClientInfoService` use schema PS never reads.** Mismatch confirmed, outcome `needs-client`.
`ClientSite` (:302-305), `DNSSuffix` (:385-388), `CCM_ClientUtilities.DetermineIfClientIsOnInternet` in `root\CCM` (:647-652), `CCM_Client.AlwaysInternet` (:678-681). If absent, bare catches return "" or false with no error, so remote client info looks valid but is wrong. PS uses the COM object remotely too (Get-CCMSite.ps1:46, Test-CCMIsClientOnInternet.ps1:48).

**C8. `ClientGUIDChangeDate` is lost.**
CCMClientInfoService.cs:406 uses `as DateTime?`. System.Management returns strings for datetime properties, so this is always null (confirmed). `CCMRegistryService.GetGuid` (:227) parses DMTF only and returns null on a parse error (WMIHelper.cs:122-125); I expect `ClientIDChangeDate` to be a plain string, which would make this null too (`needs-client`). PS returns the raw value (Get-CCMGUID.ps1:51).

**C9. REG_EXPAND_SZ is read with the wrong method.** Confirmed.
RegistryHelper.cs:95 calls `GetStringValue`; PS calls `GetExpandedStringValue` (Get-CCMRegistryProperty.ps1:40). The caller gets null or an unexpanded string; which one is `needs-client` (any Windows machine settles it).

**C10. No guard against creating a new registry value.** Confirmed.
CCMRegistryService.cs:115-124 always writes. PS writes a non-existent value only with `-Force`, otherwise warns and returns false (Set-CCMRegistryProperty.ps1:117-129). A mistyped name creates a stray value.

**C11. Duplicate methods on `CCMRegistryService` disagree with the correct ones on `CCMClientInfoService`.** Mismatch confirmed, outcome `needs-client`.
- `GetPrimaryUser`: `root\CCM\CIModels` `CCM_UserAffinity.ConsoleUser`/`Sources` (:257-266). PS: `CCM_PrimaryUser.User` (Get-CCMPrimaryUser.ps1:20).
- `GetExecStartupTime`: `root\CCM` `CCM_Service.ProcessStartTime`/`Status` (:295-304). PS: Win32_Service and Win32_Process (Get-CCMExecStartupTime.ps1:18,49). An unparsed date is reported as `DateTime.MinValue` (:303).

**C12. `GetPrimaryUser` returns one user.** Confirmed.
CCMClientInfoService.cs:221-223 takes the first row. PS returns every user (Get-CCMPrimaryUser.ps1:51).

#### Cross-cutting parity gaps

- PS accepts arrays of ComputerName, CimSession or PSSession plus ConnectionPreference, and reuses open sessions (Get-CCMConnection.ps1:21-80). C# takes one computer name with optional username/password over DCOM (`ManagementScope`, WMIHelper.cs:62-73); no WinRM path.
- `localhost` counts as local (WMIHelper.cs:83) but `ActualComputerName` only resolves "." (CCMServiceBase.cs:42), so ComputerName is reported as "localhost". GetSiteCode/GetDNSSuffix in ClientInfo use a separate check that omits `localhost` (CCMClientInfoService.cs:282,365) and so skip COM.
- Credentials with a local target are applied to a local WMI connection (WMIHelper.cs:66-69). WMI normally rejects that, and C5 would hide it. `needs-client` (any Windows machine).

#### PowerShell issues seen (do not port)

- Set-CCMProvisioningMode.ps1:78-79: remote script block declares `$StatuSetProvisioningModeSplats` but splats `$SetProvisioningModeSplat`, so the remote `-Status` call has no arguments. The C# version does not have this bug.
- Set-CCMSite.ps1:44-53: the remote branch never sets or emits `SiteSet`, and the catch (:55-58) sets it but does not emit it.

### Applications, packages, updates, baselines

`cs:` is the matching service in `src/PSCCMClient.Core/Services/`, `Mdl` is `Models/`, `PS` is the function in `Source/Public/`.

- **S1** **InvokeSoftwareUpdate can never install anything.** [docs]
   - PS: `InstallUpdates` on `CCM_SoftwareUpdatesManager` with an array of update instances (Invoke-CCMSoftwareUpdate.ps1:20-24,75-78).
   - C#: `GetMethodParameters("Install")` on a `CCM_SoftwareUpdate` instance (CCMSoftwareUpdateService.cs:242-243). SDK reference says that class defines no methods, so a found update throws and an unknown ID returns false.
- **S2** **InvokeTaskSequence can never start a task sequence.** [docs]
   - PS: `TriggerSchedule` with the matching `ScheduledMessageID` (Invoke-CCMTaskSequence.ps1:118-128).
   - C#: `Execute` on a `CCM_Program` instance (CCMTaskSequenceService.cs:165-166). SDK reference says that class defines no methods.
- **S3** **All task sequence queries hit the wrong class and namespace.** [confirmed difference; runtime result needs-client]
   - PS: `CCM_TaskSequence` in `ActualConfig` (Get-CCMTaskSequence.ps1:23,58).
   - C#: `CCM_Program WHERE PackageType = 4` in `ClientSDK` (CCMTaskSequenceService.cs:53,107,161,201). `PackageType` is believed not to exist on `CCM_Program`, so expect an invalid query or no rows.
- **S4** **GetSoftwareUpdateGroups returns something else entirely.** [confirmed difference; class existence needs-client]
   - PS: deployed update assignments plus compliance (Get-CCMSoftwareUpdateGroup.ps1:70,85).
   - C#: `CCM_UpdateStore` in `ClientSDK` (CCMSoftwareUpdateService.cs:121), believed not to exist, so expect a throw.
- **S5** **GetPackages and GetPackagesByName probably throw as soon as one package exists.** [needs-client for schema]
   - PS never names `PKG_Publisher` or `PRG_LastRunTime`; it returns the raw instance (Get-CCMPackage.ps1:75).
   - C# reads both (Mdl/CCMPackage.cs:32,34). The `ManagementObject` indexer throws for an absent property, `?.` does not help. The publisher field is believed to be `PKG_Manufacturer`.
- **S6** **GetSoftwareUpdateSettings probably always throws.** [needs-client for schema]
   - PS reads 30 properties (Get-CCMSoftwareUpdateSettings.ps1:49-78).
   - C# reads 9 more in the same initializer: `WSUSLocationServer`, `WSUSLocationServerPort`, `WSUSStatusServer`, `WSUSStatusServerPort`, `GroupPolicyRefreshDelay`, `ScanSuppression`, `ComplianceEvaluationSchedule`, `ScheduledInstallationDay`, `ScheduledInstallationTime` (CCMSoftwareUpdateService.cs:198-206).
- **S7** **InvokePackage uses a different mechanism and has no Force.** [confirmed]
   - PS: reruns the advertisement schedule, optionally setting `RerunAlways` first (Invoke-CCMPackage.ps1:28-33,101-134).
   - C#: `ExecuteProgram(PackageID, ProgramID)` (CCMPackageService.cs:138-143). The method and parameter names are valid per docs, but behaviour for required or already-run programs: needs-client.
- **S8** **No C# workaround for 2 and 7: TriggerSchedule rejects these schedule IDs.** [confirmed]
   - PS passes any string (Invoke-CCMTriggerSchedule.ps1:47-49).
   - C# requires `Guid.TryParse` (CCMClientActionService.cs:130-133). An advertisement-style ID such as `ABC20001-ABC00001-6F6BCC28` fails that check (tested; ID format from general knowledge).
- **S9** **One failed update makes GetSoftwareUpdates throw for the whole machine.** [confirmed conversion; uint32 per docs]
   - PS passes `ErrorCode` through (Get-CCMSoftwareUpdate.ps1:108).
   - C# uses `Convert.ToInt32` (CCMSoftwareUpdateService.cs:72). A uint32 HRESULT such as 0x87D00664 gives `OverflowException` (tested), so the method fails exactly when an update has failed.
- **S10** **InvokeBaseline evaluates only the first match.** [confirmed]
    - PS evaluates every returned instance, and all baselines if no name is given (Invoke-CCMBaseline.ps1:67-69,93).
    - C# returns inside the loop (CCMBaselineService.cs:128), so other baselines or versions with the same display name are skipped while it reports success.
- **S11** **GetApplicationsByName treats the name as a regex.** [confirmed]
    - PS exact match (Get-CCMApplication.ps1:85).
    - C# `Regex.IsMatch` (CCMApplicationService.cs:142): `Notepad++` throws (tested), and `Visio` also matches "Microsoft Visio Viewer" (tested). Risky if results are piped to install or uninstall.
- **S12** **Package and task sequence names are substring matches.** [confirmed] PS exact (Get-CCMPackage.ps1:50, Get-CCMTaskSequence.ps1:47); C# `LIKE '%x%'` (CCMPackageService.cs:95, CCMTaskSequenceService.cs:201).
- **S13** **Array properties on applications are lost.** [confirmed .NET behaviour; array types needs-client] PS returns the real values (Get-CCMApplication.ps1:130). C# `ToString()` turns a string array into `System.String[]` (CCMApplicationService.cs:81,97,105), so callers cannot tell whether Install, Uninstall or Repair is allowed.
- **S14** **Failing HRESULT return codes throw instead of returning false.** [confirmed conversion] PS compares `ReturnValue` with 0 (Invoke-CCMApplication.ps1:92-95). C# `Convert.ToInt32` overflows on uint32 values above 0x7FFFFFFF (WMIHelper.cs:239, CCMBaselineService.cs:128).
- **S15** **InvokeBaseline hides missing arguments.** [confirmed] Any failure copying an argument is swallowed as "property doesn't exist" (CCMBaselineService.cs:121-124), including a type mismatch, and the method is still invoked.
- **S16** **CCMPackage date parsing ignores the UTC offset.** [confirmed] `ParseDateTime` uses only the first 14 characters (Mdl/CCMPackage.cs:47-51); every other service uses `ConvertWmiDateTime`. Moot while defect 5 stands.
- **S17** **Two exception messages print literal placeholders.** [confirmed] Missing `$` at CCMTaskSequenceService.cs:132 and :226.

#### PowerShell bugs: do not port

- Multiple `-PackageID` values join with `OR PRG_ProgramName =`, so the second and later IDs are compared with the wrong column: Invoke-CCMPackage.ps1:72, Get-CCMTaskSequence.ps1:44, Invoke-CCMTaskSequence.ps1:69. Get-CCMPackage.ps1:47 is correct.
- Get-CCMSoftwareUpdateGroup.ps1:104 reads `$xml_Reserved1` before it is assigned at :122, so `UserUIExperience` is empty for the first group and carries the previous group's value after that.
- Invoke-CCMApplication.ps1:73-74 casts the whole `Revision` and `IsMachineTarget` arrays rather than the matching element, so multi-ID calls send wrong values (a multi-element bool array is always true; tested).
- Invoke-CCMSoftwareUpdate.ps1:111-117 silently drops any CimException other than the known one; only `Invoked = $false` shows it.
- Invoke-CCMBaseline.ps1:129 passes `Arguments` to `Invoke-CCMCommand`, which only has `-ArgumentList` (Invoke-CCMCommand.ps1:10). Over a PSSession the call fails binding, the catch at :150 hides it, and `Invoked` is always false.

### Actions, cache, logs and windows

`Action`, `Cache`, `MW` and `Log` are the ClientAction, Cache, MaintenanceWindow and Logging services. `RCOM`, `WMI`, `Reg` and `Base` are RemoteCOMHelper, WMIHelper, RegistryHelper and CCMServiceBase. `PS` is the function in `Source/Public/`. `[ran]` means checked by running the PowerShell code.

Ordered most severe first. C# defects only; PowerShell bugs are listed separately below.

**A1. Remote COM calls never return a result.** `ReadRemoteFileViaWMI` launches a remote `Get-Content`, discards its output, and always returns `""` (RCOM:234-237). `InvokeMethod` therefore always returns null for a remote computer (RCOM:46-48, 276-277). PS returns the real object over a pipe (Invoke-CCMCommand:125-138). The remote command itself does run, so `SetSite` (CCMSiteService.cs:89) and `SetManagementPoint` (:156) can change the machine and still return `false`; remote DNS suffix and internet-state reads go down the same path (:221,290,316).

**A2. Client actions ignore supplied credentials.** `InvokeClientAction`, `TriggerSchedule` and `ResetPolicy` call `WMIHelper.GetClassMethodParameters(ns, class, method)` without the username/password (Action:63,139,188), although the helper accepts them (WMI:214). That connects as the calling process identity before the credentialed call. With alternate credentials against a remote machine the call fails unless the current user also has access. PS uses the supplied session throughout.

**A3a. `GetCurrentWindowAvailableTime` cannot return a correct answer.** PS passes `ServiceWindowType` and `FallbackToAllProgramsWindow` and reads `WindowAvailableTime` (PS:126-129). C# sets neither argument (MW:147-148) and reads `AvailableTime` and `WindowType` (MW:155-156), names PS does not use. Reading a missing WMI property throws, and MW:164 rethrows it as InvalidOperationException. If no `CCM_ServiceWindowManager` instance is enumerated it returns null instead (MW:143,167); PS calls the class method and needs no instance. Which of the two happens is `needs-client`. The fallback logic (PS:81-125) is absent, and the model says minutes (CCMMaintenanceWindowModels.cs:87) where PS treats the value as seconds (PS:129).

**A3b. `TestIsWindowAvailableNow` can say yes when no maintenance window is open.** C# returns true if the current time is inside any window of any type (MW:187-199), including type 6, "Corresponds to non-working hours". PS asks the client, via `CCM_ServiceWindowManager.IsWindowAvailableNow` with MaxRuntime, fallback and type (PS:40-47,139-141), defaulting to the software update window. MaxRuntime is not considered in C# at all. Callers gating installs or reboots on this would act at the wrong time.

**A3. Registry helper ignores credentials and hides failures.** No `RegistryHelper` method accepts credentials (Reg:55,119,326), so logging reads and writes always use the process identity. All of them catch everything and return null or false (for example Reg:138-143, 342-345). With alternate credentials `LogDirectory` comes back as "", which makes `WriteLogEntry` return false and `TestStaleLogs` return an empty dictionary, with no error.

**A4. `RemoveCacheContent` uses the wrong mechanism.** PS uses COM `DeleteCacheElement`, or `DeleteCacheElementEx(id, 1)` with -Force, on every matching element (PS:60-90). C# deletes the `CacheInfoEx` WMI instance and returns after the first match (Cache:212-217), so other versions of the same content stay. The delete does not go through the client's cache API; whether it leaves files on disk is `needs-client`. `contentId` is also concatenated into WQL unescaped (Cache:212), so a crafted value can change which item is deleted.

**A5. `SetCacheLocation` skips the `ccmcache` handling.** PS rejects a trailing backslash, compares against `<path>\ccmcache`, passes the parent to COM, then re-reads to confirm (PS:5,20-33,64-94). C# writes the raw string to `CacheConfig.Location` and returns true (Cache:142-144). `D:\Cache` gives `D:\Cache\ccmcache` in PS and `D:\Cache` in C#. How the client treats that value is `needs-client`.

**A6. `RepairCacheLocation` creates a folder on the wrong machine.** After repair it runs `Directory.Exists` / `CreateDirectory` on the remote machine's path, but locally (Cache:267-269). Calling it for a remote computer creates, for example, `C:\Windows\ccmcache` on the admin's machine. PS creates no directory. The repair is also case-sensitive (Cache:251-255) where PS `-replace` is not (PS:39): `C:\Windows\CCMCache\ccmcache` becomes `C:\Windows\ccmcache` in PS and is left broken in C#, which returns true [ran: both regexes].

**A7. `WriteLogEntry` writes an invented format, on the wrong machine.** PS writes `<![LOG[msg]LOG]!><time="..." date="..." component="..." context="..." type="n" thread="n" file="">` (PS:101). C# writes `MM-dd-yyyy HH:mm:ss.fff [INFO] Component: msg` (Log:173-182). ConvertFrom-CCMLogFile returns zero entries for a file holding such a line [ran]. The directory comes from the target computer but the write is local (Log:172,185-187), so a remote target logs to, and creates a directory on, the caller's machine.

**A8. `SetLoggingConfiguration` reports success on failure, and its documented levels are wrong.** The bool from `SetDWORDValue` is discarded and `anyChanges` is set regardless (Log:117-133). Docs say 0=Off, 1=Error, 2=Warning, 3=Info, 4=Verbose (Log:92,104); the PS mapping is None=2, Default=1, Verbose=0 (PS:37-47), so a caller asking for "Off" gets verbose. Values are not validated. C# writes REG_DWORD, PS writes REG_SZ (PS:26). Which type the client expects is `needs-client`; do not change C# to match PS without checking.

**A9. `TestStaleLogs` inspects the caller's disk.** It uses `Directory.GetFiles` and `File.GetLastWriteTime` on the target's log path, locally (Log:228-236). PS queries `CIM_DataFile` on the target (PS:77-94). A remote check either returns an empty dictionary or describes the caller's own logs.

**A10. `GetMaintenanceWindows` returns wrong or different data.** (a) The time zone query uses a bare `root\cimv2` (MW:213) rather than `GetNamespacePath`, so a remote target reports the caller's time zone; on error it also falls back to the local zone silently (MW:219-222). PS queries the target (PS:67-75). (b) PS returns types 1 and 4 by default (PS:12,37); C# returns all types with no way to filter (MW:56). (c) DurationDescription for 14400 s is `4 Hours` in PS [ran] and `04:00:00` in C# (MW:227-237).

**A11. Cache setters return true without checking.** PS re-reads and compares after setting (Set-CCMCacheSize:71-84, Set-CCMCacheLocation:78-93). C# returns true straight after `Put()` (Cache:142-144,179-181).

**A12. An unrecognised reset type purges policy.** `_ => 1` (Action:183) maps any typo to Purge, the more destructive option. PS rejects it with ValidateSet (PS:5).

**A13. Full hardware inventory can silently become a delta.** C# swallows any error while deleting the inventory history, triggers anyway and returns true (Action:228-245). In the local PS path a failed history query stops the action and warns (PS:99,139-141).

#### PowerShell bugs found on the way

These matter because porting PS literally would copy them.

1. `Remove-CCMCacheContent -Clear` deletes nothing: the outer loop is over `$ContentID`, which is empty (PS:63) [ran with a mock COM object].
2. `Set-CCMLoggingConfiguration -LogLevel` never maps the name to a number: the switch at PS:32 lacks `-regex`, so `'^LogLevel$'` never matches and the text `Verbose` is written to the registry [ran with a mock]. It also ignores the result of Set-CCMRegistryProperty (PS:76-80).
3. `Test-CCMIsWindowAvailableNow` fails for remote computers: it calls `Get-StringFromTimespan` (PS:151), which is not in FunctionsToLoad (PS:63).
4. `Test-CCMStaleLog`: `.Where()` never returns null (PS:95-100), so a missing log does not reach the ccmsetup fallback; the null LastModified throws on conversion instead [ran, pattern only]. PS:116 also tests `$MEMCMClientInstallLogInfo`, which is never assigned.
5. `CMLogEntry.ToString()` writes two offsets, e.g. `10:11:12.123+00+300` (CMLogEntry.ps1:84-85) [ran]. This affects ConvertTo-CCMLogFile.
6. Get-CCMCurrentWindowAvailableTime (PS:87,109) and Test-CCMIsWindowAvailableNow (PS:100,122) switch on the whole `$MWType` array, not the current `$MW`. With two or more types the fallback value is an array, which converts to true.
7. `Write-CCMLogEntry` rollover: `Sort-Object -InputObject` does not sort (PS:38) [ran], so `_1` is copied over `_2` before `_2` moves on, losing history.
8. `New-LoopAction -Iterations` sleeps before the first run, because `$FirstRunDone` is never initialised for ForLoop (PS:59) [ran].
9. `ConvertFrom-CCMSchedule`: a simple schedule (`00012000`) after a normal one reuses the previous StartTime and MinuteDuration, which are not reset per iteration (PS:67-71,119-121). By reading only.
10. `Get-CCMLastScheduleTrigger` makes ConnectionPreference mandatory in both ComputerName sets (PS:72-75), unlike every other function.

#### needs-client

- Whether `sms_client.TriggerSchedule` / `ResetPolicy` return a non-null out-parameter object through System.Management. C# success depends on it (WMI:248-251).
- Whether WMI Put on `CacheConfig` takes effect live, and whether deleting `CacheInfoEx` removes files.
- Registry types of LogLevel, LogMaxSize and LogMaxHistory under `CCM\Logging\@Global`.
- `CacheInfoEx.ContentSize` unit, and whether `CCM_ServiceWindow.Schedules` is a string or an array.
- Out-parameters and instance enumeration of `CCM_ServiceWindowManager`.
- `IsWindowAvailableNow` result when no windows exist. C# returns false.
- Credentials supplied for the local computer: WMI may reject explicit credentials on local connections, and C# does not special-case it (WMI:62-73).
- Whether the bias sign Write-CCMLogEntry writes (`-300` for UTC-5) matches what the client writes.

### Other PowerShell issues

- `ConvertFrom-CCMSchedule` rejects recurrence type 6 (issue #57, proposed fix in PR #60).
