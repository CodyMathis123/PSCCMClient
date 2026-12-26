using System;

namespace PSCCMClient.Core.Models
{
    /// <summary>Log levels. The numbers are what the client uses.</summary>
    public enum CCMLogLevel { Verbose = 0, Default = 1, None = 2 }

    public enum CCMLogSeverity { Informational = 1, Warning = 2, Error = 3 }

    public enum CCMLogState { Active, Stale, NotFound }

    public class CCMLoggingConfiguration
    {
        public string? LogDirectory { get; set; }
        public long? LogMaxSize { get; set; }
        public long? LogMaxHistory { get; set; }
        public long? LogLevel { get; set; }
        public bool? LogEnabled { get; set; }
    }

    /// <summary>Whether a client log is still being written to.</summary>
    public class CCMLogStatus
    {
        public string ComputerName { get; set; } = "";
        public string LogFileName { get; set; } = "";
        public DateTime? LogLastWriteTime { get; set; }
        public DateTime? CCMSetupLastWriteTime { get; set; }
        public CCMLogState State { get; set; }
    }
}
