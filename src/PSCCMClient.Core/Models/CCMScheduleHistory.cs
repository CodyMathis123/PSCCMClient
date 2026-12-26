using System;

namespace PSCCMClient.Core.Models
{
    /// <summary>When a schedule last ran (CCM_Scheduler_History).</summary>
    public class CCMScheduleHistory
    {
        public string ComputerName { get; set; } = "";
        public string? ScheduleID { get; set; }

        /// <summary>Name of a built-in schedule, null for others.</summary>
        public string? Schedule { get; set; }
        public string? UserSID { get; set; }
        public DateTime? FirstEvalTime { get; set; }
        public object? ActivationMessageSent { get; set; }
        public bool? ActivationMessageSentIsGMT { get; set; }
        public object? ExpirationMessageSent { get; set; }
        public bool? ExpirationMessageSentIsGMT { get; set; }
        public DateTime? LastTriggerTime { get; set; }
        public string? TriggerState { get; set; }
    }
}
