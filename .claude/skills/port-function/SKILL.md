---
name: port-function
description: Port a PSCCMClient PowerShell function to the C# library, or fix a C# method that differs from the PowerShell behaviour. Use for any work on a row in dev/PARITY.md.
---

# Port or fix one function

1. Read `Source/Public/<Function>.ps1`, any `Source/Private` helper it calls, `docs/<Function>.md`, and its row
   and defects in `dev/PARITY.md`.
2. Write down the contract before opening the C#: data source (WMI namespace/class/filter, registry
   hive/key/value, or COM method), parameters, output properties with types, what counts as success, what
   happens on no data and on failure, and how the remote path differs.
3. Compare `src/PSCCMClient.Core` with that contract.
4. Change the service and its model. Services only use `ICCMConnection`. If something in `Connection/` is the cause,
   fix it there.
5. Add a test to `ServiceTests.cs` with `FakeConnection`: the exact calls, taken from the PowerShell and not from the C#
   output, and how the answers are read, including no data and failure. Add the call to `LiveTests.cs`, as
   `[LiveMutatingFact]` if it changes the client.
6. Run `pwsh scripts/validate.ps1`.
7. Update the parity row: status, gaps, and `live` only if it was checked on a real client. Remove fixed defects.

If the PowerShell itself looks wrong, do not copy the bug and do not silently change it: record it under
"PowerShell issues" in `dev/PARITY.md` and tell the user.
