using System;
using PSCCMClient.Core.Connection;

namespace PSCCMClient.Core.Models
{
    /// <summary>A configuration baseline (SMS_DesiredConfiguration).</summary>
    public class CCMBaseline
    {
        internal CCMInstance? Instance { get; set; }

        public string ComputerName { get; set; } = "";
        public string? BaselineName { get; set; }
        public string? Version { get; set; }
        public string? LastComplianceStatus { get; set; }
        public DateTime? LastEvalTime { get; set; }
    }
}
