using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;

namespace PSCCMClient.Core.Services
{
    /// <summary>Site assignment and connectivity. Uses the client's COM object, as the PowerShell module does.</summary>
    public sealed class CCMSiteService
    {
        private const string ProgId = "Microsoft.SMS.Client";

        private readonly ICCMConnection _connection;

        public CCMSiteService(ICCMConnection connection) => _connection = connection;

        public string GetSiteCode() => GetText("GetAssignedSite");

        public void SetSiteCode(string siteCode) => _connection.InvokeCom(ProgId, "SetAssignedSite", siteCode, 0);

        /// <summary>Gets the DNS suffix, empty when none is set.</summary>
        public string GetDnsSuffix() => GetText("GetDNSSuffix");

        /// <summary>Sets the DNS suffix. An empty string removes it.</summary>
        public void SetDnsSuffix(string suffix) => _connection.InvokeCom(ProgId, "SetDNSSuffix", suffix);

        /// <summary>Gets the management point in use, null when there is none.</summary>
        public string? GetCurrentManagementPoint() =>
            _connection.Query(CCMNamespaces.Client, "SELECT CurrentManagementPoint FROM SMS_Authority").FirstOrDefault()?.GetString("CurrentManagementPoint");

        /// <summary>Sets the management point to use, by its full DNS name.</summary>
        public void SetCurrentManagementPoint(string managementPoint) => _connection.InvokeCom(ProgId, "SetCurrentManagementPoint", managementPoint, 1);

        /// <summary>Gets the URL of the software update point in use, null when there is none.</summary>
        public string? GetCurrentSoftwareUpdatePoint() =>
            _connection.Query(CCMNamespaces.UpdateSource, "SELECT ContentLocation FROM CCM_UpdateSource").FirstOrDefault()?.GetString("ContentLocation");

        public bool IsClientOnInternet() => GetFlag("IsClientOnInternet");

        public bool IsClientAlwaysOnInternet() => GetFlag("IsClientAlwaysOnInternet");

        public void SetClientAlwaysOnInternet(bool alwaysOnInternet) => _connection.SetRegistryValue(
            "HKEY_LOCAL_MACHINE", @"SOFTWARE\Microsoft\CCM\Security", "ClientAlwaysOnInternet", alwaysOnInternet ? 1 : 0, "DWORD", force: true);

        private string GetText(string method) => _connection.InvokeCom(ProgId, method)?.ToString() ?? "";

        private bool GetFlag(string method) => Convert.ToBoolean(_connection.InvokeCom(ProgId, method)
            ?? throw new InvalidOperationException($"{method} returned nothing."));
    }
}
