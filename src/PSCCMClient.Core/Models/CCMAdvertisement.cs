using System.Collections.Generic;
using PSCCMClient.Core.Connection;

namespace PSCCMClient.Core.Models
{
    /// <summary>
    /// A deployed package program (CCM_SoftwareDistribution) or task sequence (CCM_TaskSequence). The PowerShell
    /// functions return the policy object itself, so all of its properties are in <see cref="Properties"/>.
    /// </summary>
    public sealed class CCMAdvertisement
    {
        internal CCMAdvertisement(string computerName, CCMInstance instance)
        {
            ComputerName = computerName;
            Instance = instance;
        }

        internal CCMInstance Instance { get; }

        public string ComputerName { get; }

        public string? PackageID => Instance.GetString("PKG_PackageID");

        public string? Name => Instance.GetString("PKG_Name");

        /// <summary>Null for task sequences without a program name.</summary>
        public string? ProgramName => Instance.GetString("PRG_ProgramName");

        public string? AdvertisementID => Instance.GetString("ADV_AdvertisementID");

        public IReadOnlyDictionary<string, object?> Properties => Instance.Properties;
    }
}
