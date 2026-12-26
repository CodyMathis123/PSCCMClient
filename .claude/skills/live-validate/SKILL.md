---
name: live-validate
description: Check PSCCMClient against a real ConfigMgr client on Windows. Use when the user provides a Windows machine with the ConfigMgr client, or asks to confirm parity on real hardware.
---

# Validate against a real client

Needs an elevated PowerShell 7 session on Windows with the ConfigMgr client, and the .NET 8 SDK.

1. Confirm the target: `Get-Service CcmExec` and `$env:COMPUTERNAME`. Ask whether the machine is disposable.
2. Run `pwsh scripts/validate.ps1` with no live variables set. It must pass first.
3. Read-only reference: `./scripts/Export-ClientSnapshot.ps1` writes the PowerShell results to `Output/snapshot`.
4. Read-only C# tests: `$env:PSCCM_LIVE_TESTS = '1'; dotnet test`.
5. Compare the C# results with the snapshot property by property. The tests mostly check that a call does not
   throw, so a pass alone is not parity. Treat an empty value on one side only as a failure.
6. Settle the `needs-client` items in `dev/PARITY.md`. To check schema directly:
   `Get-CimClass -Namespace root/ccm -ClassName CCM_Client | Select-Object -Expand CimClassProperties`.
7. Mutating tests only on a disposable client and after an explicit yes for that machine:
   `$env:PSCCM_LIVE_MUTATING = '1'`. They purge policy, trigger inventory, and change internet-client settings.
8. Record results in `dev/PARITY.md`: set `Live` to the date and client version. Do not record host, user or site names.
