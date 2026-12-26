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
3. Compare `src/PSCCMClient.Core` with that contract. If two services expose the same operation, keep the one
   that matches PowerShell and make the other delegate to it.
4. Change the service, its interface and the model together. Reuse `CCMServiceBase` and the helpers in
   `Services/Infrastructure`. If a helper is the cause, fix the helper and check its other callers.
5. Split pure logic (parsing, mapping, WQL building) from the WMI call so it can be tested offline. Add offline
   tests for it, taking expected values from the PowerShell function by running it, not from the C# output.
   Add a `[LiveFact]` for the WMI part, or `[LiveMutatingFact]` if it changes the client.
6. Run `pwsh scripts/validate.ps1`.
7. Update the parity row: status, gaps, and `live` only if it was checked on a real client. Remove fixed defects.

If the PowerShell itself looks wrong, do not copy the bug and do not silently change it: record it under
"PowerShell issues" in `dev/PARITY.md` and tell the user.
