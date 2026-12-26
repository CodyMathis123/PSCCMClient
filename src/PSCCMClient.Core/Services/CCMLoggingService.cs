using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Log settings and state of the client's logs.</summary>
    public sealed class CCMLoggingService
    {
        private const string Hklm = "HKEY_LOCAL_MACHINE";
        private const string LoggingKey = @"SOFTWARE\Microsoft\CCM\Logging\@Global";

        private readonly ICCMConnection _connection;

        public CCMLoggingService(ICCMConnection connection) => _connection = connection;

        /// <summary>Gets the log settings, null when the client has none.</summary>
        public CCMLoggingConfiguration? GetLoggingConfiguration()
        {
            var source = _connection.Query(CCMNamespaces.ActualConfig, "SELECT * FROM CCM_Logging_GlobalConfiguration").FirstOrDefault();
            return source == null ? null : new CCMLoggingConfiguration
            {
                LogDirectory = GetLogDirectory(),
                LogMaxSize = source.GetInteger("LogMaxSize"),
                LogMaxHistory = source.GetInteger("LogMaxHistory"),
                LogLevel = source.GetInteger("LogLevel"),
                LogEnabled = source.GetBoolean("LogEnabled")
            };
        }

        /// <summary>Changes the given log settings. The client uses them after its service restarts.</summary>
        public void SetLoggingConfiguration(CCMLogLevel? level = null, int? maxSize = null, int? maxHistory = null)
        {
            void Set(string name, int? value)
            {
                if (value != null)
                {
                    // Set-CCMLoggingConfiguration writes strings. Which type the client expects needs a live check
                    _connection.SetRegistryValue(Hklm, LoggingKey, name, value.Value, "DWORD", force: true);
                }
            }

            Set("LogLevel", (int?)level);
            Set("LogMaxSize", maxSize);
            Set("LogMaxHistory", maxHistory);
        }

        /// <summary>
        /// Checks whether a client log was written to within <paramref name="staleAfter"/>. When the log does not exist,
        /// ccmsetup activity in the last 24 hours counts as active, unless the fallback is off.
        /// </summary>
        public CCMLogStatus TestLog(string logFileName, TimeSpan staleAfter, bool useSetupLogFallback = true)
        {
            if (logFileName.IndexOfAny(new[] { '\\', '/' }) >= 0)
            {
                throw new ArgumentException("Give a file name without a folder.", nameof(logFileName));
            }

            if (!logFileName.EndsWith(".log", StringComparison.OrdinalIgnoreCase))
            {
                logFileName += ".log";
            }

            var directory = GetLogDirectory() ?? throw new InvalidOperationException("The client has no log directory.");
            var windows = _connection.Query(CCMNamespaces.Windows, "SELECT WindowsDirectory FROM Win32_OperatingSystem").Single().GetString("WindowsDirectory");
            var logWritten = GetLastModified($@"{directory.TrimEnd('\\')}\{logFileName}");
            var setupWritten = GetLastModified($@"{windows}\ccmsetup\Logs\ccmsetup.log");

            CCMLogState state;
            if (logWritten != null)
            {
                state = DateTime.Now - logWritten > staleAfter ? CCMLogState.Stale : CCMLogState.Active;
            }
            else if (!useSetupLogFallback)
            {
                state = CCMLogState.NotFound;
            }
            else
            {
                state = setupWritten != null && DateTime.Now - setupWritten < TimeSpan.FromHours(24) ? CCMLogState.Active : CCMLogState.Stale;
            }

            return new CCMLogStatus
            {
                ComputerName = _connection.ComputerName,
                LogFileName = logFileName,
                LogLastWriteTime = logWritten,
                CCMSetupLastWriteTime = setupWritten,
                State = state
            };
        }

        private string? GetLogDirectory() => _connection.GetRegistryValue(Hklm, LoggingKey, "LogDirectory")?.ToString();

        private DateTime? GetLastModified(string path)
        {
            var query = "SELECT LastModified FROM CIM_DataFile WHERE Name = " + Wql.Quote(path);

            // The time can be outdated until the file is accessed, so read it twice, as Test-CCMStaleLog does
            _connection.Query(CCMNamespaces.Windows, query);
            return _connection.Query(CCMNamespaces.Windows, query).FirstOrDefault()?.GetDate("LastModified");
        }
    }
}
