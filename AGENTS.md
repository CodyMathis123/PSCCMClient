# PSCCMClient

Tools for managing the ConfigMgr (SCCM/MECM) **client** on local and remote Windows machines.

The project is moving from a script module to a compiled one, in three layers:

| Layer | Path | State |
|---|---|---|
| Script module, v0.3.2 | `Source/` | Shipping. The reference for what works against a ConfigMgr client. |
| C# library | `src/PSCCMClient.Core` | Covers most functions, tested offline only. See `dev/PARITY.md`. |
| C# binary PowerShell module that consumes the library | does not exist yet | The goal. |

The library holds all ConfigMgr logic. Cmdlets, once they exist, only bind parameters, handle the
pipeline and `ShouldProcess`, and write objects and errors. They keep the script module's function
names, aliases, parameter names and output property names, so existing scripts keep working.

## Design freedom

The current design, in PowerShell and C#, is not fixed. Improve it where that helps maintainability, security,
quality or usability: merge duplicate services, reshape models and interfaces, replace weak mechanisms. The C#
library is unreleased, so breaking its API is fine. Two things still hold:

- **ConfigMgr facts come from the PowerShell** (namespaces, classes, methods, registry paths) or a real client.
- **Changes that script users would notice** (names, parameters, output, defaults) need a reason. Record them in
  `dev/PARITY.md` and tell the user.

## Validate

```bash
pwsh scripts/validate.ps1     # build + xUnit + Pester, runs offline on any OS, must exit 0
```

Needs the .NET 8 SDK and Pester 5. CI (`.github/workflows/validate.yml`) runs the same script on Linux and Windows.
Single parts: `dotnet test --filter <name>`, `Invoke-Pester tests/PowerShell`.

A green run off Windows proves that the code compiles and the offline logic works. It proves nothing about WMI,
COM or the registry: `System.Management` throws `PlatformNotSupportedException` off Windows. Never report a
WMI-backed change as verified on the strength of offline tests. Say "needs live check".
Tests marked `[WindowsFact]` cover WMI, COM and registry plumbing without a ConfigMgr client, and run in Windows CI.

## Live tests

Live tests are skipped unless these are set on a Windows machine with a ConfigMgr client:

- `PSCCM_LIVE_TESTS=1`: read-only tests.
- `PSCCM_LIVE_MUTATING=1` as well: tests that purge policy, trigger inventory, install apps or change
  settings. Disposable lab clients only, and only when a person has said yes for that machine.

New tests that touch a client use `[LiveFact]`/`[LiveTheory]` or `[LiveMutatingFact]`/`[LiveMutatingTheory]`,
never plain `[Fact]`. The `live-validate` skill has the procedure.

## Rules for porting

- Read the PowerShell function first and copy its namespace, class, WQL filter, registry path, method and
  parameters exactly. Do not guess WMI schema: earlier automated passes invented classes and properties
  (such as `CCM_Client.ClientSite`) that compile and then fail or return nothing on a real client.
- If PowerShell reads the registry or calls COM, so does C#. No WMI "fallback" that PowerShell lacks.
- Never swallow an exception into `null`, `""`, `0` or `false`. "Query failed" and "nothing found" must differ.
- Methods on `SMS_Client` such as `TriggerSchedule` and `ResetPolicy` give no useful `ReturnValue`; success is
  "did not throw and returned an object". Installs and registry writes do return a real code: check it.
- `Microsoft.SMS.Client` is local COM only. For remote targets PowerShell runs code on the target and
  returns the result through a named pipe (`Invoke-CCMCommand`).
- Services reach the client only through `ICCMConnection`, which carries the credentials. The helpers behind it
  (`WMIHelper`, `RegistryHelper`, `COMHelper`, `RemoteCOMHelper`) are internal to `Connection/`.
- One service per topic, one method per operation, synchronous. No interfaces per service and no async twins: tests fake
  the connection instead.
- Everything throws on failure. `null` or empty means "nothing there". Methods with a real return code go through
  `CCMMethodException.ThrowIfFailed`.
- Quote caller input in WQL with `Wql`. An empty filter list must never widen an action to everything.
- Every service method has a test in `ServiceTests.cs` that checks namespace, query, method and arguments against the
  PowerShell, and a read in `LiveTests.cs`.
- `Core` targets `net8.0` and `net48` (Windows PowerShell 5.1). `net48` compiles as C# 8: no records,
  `init`, file-scoped namespaces or implicit usings.
- Update the function's row in `dev/PARITY.md` in the same change. The `port-function` skill has the steps.

## Layout notes

- `docs/*.md` and `Source/en-US/` are generated help (PlatyPS) for the script module, one page per function.
  Project notes go in `dev/`, not `docs/`.
- `Source/PSCCMClient.psm1` dot-sources for development. Releases are built with ModuleBuilder (`Source/build.psd1`).
- A new public function needs: `Source/Public/<Name>.ps1`, `FunctionsToExport` in the manifest, `docs/<Name>.md`
  and a row in `dev/PARITY.md`. Pester enforces all four.
- Default branch is `Release`; integration happens on `Development`.
- `Output/` is git-ignored. Client snapshots go there because they contain host, user and site names. Never
  commit them or paste them into issues.
