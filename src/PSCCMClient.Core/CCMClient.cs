using System.Security;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Services;

namespace PSCCMClient.Core
{
    /// <summary>
    /// Entry point: a ConfigMgr client on this or another computer. Nothing is contacted until a method is called.
    /// Methods throw when they fail; null or an empty list means that there is nothing.
    /// </summary>
    public sealed class CCMClient
    {
        /// <param name="computerName">Computer to manage. Null, "." or "localhost" for this one.</param>
        /// <param name="username">User for a remote computer, as user, DOMAIN\user or user@domain. Null for the current user.</param>
        /// <param name="password">Password of <paramref name="username"/>.</param>
        /// <param name="domain">Domain, if not part of <paramref name="username"/>.</param>
        public CCMClient(string? computerName = null, string? username = null, SecureString? password = null, string? domain = null)
            : this(new CCMConnection(computerName, username, password, domain))
        {
        }

        /// <summary>Uses an existing connection, or a fake one in tests.</summary>
        public CCMClient(ICCMConnection connection)
        {
            Connection = connection;
            Actions = new CCMClientActionService(connection);
            Applications = new CCMApplicationService(connection);
            Baselines = new CCMBaselineService(connection);
            Cache = new CCMCacheService(connection);
            Info = new CCMClientInfoService(connection);
            Logging = new CCMLoggingService(connection);
            MaintenanceWindows = new CCMMaintenanceWindowService(connection);
            Site = new CCMSiteService(connection);
            SoftwareDistribution = new CCMSoftwareDistributionService(connection);
            SoftwareUpdates = new CCMSoftwareUpdateService(connection);
        }

        /// <summary>For WMI, COM and registry access that the services do not cover.</summary>
        public ICCMConnection Connection { get; }

        public string ComputerName => Connection.ComputerName;

        public CCMClientActionService Actions { get; }

        public CCMApplicationService Applications { get; }

        public CCMBaselineService Baselines { get; }

        public CCMCacheService Cache { get; }

        public CCMClientInfoService Info { get; }

        public CCMLoggingService Logging { get; }

        public CCMMaintenanceWindowService MaintenanceWindows { get; }

        public CCMSiteService Site { get; }

        public CCMSoftwareDistributionService SoftwareDistribution { get; }

        public CCMSoftwareUpdateService SoftwareUpdates { get; }
    }
}
