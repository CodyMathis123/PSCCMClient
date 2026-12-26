using System;
using System.Collections.Generic;

namespace PSCCMClient.Core.Models
{
    /// <summary>Overview of a client. Parts that could not be read are null and have an entry in <see cref="Errors"/>.</summary>
    public class CCMClientInfo
    {
        public string ComputerName { get; set; } = "";
        public string? SiteCode { get; set; }
        public string? CurrentManagementPoint { get; set; }
        public string? CurrentSoftwareUpdatePoint { get; set; }
        public CCMCacheInfo? Cache { get; set; }
        public string? ClientDirectory { get; set; }
        public string? DNSSuffix { get; set; }
        public CCMGuidInfo? Guid { get; set; }
        public string? ClientVersion { get; set; }
        public CCMInventoryInfo? Heartbeat { get; set; }
        public CCMInventoryInfo? HardwareInventory { get; set; }
        public CCMInventoryInfo? SoftwareInventory { get; set; }
        public CCMLoggingConfiguration? Logging { get; set; }
        public bool? IsClientOnInternet { get; set; }
        public bool? IsClientAlwaysOnInternet { get; set; }

        /// <summary>Why a part could not be read, by property name.</summary>
        public Dictionary<string, string> Errors { get; } = new Dictionary<string, string>();
    }

    public class CCMGuidInfo
    {
        public string? GUID { get; set; }
        public DateTime? ClientGUIDChangeDate { get; set; }
        public string? PreviousGUID { get; set; }
    }

    public class CCMInventoryInfo
    {
        public DateTime? LastCycleStartedDate { get; set; }
        public DateTime? LastReportDate { get; set; }
        public long? LastMajorReportVersion { get; set; }
        public long? LastMinorReportVersion { get; set; }
    }

    public enum CCMInventoryType { Hardware = 1, Software = 2, Heartbeat = 3 }

    public class CCMExecStartup
    {
        public string? ServiceState { get; set; }

        /// <summary>Null when the service is not running.</summary>
        public DateTime? StartupTime { get; set; }
    }

    public class CCMProvisioningMode
    {
        /// <summary>The registry value as is, null when it does not exist.</summary>
        public string? ProvisioningMode { get; set; }
        public DateTime? ProvisioningEnabledTime { get; set; }
        public long? ProvisioningMaxMinutes { get; set; }
    }
}
