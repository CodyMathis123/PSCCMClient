using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Maintenance windows.</summary>
    public sealed class CCMMaintenanceWindowService
    {
        /// <summary>Names as the PowerShell module shows them, by type number.</summary>
        private static readonly string?[] TypeNames =
        {
            null,
            "All Deployment Service Window",
            "Program Service Window",
            "Reboot Required Service Window",
            "Software Update Service Window",
            "Task Sequences Service Window",
            "Corresponds to non-working hours",
        };

        private readonly ICCMConnection _connection;

        public CCMMaintenanceWindowService(ICCMConnection connection) => _connection = connection;

        /// <summary>Gets the next occurrence of windows of the given types, or of all types.</summary>
        public IReadOnlyList<CCMMaintenanceWindow> GetMaintenanceWindows(params CCMWindowType[] types)
        {
            var windows = _connection.Query(CCMNamespaces.ClientSdk, "SELECT * FROM CCM_ServiceWindow" + Filter("Type", types));
            var timeZone = windows.Count == 0
                ? null
                : _connection.Query(CCMNamespaces.Windows, "SELECT Caption FROM Win32_TimeZone").FirstOrDefault()?.GetString("Caption");
            return windows.Select(source => new CCMMaintenanceWindow
                {
                    ComputerName = _connection.ComputerName,
                    TimeZone = timeZone,
                    StartTime = source.GetDate("StartTime")?.ToUniversalTime(),
                    EndTime = source.GetDate("EndTime")?.ToUniversalTime(),
                    Duration = source.GetInteger("Duration"),
                    DurationDescription = source.GetInteger("Duration") is long seconds ? Describe(TimeSpan.FromSeconds(seconds)) : null,
                    MWID = source.GetString("ID"),
                    Type = CCMStates.Describe(source.GetInteger("Type"), TypeNames)
                })
                .ToList();
        }

        /// <summary>Gets windows of the given types, or of all types, as policy defines them.</summary>
        public IReadOnlyList<CCMServiceWindow> GetServiceWindows(params CCMWindowType[] types) =>
            _connection.Query(CCMNamespaces.ActualConfig, "SELECT * FROM CCM_ServiceWindow" + Filter("ServiceWindowType", types))
                .Select(source => new CCMServiceWindow
                {
                    ComputerName = _connection.ComputerName,
                    Schedules = source.GetString("Schedules"),
                    ServiceWindowID = source.GetString("ServiceWindowID"),
                    ServiceWindowType = CCMStates.Describe(source.GetInteger("ServiceWindowType"), TypeNames)
                })
                .ToList();

        /// <summary>Gets how much window time is left now.</summary>
        public CCMWindowAvailability GetCurrentWindowAvailableTime(CCMWindowType type = CCMWindowType.SoftwareUpdate, bool fallbackToAllPrograms = false)
        {
            var fallback = ResolveFallback(type, fallbackToAllPrograms);
            var result = Call("GetCurrentWindowAvailableTime", type, fallback);
            return new CCMWindowAvailability
            {
                ComputerName = _connection.ComputerName,
                MaintenanceWindowType = TypeNames[(int)type],
                FallbackToAllProgramsWindow = fallback,
                WindowAvailableTime = TimeSpan.FromSeconds(result.GetInteger("WindowAvailableTime")
                    ?? throw new InvalidOperationException("GetCurrentWindowAvailableTime returned no WindowAvailableTime."))
            };
        }

        /// <summary>Asks the client whether something that takes up to <paramref name="maxRuntime"/> may run now.</summary>
        /// <param name="maxRuntime">Passed to the client as is. The PowerShell help does not name the unit.</param>
        public CCMWindowAvailability TestWindowAvailableNow(CCMWindowType type = CCMWindowType.SoftwareUpdate, uint maxRuntime = 0, bool fallbackToAllPrograms = false)
        {
            var availability = GetCurrentWindowAvailableTime(type, fallbackToAllPrograms);
            var result = Call("IsWindowAvailableNow", type, availability.FallbackToAllProgramsWindow, maxRuntime);
            availability.CanProgramRunNow = result.GetBoolean("CanProgramRunNow")
                ?? throw new InvalidOperationException("IsWindowAvailableNow returned no CanProgramRunNow.");
            return availability;
        }

        /// <summary>Text such as "1 Day 2 Hours", as the PowerShell module writes it. "0 Seconds" for none.</summary>
        internal static string Describe(TimeSpan time)
        {
            var parts = new[] { (time.Days, "Day"), (time.Hours, "Hour"), (time.Minutes, "Minute"), (time.Seconds, "Second") }
                .Where(p => p.Item1 != 0)
                .Select(p => $"{p.Item1} {p.Item2}{(p.Item1 == 1 ? "" : "s")}")
                .ToList();
            return parts.Count == 0 ? "0 Seconds" : string.Join(" ", parts);
        }

        /// <summary>
        /// Software updates ignore the caller: they fall back when there is no update window, or when the client
        /// settings say so.
        /// </summary>
        private bool ResolveFallback(CCMWindowType type, bool requested)
        {
            if (type != CCMWindowType.SoftwareUpdate)
            {
                return requested;
            }

            return _connection.Query(CCMNamespaces.ClientSdk, "SELECT Duration FROM CCM_ServiceWindow WHERE Type = 4").Count == 0
                || _connection.Query(CCMNamespaces.ActualConfig, "SELECT ServiceWindowManagement FROM CCM_SoftwareUpdatesClientConfig")
                    .Any(s => s.GetBoolean("ServiceWindowManagement") == true);
        }

        private CCMInstance Call(string method, CCMWindowType type, bool fallback, uint? maxRuntime = null)
        {
            var arguments = new Dictionary<string, object?>
            {
                ["FallbackToAllProgramsWindow"] = fallback,
                ["ServiceWindowType"] = (uint)type
            };
            if (maxRuntime != null)
            {
                arguments["MaxRuntime"] = maxRuntime.Value;
            }

            return _connection.InvokeMethod(CCMNamespaces.ClientSdk, "CCM_ServiceWindowManager", method, arguments);
        }

        private static string Filter(string property, CCMWindowType[] types) =>
            types.Length == 0 ? "" : " WHERE " + string.Join(" OR ", types.Select(t => $"{property} = {(uint)t}"));
    }
}
