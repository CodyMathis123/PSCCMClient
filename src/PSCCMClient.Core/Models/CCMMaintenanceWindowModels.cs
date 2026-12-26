using System;

namespace PSCCMClient.Core.Models
{
    /// <summary>Window types. The numbers are what the client uses.</summary>
    public enum CCMWindowType : uint
    {
        AllDeployment = 1,
        Program = 2,
        RebootRequired = 3,
        SoftwareUpdate = 4,
        TaskSequence = 5,
        NonWorkingHours = 6
    }

    /// <summary>The next occurrence of a window (ClientSDK CCM_ServiceWindow). Times are UTC.</summary>
    public class CCMMaintenanceWindow
    {
        public string ComputerName { get; set; } = "";

        /// <summary>Time zone of the client.</summary>
        public string? TimeZone { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        /// <summary>Seconds.</summary>
        public long? Duration { get; set; }
        public string? DurationDescription { get; set; }
        public string? MWID { get; set; }

        /// <summary>Name as the PowerShell module shows it.</summary>
        public string? Type { get; set; }
    }

    /// <summary>A window as policy defines it (ActualConfig CCM_ServiceWindow).</summary>
    public class CCMServiceWindow
    {
        public string ComputerName { get; set; } = "";

        /// <summary>Encoded schedule.</summary>
        public string? Schedules { get; set; }
        public string? ServiceWindowID { get; set; }
        public string? ServiceWindowType { get; set; }
    }

    /// <summary>Whether something may run now, and for how long.</summary>
    public class CCMWindowAvailability
    {
        public string ComputerName { get; set; } = "";
        public string? MaintenanceWindowType { get; set; }

        /// <summary>Null when only the available time was asked for.</summary>
        public bool? CanProgramRunNow { get; set; }

        /// <summary>The fallback that was used. For software updates the client's own setting decides, not the caller.</summary>
        public bool FallbackToAllProgramsWindow { get; set; }
        public TimeSpan WindowAvailableTime { get; set; }
    }
}
