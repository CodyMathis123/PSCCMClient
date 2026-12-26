using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Facts about the client installation, and provisioning mode.</summary>
    public sealed class CCMClientInfoService
    {
        private const string Hklm = "HKEY_LOCAL_MACHINE";
        private const string ExecKey = @"Software\Microsoft\CCM\CcmExec";

        private readonly ICCMConnection _connection;

        public CCMClientInfoService(ICCMConnection connection) => _connection = connection;

        /// <summary>
        /// Gets an overview. Throws if the client cannot be reached. After that, a part that fails does not lose the
        /// others: it is null and listed in <see cref="CCMClientInfo.Errors"/>.
        /// </summary>
        public CCMClientInfo GetClientInfo()
        {
            var site = new CCMSiteService(_connection);
            var info = new CCMClientInfo { ComputerName = _connection.ComputerName, ClientVersion = GetClientVersion() };

            void Read(string part, Action read)
            {
                try
                {
                    read();
                }
                catch (Exception ex)
                {
                    info.Errors[part] = ex.Message;
                }
            }

            Read(nameof(info.SiteCode), () => info.SiteCode = site.GetSiteCode());
            Read(nameof(info.CurrentManagementPoint), () => info.CurrentManagementPoint = site.GetCurrentManagementPoint());
            Read(nameof(info.CurrentSoftwareUpdatePoint), () => info.CurrentSoftwareUpdatePoint = site.GetCurrentSoftwareUpdatePoint());
            Read(nameof(info.Cache), () => info.Cache = new CCMCacheService(_connection).GetCacheInfo());
            Read(nameof(info.ClientDirectory), () => info.ClientDirectory = GetClientDirectory());
            Read(nameof(info.DNSSuffix), () => info.DNSSuffix = site.GetDnsSuffix());
            Read(nameof(info.Guid), () => info.Guid = GetGuid());
            Read(nameof(info.Heartbeat), () => info.Heartbeat = GetLastInventory(CCMInventoryType.Heartbeat));
            Read(nameof(info.HardwareInventory), () => info.HardwareInventory = GetLastInventory(CCMInventoryType.Hardware));
            Read(nameof(info.SoftwareInventory), () => info.SoftwareInventory = GetLastInventory(CCMInventoryType.Software));
            Read(nameof(info.Logging), () => info.Logging = new CCMLoggingService(_connection).GetLoggingConfiguration());
            Read(nameof(info.IsClientOnInternet), () => info.IsClientOnInternet = site.IsClientOnInternet());
            Read(nameof(info.IsClientAlwaysOnInternet), () => info.IsClientAlwaysOnInternet = site.IsClientAlwaysOnInternet());
            return info;
        }

        public string? GetClientVersion() =>
            _connection.Query(CCMNamespaces.Client, "SELECT ClientVersion FROM SMS_Client").FirstOrDefault()?.GetString("ClientVersion");

        /// <summary>Gets the installation folder, null when the registry has none.</summary>
        public string? GetClientDirectory() =>
            _connection.GetRegistryValue(Hklm, @"SOFTWARE\Microsoft\SMS\Client\Configuration\Client Properties", "Local SMS Path")?.ToString()?.TrimEnd('\\');

        public CCMGuidInfo? GetGuid() =>
            _connection.Query(CCMNamespaces.Client, "SELECT ClientID, ClientIDChangeDate, PreviousClientID FROM CCM_Client")
                .Select(source => new CCMGuidInfo
                {
                    GUID = source.GetString("ClientID"),
                    ClientGUIDChangeDate = source.GetDate("ClientIDChangeDate"),
                    PreviousGUID = source.GetString("PreviousClientID")
                })
                .FirstOrDefault();

        public IReadOnlyList<string> GetPrimaryUsers() =>
            _connection.Query(CCMNamespaces.Models, "SELECT User FROM CCM_PrimaryUser").Select(source => source.GetString("User") ?? "").ToList();

        /// <summary>Gets the state of the client service and when it started, null when the service does not exist.</summary>
        public CCMExecStartup? GetExecStartup()
        {
            var service = _connection.Query(CCMNamespaces.Windows, "SELECT State, ProcessID FROM Win32_Service WHERE Name = 'CCMExec'").FirstOrDefault();
            if (service == null)
            {
                return null;
            }

            // A stopped service has process ID 0, which belongs to the idle process
            var processId = service.GetInteger("ProcessID") ?? 0;
            return new CCMExecStartup
            {
                ServiceState = service.GetString("State"),
                StartupTime = processId == 0
                    ? null
                    : _connection.Query(CCMNamespaces.Windows, $"SELECT CreationDate FROM Win32_Process WHERE ProcessID = {processId}").FirstOrDefault()?.GetDate("CreationDate")
            };
        }

        /// <summary>Gets the last inventory or heartbeat cycle, null when none has run.</summary>
        public CCMInventoryInfo? GetLastInventory(CCMInventoryType type) =>
            _connection.Query(CCMNamespaces.InventoryAgent,
                    "SELECT LastCycleStartedDate, LastReportDate, LastMajorReportVersion, LastMinorReportVersion, InventoryActionID FROM InventoryActionStatus "
                    + $"WHERE InventoryActionID = '{{00000000-0000-0000-0000-{(int)type:D12}}}'")
                .Select(source => new CCMInventoryInfo
                {
                    LastCycleStartedDate = source.GetDate("LastCycleStartedDate"),
                    LastReportDate = source.GetDate("LastReportDate"),
                    LastMajorReportVersion = source.GetInteger("LastMajorReportVersion"),
                    LastMinorReportVersion = source.GetInteger("LastMinorReportVersion")
                })
                .FirstOrDefault();

        public CCMProvisioningMode GetProvisioningMode()
        {
            var enabled = _connection.GetRegistryValue(Hklm, ExecKey, "ProvisioningEnabledTime")?.ToString();
            var minutes = _connection.GetRegistryValue(Hklm, ExecKey, "ProvisioningMaxMinutes");
            return new CCMProvisioningMode
            {
                ProvisioningMode = _connection.GetRegistryValue(Hklm, ExecKey, "ProvisioningMode")?.ToString(),
                ProvisioningEnabledTime = string.IsNullOrWhiteSpace(enabled)
                    ? (DateTime?)null
                    : DateTimeOffset.FromUnixTimeSeconds(long.Parse(enabled, CultureInfo.InvariantCulture)).LocalDateTime,
                ProvisioningMaxMinutes = minutes == null ? (long?)null : Convert.ToInt64(minutes, CultureInfo.InvariantCulture)
            };
        }

        public void SetProvisioningMode(bool enabled) => _connection.InvokeMethod(
            CCMNamespaces.Client, "SMS_Client", "SetClientProvisioningMode", new Dictionary<string, object?> { ["bEnable"] = enabled });

        /// <summary>Sets after how many minutes the client leaves provisioning mode by itself. At least 60.</summary>
        public void SetProvisioningMaxMinutes(int minutes)
        {
            if (minutes < 60)
            {
                throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "The minimum is 60 minutes.");
            }

            _connection.SetRegistryValue(Hklm, ExecKey, "ProvisioningMaxMinutes", minutes, "DWORD", force: true);
        }
    }
}
