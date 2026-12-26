using System;
using System.Threading.Tasks;
using System.Management;
using System.Security;
using PSCCMClient.Core.Models;
using PSCCMClient.Core.Services.Infrastructure;
using PSCCMClient.Core.Interfaces;

namespace PSCCMClient.Core.Services
{
    /// <summary>
    /// Service for retrieving Configuration Manager client information
    /// </summary>
    public class CCMClientInfoService : CCMServiceBase, ICCMClientInfoService
    {
        public CCMClientInfoService(string computerName) : base(computerName)
        {
        }

        /// <summary>
        /// Creates a new CCMClientInfoService with credential support
        /// </summary>
        /// <param name="computerName">Target computer name</param>
        /// <param name="username">Username for authentication</param>
        /// <param name="password">Password for authentication</param>
        /// <param name="domain">Domain for authentication (optional)</param>
        public CCMClientInfoService(string computerName, string username, SecureString password, string? domain = null) 
            : base(computerName, username, password, domain)
        {
        }



        /// <summary>
        /// Gets comprehensive client information
        /// </summary>
        /// <returns>Client information</returns>
        public async Task<CCMClientInfo> GetClientInfoAsync()
        {
            return await Task.Run(() => GetClientInfo());
        }

        /// <summary>
        /// Gets comprehensive client information (synchronous)
        /// </summary>
        /// <returns>Client information</returns>
        public CCMClientInfo GetClientInfo()
        {
            var clientInfo = new CCMClientInfo
            {
                ComputerName = ActualComputerName,
                // First and unguarded: without it the computer or the client is unreachable
                ClientVersion = GetClientVersion()
            };

            // Like Get-CCMClientInfo, one part that fails does not lose the others
            void Read(string part, Action read)
            {
                try
                {
                    read();
                }
                catch (Exception ex)
                {
                    clientInfo.Errors[part] = ex.Message;
                }
            }

            Read("Site", () => clientInfo.SiteCode = GetSiteCode());
            Read("ManagementPoint", () => clientInfo.CurrentManagementPoint = GetCurrentManagementPoint());
            Read("SoftwareUpdatePoint", () => clientInfo.CurrentSoftwareUpdatePoint = GetCurrentSoftwareUpdatePoint());
            Read("Cache", () =>
            {
                var cacheInfo = GetCacheInfo();
                clientInfo.CacheLocation = cacheInfo?.Location ?? "";
                clientInfo.CacheSize = cacheInfo?.Size ?? 0;
            });
            Read("ClientDirectory", () => clientInfo.ClientDirectory = GetClientDirectory());
            Read("DNSSuffix", () => clientInfo.DNSSuffix = GetDNSSuffix());
            Read("GUID", () =>
            {
                var guidInfo = GetGuidInfo();
                clientInfo.GUID = guidInfo?.GUID ?? "";
                clientInfo.ClientGUIDChangeDate = guidInfo?.ClientGUIDChangeDate;
                clientInfo.PreviousGUID = guidInfo?.PreviousGUID ?? "";
            });
            Read("Heartbeat", () =>
            {
                var heartbeat = GetLastHeartbeat();
                clientInfo.DDRLastCycleStartedDate = heartbeat?.LastCycleStartedDate;
                clientInfo.DDRLastReportDate = heartbeat?.LastReportDate;
            });
            Read("HardwareInventory", () =>
            {
                var inventory = GetLastHardwareInventory();
                clientInfo.HINVLastCycleStartedDate = inventory?.LastCycleStartedDate;
                clientInfo.HINVLastReportDate = inventory?.LastReportDate;
            });
            Read("SoftwareInventory", () =>
            {
                var inventory = GetLastSoftwareInventory();
                clientInfo.SINVLastCycleStartedDate = inventory?.LastCycleStartedDate;
                clientInfo.SINVLastReportDate = inventory?.LastReportDate;
            });
            Read("Logging", () =>
            {
                var logging = GetLoggingConfiguration();
                if (logging != null)
                {
                    clientInfo.LogDirectory = logging.LogDirectory;
                    clientInfo.LogMaxSize = logging.LogMaxSize;
                    clientInfo.LogMaxHistory = logging.LogMaxHistory;
                    clientInfo.LogLevel = logging.LogLevel;
                    clientInfo.LogEnabled = logging.LogEnabled;
                }
            });
            Read("ClientOnInternet", () => clientInfo.IsClientOnInternet = TestIsClientOnInternet());
            Read("ClientAlwaysOnInternet", () => clientInfo.IsClientAlwaysOnInternet = TestIsClientAlwaysOnInternet());

            return clientInfo;
        }

        /// <summary>
        /// Gets the client version
        /// </summary>
        /// <returns>Client version</returns>
        public async Task<string> GetClientVersionAsync()
        {
            return await Task.Run(() => GetClientVersion());
        }

        /// <summary>
        /// Gets the client version (synchronous)
        /// </summary>
        /// <returns>Client version</returns>
        public string GetClientVersion()
        {
            try
            {
                // Use query like PowerShell: 'SELECT ClientVersion FROM SMS_Client'
                var namespacePath = GetNamespacePath("root\\CCM");
                var result = QueryFirstWMIObject(namespacePath, "SELECT ClientVersion FROM SMS_Client");
                
                return result?["ClientVersion"]?.ToString() ?? "";
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve client version", ex);
            }

            return "";
        }

        /// <summary>
        /// Gets the client directory
        /// </summary>
        /// <returns>Client directory path</returns>
        public async Task<string> GetClientDirectoryAsync()
        {
            return await Task.Run(() => GetClientDirectory());
        }

        /// <summary>
        /// Gets the client directory (synchronous)
        /// </summary>
        /// <returns>Client directory path</returns>
        public string GetClientDirectory()
        {
            try
            {
                var value = RegistryHelper.GetValue(
                    Target,
                    "HKEY_LOCAL_MACHINE",
                    "SOFTWARE\\Microsoft\\SMS\\Client\\Configuration\\Client Properties",
                    "Local SMS Path");

                return value?.ToString()?.TrimEnd('\\') ?? "";
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve client directory", ex);
            }
        }

        /// <summary>
        /// Gets the primary user for the client
        /// </summary>
        /// <returns>Primary user information</returns>
        public async Task<string> GetPrimaryUserAsync()
        {
            return await Task.Run(() => GetPrimaryUser());
        }

        /// <summary>
        /// Gets the primary user for the client (synchronous)
        /// </summary>
        /// <returns>Primary user information</returns>
        public string GetPrimaryUser()
        {
            try
            {
                var namespacePath = GetNamespacePath("root\\CCM\\CIModels");
                var result = QueryFirstWMIObject(namespacePath, "SELECT User FROM CCM_PrimaryUser");
                
                return result?["User"]?.ToString() ?? "";
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve primary user", ex);
            }

            return "";
        }

        /// <summary>
        /// Gets the CCMExec service startup time
        /// </summary>
        /// <returns>CCMExec startup time information</returns>
        public async Task<DateTime?> GetExecStartupTimeAsync()
        {
            return await Task.Run(() => GetExecStartupTime());
        }

        /// <summary>
        /// Gets the CCMExec service startup time (synchronous)
        /// </summary>
        /// <returns>CCMExec startup time information</returns>
        public DateTime? GetExecStartupTime()
        {
            try
            {
                // First get the CCMExec service process ID
                var namespacePath = GetNamespacePath("root\\cimv2");
                var serviceResult = QueryFirstWMIObject(namespacePath, "SELECT ProcessID FROM Win32_Service WHERE Name = 'CCMExec'");
                
                if (serviceResult?["ProcessID"] != null)
                {
                    var processId = serviceResult["ProcessID"].ToString();
                    if (!string.IsNullOrEmpty(processId))
                    {
                        // Now get the process creation date
                        var processResult = QueryFirstWMIObject(namespacePath, $"SELECT CreationDate FROM Win32_Process WHERE ProcessID = '{processId}'");
                        
                        if (processResult?["CreationDate"] != null)
                        {
                            return ConvertWmiDateTime(processResult["CreationDate"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve CCMExec startup time", ex);
            }

            return null;
        }

        private string GetSiteCode()
        {
            return InvokeCOMMethodString(COMHelper.ProgIds.SMSClient, "GetAssignedSite");
        }

        private string GetCurrentManagementPoint()
        {
            // Same query as Get-CCMCurrentManagementPoint
            var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM"), "SELECT CurrentManagementPoint FROM SMS_Authority");
            return obj?["CurrentManagementPoint"]?.ToString() ?? "";
        }

        private string GetCurrentSoftwareUpdatePoint()
        {
            // Same query as Get-CCMCurrentSoftwareUpdatePoint
            var obj = QueryFirstWMIObject(GetNamespacePath("root\\ccm\\SoftwareUpdates\\WUAHandler"), "SELECT ContentLocation FROM CCM_UpdateSource");
            return obj?["ContentLocation"]?.ToString() ?? "";
        }

        private CCMCacheInfo? GetCacheInfo()
        {
            var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM\\SoftMgmtAgent"), "SELECT * FROM CacheConfig");
            return obj == null ? null : new CCMCacheInfo
            {
                Location = obj["Location"]?.ToString() ?? "",
                Size = Convert.ToInt32(obj["Size"] ?? 0)
            };
        }

        private string GetDNSSuffix()
        {
            return InvokeCOMMethodString(COMHelper.ProgIds.SMSClient, "GetDNSSuffix");
        }

        private CCMGuidInfo? GetGuidInfo()
        {
            // Same query as Get-CCMGUID
            var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM"), "SELECT ClientID, ClientIDChangeDate, PreviousClientID FROM CCM_Client");
            return obj == null ? null : new CCMGuidInfo
            {
                GUID = obj["ClientID"]?.ToString() ?? "",
                ClientGUIDChangeDate = obj["ClientIDChangeDate"] as DateTime?,
                PreviousGUID = obj["PreviousClientID"]?.ToString() ?? ""
            };
        }

        private CCMLoggingConfiguration? GetLoggingConfiguration()
        {
            var obj = QueryFirstWMIObject(GetNamespacePath("root\\ccm\\policy\\machine\\actualconfig"), "SELECT * FROM CCM_Logging_GlobalConfiguration");
            return obj == null ? null : new CCMLoggingConfiguration
            {
                LogDirectory = RegistryHelper.GetValue(Target, "HKEY_LOCAL_MACHINE", "SOFTWARE\\Microsoft\\CCM\\Logging\\@Global", "LogDirectory")?.ToString() ?? "",
                LogMaxSize = Convert.ToInt32(obj["LogMaxSize"] ?? 0),
                LogMaxHistory = Convert.ToInt32(obj["LogMaxHistory"] ?? 0),
                LogLevel = Convert.ToInt32(obj["LogLevel"] ?? 0),
                LogEnabled = Convert.ToBoolean(obj["LogEnabled"] ?? false)
            };
        }

        /// <summary>
        /// Tests if the client is currently on the internet
        /// </summary>
        /// <returns>True if client is on internet</returns>
        public async Task<bool> IsClientOnInternetAsync()
        {
            return await Task.Run(() => IsClientOnInternet());
        }

        /// <summary>
        /// Tests if the client is currently on the internet (synchronous)
        /// </summary>
        /// <returns>True if client is on internet</returns>
        public bool IsClientOnInternet()
        {
            try
            {
                return TestIsClientOnInternet();
            }
            catch (Exception ex)
            {
                throw CreateException("test if client is on internet", ex);
            }
        }

        /// <summary>
        /// Tests if the client is always on the internet
        /// </summary>
        /// <returns>True if client is always on internet</returns>
        public async Task<bool> IsClientAlwaysOnInternetAsync()
        {
            return await Task.Run(() => IsClientAlwaysOnInternet());
        }

        /// <summary>
        /// Tests if the client is always on the internet (synchronous)
        /// </summary>
        /// <returns>True if client is always on internet</returns>
        public bool IsClientAlwaysOnInternet()
        {
            try
            {
                return TestIsClientAlwaysOnInternet();
            }
            catch (Exception ex)
            {
                throw CreateException("test if client is always on internet", ex);
            }
        }

        /// <summary>
        /// Sets the client always on internet setting
        /// </summary>
        /// <param name="alwaysOnInternet">True to set always on internet</param>
        /// <returns>True if successful</returns>
        public async Task<bool> SetClientAlwaysOnInternetAsync(bool alwaysOnInternet)
        {
            return await Task.Run(() => SetClientAlwaysOnInternet(alwaysOnInternet));
        }

        /// <summary>
        /// Sets the client always on internet setting (synchronous)
        /// </summary>
        /// <param name="alwaysOnInternet">True to set always on internet</param>
        /// <returns>True if successful</returns>
        public bool SetClientAlwaysOnInternet(bool alwaysOnInternet)
        {
            try
            {
                // PowerShell module uses registry approach to set this value
                // Set DWORD value "ClientAlwaysOnInternet" in "HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CCM\Security"
                uint enablement = alwaysOnInternet ? 1u : 0u;
                
                return RegistryHelper.SetValue(
                    Target,
                    "HKEY_LOCAL_MACHINE",
                    "SOFTWARE\\Microsoft\\CCM\\Security",
                    "ClientAlwaysOnInternet",
                    enablement,
                    "DWORD",
                    force: true
                );
            }
            catch (Exception ex)
            {
                throw CreateException($"set client always on internet setting to '{alwaysOnInternet}'", ex);
            }
        }

        /// <summary>
        /// Gets the last heartbeat (DDR) information
        /// </summary>
        /// <returns>Last heartbeat information</returns>
        public async Task<CCMInventoryInfo?> GetLastHeartbeatAsync()
        {
            return await Task.Run(() => GetLastHeartbeat());
        }

        /// <summary>
        /// Gets the last heartbeat (DDR) information (synchronous)
        /// </summary>
        /// <returns>Last heartbeat information</returns>
        public CCMInventoryInfo? GetLastHeartbeat()
        {
            try
            {
                var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM\\InvAgt"), "SELECT * FROM InventoryActionStatus WHERE InventoryActionID = '{00000000-0000-0000-0000-000000000003}'");
                if (obj != null)
                {
                    return new CCMInventoryInfo
                    {
                        LastCycleStartedDate = ConvertWmiDateTime(obj["LastCycleStartedDate"]),
                        LastReportDate = ConvertWmiDateTime(obj["LastReportDate"])
                    };
                }
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve last heartbeat", ex);
            }
            return null;
        }

        /// <summary>
        /// Gets the last hardware inventory information
        /// </summary>
        /// <returns>Last hardware inventory information</returns>
        public async Task<CCMInventoryInfo?> GetLastHardwareInventoryAsync()
        {
            return await Task.Run(() => GetLastHardwareInventory());
        }

        /// <summary>
        /// Gets the last hardware inventory information (synchronous)
        /// </summary>
        /// <returns>Last hardware inventory information</returns>
        public CCMInventoryInfo? GetLastHardwareInventory()
        {
            try
            {
                var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM\\InvAgt"), "SELECT * FROM InventoryActionStatus WHERE InventoryActionID = '{00000000-0000-0000-0000-000000000001}'");
                if (obj != null)
                {
                    return new CCMInventoryInfo
                    {
                        LastCycleStartedDate = ConvertWmiDateTime(obj["LastCycleStartedDate"]),
                        LastReportDate = ConvertWmiDateTime(obj["LastReportDate"])
                    };
                }
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve last hardware inventory", ex);
            }
            return null;
        }

        /// <summary>
        /// Gets the last software inventory information
        /// </summary>
        /// <returns>Last software inventory information</returns>
        public async Task<CCMInventoryInfo?> GetLastSoftwareInventoryAsync()
        {
            return await Task.Run(() => GetLastSoftwareInventory());
        }

        /// <summary>
        /// Gets the last software inventory information (synchronous)
        /// </summary>
        /// <returns>Last software inventory information</returns>
        public CCMInventoryInfo? GetLastSoftwareInventory()
        {
            try
            {
                var obj = QueryFirstWMIObject(GetNamespacePath("root\\CCM\\InvAgt"), "SELECT * FROM InventoryActionStatus WHERE InventoryActionID = '{00000000-0000-0000-0000-000000000002}'");
                if (obj != null)
                {
                    return new CCMInventoryInfo
                    {
                        LastCycleStartedDate = ConvertWmiDateTime(obj["LastCycleStartedDate"]),
                        LastReportDate = ConvertWmiDateTime(obj["LastReportDate"])
                    };
                }
            }
            catch (Exception ex)
            {
                throw CreateException("retrieve last software inventory", ex);
            }
            return null;
        }

        private bool TestIsClientOnInternet()
        {
            return InvokeCOMMethodBool(COMHelper.ProgIds.SMSClient, "IsClientOnInternet");
        }

        private bool TestIsClientAlwaysOnInternet()
        {
            return InvokeCOMMethodBool(COMHelper.ProgIds.SMSClient, "IsClientAlwaysOnInternet");
        }
    }
}
