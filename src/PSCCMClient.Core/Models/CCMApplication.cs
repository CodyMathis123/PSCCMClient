using System;

namespace PSCCMClient.Core.Models
{
    /// <summary>A deployed application (CCM_Application). Properties whose WMI type is not confirmed are <c>object</c> and hold the value as the client returns it.</summary>
    public class CCMApplication
    {
        public string ComputerName { get; set; } = "";
        public string? Name { get; set; }
        public string? FullName { get; set; }
        public string? SoftwareVersion { get; set; }
        public string? Publisher { get; set; }
        public string? Description { get; set; }
        public string? Id { get; set; }
        public string? Revision { get; set; }
        public string? EvaluationState { get; set; }
        public long? ErrorCode { get; set; }
        public string[]? AllowedActions { get; set; }
        public string? ResolvedState { get; set; }
        public string? InstallState { get; set; }
        public string? ApplicabilityState { get; set; }
        public string? ConfigureState { get; set; }
        public DateTime? LastEvalTime { get; set; }
        public DateTime? LastInstallTime { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? Deadline { get; set; }
        public DateTime? NextUserScheduledTime { get; set; }
        public bool? IsMachineTarget { get; set; }
        public bool? IsPreflightOnly { get; set; }
        public bool? NotifyUser { get; set; }
        public bool? UserUIExperience { get; set; }
        public bool? OverrideServiceWindow { get; set; }
        public bool? RebootOutsideServiceWindow { get; set; }
        public object? AppDTs { get; set; }
        public long? ContentSize { get; set; }
        public object? DeploymentReport { get; set; }
        public object? EnforcePreference { get; set; }
        public object? EstimatedInstallTime { get; set; }
        public object? FileTypes { get; set; }
        public bool? HighImpactDeployment { get; set; }
        public string? InformativeUrl { get; set; }
        public object? InProgressActions { get; set; }
        public long? PercentComplete { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string? SupersessionState { get; set; }
        public object? Type { get; set; }

        /// <summary>Base64 icon. Only filled when asked for.</summary>
        public string? Icon { get; set; }
    }

    public enum CCMApplicationAction { Install, Uninstall, Repair }

    /// <summary>When the action may run. The numbers are what the client expects.</summary>
    public enum CCMEnforcePreference : uint { Immediate = 0, NonBusinessHours = 1, AdminSchedule = 2 }

    public enum CCMApplicationPriority { Foreground, High, Normal, Low }
}
