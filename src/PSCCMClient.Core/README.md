# PSCCMClient.Core

C# library for managing the ConfigMgr client on this or another Windows computer. It is the base for a binary version
of the PSCCMClient PowerShell module.

> **Not checked against a real ConfigMgr client yet.** [dev/PARITY.md](https://github.com/CodyMathis123/PSCCMClient/blob/Release/dev/PARITY.md)
> has the state of each function.

Targets .NET 8 and .NET Framework 4.8. Changing a client, and most reads, need administrator rights on it.

## Use

```csharp
using PSCCMClient.Core;
using PSCCMClient.Core.Models;

var local = new CCMClient();
var remote = new CCMClient("PC001");                                  // as the current user
var other = new CCMClient("PC001", @"CONTOSO\admin", securePassword); // as someone else

var info = remote.Info.GetClientInfo();

foreach (var app in remote.Applications.GetApplications(names: new[] { "7-Zip" }))
{
    remote.Applications.InvokeApplication(CCMApplicationAction.Install, app.Id!, app.Revision!, app.IsMachineTarget ?? true);
}

remote.SoftwareUpdates.InstallUpdates();
remote.Actions.InvokeAction(CCMClientAction.MachinePol);
```

| Property | Covers |
|---|---|
| `Actions` | Client actions, schedules, schedule history, policy reset |
| `Applications` | Applications: list, install, uninstall, repair |
| `Baselines` | Configuration baselines: list, evaluate |
| `Cache` | Cache content, size and location |
| `Info` | Version, GUID, primary users, inventory times, service start, provisioning mode |
| `Logging` | Log settings, stale log check |
| `MaintenanceWindows` | Windows and whether something may run now |
| `Site` | Site code, management point, update point, DNS suffix, internet state |
| `SoftwareDistribution` | Packages and task sequences: list, start |
| `SoftwareUpdates` | Missing updates, install, update groups, settings |
| `Connection` | WMI, COM and registry access for anything else |

`CMTraceLog` writes log files for CMTrace and needs no client.

## Conventions

- Methods throw when they fail. `null` or an empty list means that there is nothing.
- Starting something returns when the client has accepted it, not when it is finished. `CCMMethodException` has the
  client's code if it refuses.
- Setters that return `bool` return false when nothing had to change.
- Calls are synchronous. Use `Task.Run` to keep a UI responsive.

## Remote computers

WMI goes over DCOM (TCP 135 and dynamic ports). Site, DNS suffix, internet state and cache changes use COM objects that
only work locally, so the library starts PowerShell on the target through WMI and reads the result from a named pipe
(TCP 445). Security products may report this.

## Tests

Services only use `ICCMConnection`. Pass your own implementation to `new CCMClient(connection)` to test without a client.
