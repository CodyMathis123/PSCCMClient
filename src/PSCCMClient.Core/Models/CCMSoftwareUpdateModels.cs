using System;
using System.Collections.Generic;
using System.Xml;

namespace PSCCMClient.Core.Models
{
    /// <summary>A missing software update (CCM_SoftwareUpdate).</summary>
    public class CCMSoftwareUpdate
    {
        public string ComputerName { get; set; } = "";
        public string? ArticleID { get; set; }
        public string? BulletinID { get; set; }
        public string? ComplianceState { get; set; }
        public long? ContentSize { get; set; }
        public DateTime? Deadline { get; set; }
        public string? Description { get; set; }
        public long? ErrorCode { get; set; }
        public string? EvaluationState { get; set; }
        public bool? ExclusiveUpdate { get; set; }
        public string? FullName { get; set; }
        public bool? IsUpgrade { get; set; }
        public long? MaxExecutionTime { get; set; }
        public string? Name { get; set; }
        public DateTime? NextUserScheduledTime { get; set; }
        public bool? NotifyUser { get; set; }
        public bool? OverrideServiceWindows { get; set; }
        public long? PercentComplete { get; set; }
        public string? Publisher { get; set; }
        public bool? RebootOutsideServiceWindows { get; set; }
        public DateTime? RestartDeadline { get; set; }
        public DateTime? StartTime { get; set; }
        public string? UpdateID { get; set; }
        public string? URL { get; set; }
        public bool? UserUIExperience { get; set; }
    }

    /// <summary>A deployed software update group (CCM_UpdateCIAssignment). Properties whose WMI type is not confirmed are <c>object</c> and hold the value as the client returns it.</summary>
    public class CCMSoftwareUpdateGroup
    {
        public string ComputerName { get; set; } = "";
        public string? AssignmentName { get; set; }
        public bool? AssignmentCompliance { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EnforcementDeadline { get; set; }
        public object? UseGMTTimes { get; set; }
        public object? NotifyUser { get; set; }
        public object? OverrideServiceWindows { get; set; }
        public object? RebootOutsideOfServiceWindows { get; set; }
        public string? SuppressReboot { get; set; }
        public string? UserUIExperience { get; set; }
        public object? WoLEnabled { get; set; }
        public object? AssignmentAction { get; set; }
        public object? AssignmentFlags { get; set; }
        public string? AssignmentID { get; set; }
        public object? ConfigurationFlags { get; set; }
        public object? DesiredConfigType { get; set; }
        public object? DisableMomAlerts { get; set; }
        public object? DPLocality { get; set; }
        public DateTime? ExpirationTime { get; set; }
        public object? LogComplianceToWinEvent { get; set; }
        public object? NonComplianceCriticality { get; set; }
        public object? PersistOnWriteFilterDevices { get; set; }
        public object? RaiseMomAlertsOnFailure { get; set; }
        public string? StateMessageVerbosity { get; set; }
        public string? LimitStateMessageVerbosity { get; set; }
        public string? UseBranchCache { get; set; }
        public string? RequirePostRebootFullScan { get; set; }
        public object? SendDetailedNonComplianceStatus { get; set; }
        public object? SettingTypes { get; set; }
        public object? SoftDeadlineEnabled { get; set; }
        public object? StateMessagePriority { get; set; }
        public DateTime? UpdateDeadline { get; set; }
        public object? UseSiteEvaluation { get; set; }
        public object? Reserved2 { get; set; }
        public object? Reserved3 { get; set; }
        public object? Reserved4 { get; set; }

        /// <summary>The assigned configuration items, one CI element each.</summary>
        public IReadOnlyList<XmlElement> AssignedCIs { get; set; } = Array.Empty<XmlElement>();
    }

    /// <summary>Software update client settings (CCM_SoftwareUpdatesClientConfig). Properties whose WMI type is not confirmed are <c>object</c> and hold the value as the client returns it.</summary>
    public class CCMSoftwareUpdateSettings
    {
        public string ComputerName { get; set; } = "";
        public string? ComponentName { get; set; }
        public object? Enabled { get; set; }
        public object? WUfBEnabled { get; set; }
        public object? EnableThirdPartyUpdates { get; set; }
        public object? EnableExpressUpdates { get; set; }
        public object? ServiceWindowManagement { get; set; }
        public object? ReminderInterval { get; set; }
        public object? DayReminderInterval { get; set; }
        public object? HourReminderInterval { get; set; }
        public object? AssignmentBatchingTimeout { get; set; }
        public string? BrandingSubTitle { get; set; }
        public string? BrandingTitle { get; set; }
        public object? ContentDownloadTimeout { get; set; }
        public object? ContentLocationTimeout { get; set; }
        public object? DynamicUpdateOption { get; set; }
        public object? ExpressUpdatesPort { get; set; }
        public object? ExpressVersion { get; set; }
        public object? GroupPolicyNotificationTimeout { get; set; }
        public object? MaxScanRetryCount { get; set; }
        public object? NEOPriorityOption { get; set; }
        public object? PerDPInactivityTimeout { get; set; }
        public object? ScanRetryDelay { get; set; }
        public object? SiteSettingsKey { get; set; }
        public object? TotalInactivityTimeout { get; set; }
        public object? UserJobPerDPInactivityTimeout { get; set; }
        public object? UserJobTotalInactivityTimeout { get; set; }
        public object? WSUSLocationTimeout { get; set; }
        public object? Reserved1 { get; set; }
        public object? Reserved2 { get; set; }
        public object? Reserved3 { get; set; }
    }
}
