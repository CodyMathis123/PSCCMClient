using System;
using System.Collections.Generic;
using PSCCMClient.Core;
using PSCCMClient.Core.Models;
using PSCCMClient.Core.Services;
using Xunit;

namespace PSCCMClient.Tests
{
    /// <summary>
    /// Tests against the ConfigMgr client on this computer. See LiveClientAttributes.cs for when they run, and the
    /// live-validate skill for comparing results with the PowerShell module.
    /// </summary>
    public class LiveTests
    {
        private static readonly CCMClient Client = new();

        private static readonly Dictionary<string, Func<object?>> Reads = new()
        {
            ["Applications"] = () => Client.Applications.GetApplications(),
            ["Packages"] = () => Client.SoftwareDistribution.GetPackages(),
            ["PackagesFiltered"] = () => Client.SoftwareDistribution.GetPackages(new[] { "none" }, new[] { "it's" }, new[] { "none" }),
            ["TaskSequences"] = () => Client.SoftwareDistribution.GetTaskSequences(),
            ["Updates"] = () => Client.SoftwareUpdates.GetSoftwareUpdates(),
            ["UpdatesWithDefinitions"] = () => Client.SoftwareUpdates.GetSoftwareUpdates(true),
            ["UpdateGroups"] = () => Client.SoftwareUpdates.GetSoftwareUpdateGroups(),
            ["UpdateSettings"] = () => Client.SoftwareUpdates.GetSoftwareUpdateSettings(),
            ["Baselines"] = () => Client.Baselines.GetBaselines(),
            ["CacheInfo"] = () => Client.Cache.GetCacheInfo(),
            ["CacheContent"] = () => Client.Cache.GetCacheContent(),
            ["MaintenanceWindows"] = () => Client.MaintenanceWindows.GetMaintenanceWindows(),
            ["ServiceWindows"] = () => Client.MaintenanceWindows.GetServiceWindows(CCMWindowType.SoftwareUpdate, CCMWindowType.AllDeployment),
            ["WindowAvailable"] = () => Client.MaintenanceWindows.TestWindowAvailableNow(),
            ["ScheduleHistory"] = () => Client.Actions.GetScheduleHistory(CCMClientActionService.Schedules.Values),
            ["ScheduleHistoryWildcard"] = () => Client.Actions.GetScheduleHistory(new[] { "0001" }, wildcard: true),
            ["PrimaryUsers"] = () => Client.Info.GetPrimaryUsers(),
            ["ExecStartup"] = () => Client.Info.GetExecStartup(),
            ["ProvisioningMode"] = () => Client.Info.GetProvisioningMode(),
            ["Log"] = () => Client.Logging.TestLog("CcmExec", TimeSpan.FromDays(1))
        };

        public static IEnumerable<object[]> ReadNames()
        {
            foreach (var name in Reads.Keys)
            {
                yield return new object[] { name };
            }
        }

        [LiveTheory]
        [MemberData(nameof(ReadNames))]
        public void Read_DoesNotThrow(string name) => Assert.NotNull(Reads[name]());

        [LiveFact]
        public void ClientInfo_IsComplete()
        {
            var info = Client.Info.GetClientInfo();
            Assert.Empty(info.Errors);
            Assert.False(string.IsNullOrEmpty(info.ClientVersion));
            Assert.Equal(3, info.SiteCode!.Length);
            Assert.StartsWith("GUID:", info.Guid!.GUID);
            Assert.NotNull(info.ClientDirectory);
            Assert.NotNull(info.Cache!.Location);
        }

        [LiveMutatingTheory]
        [InlineData(CCMClientAction.MachinePol)]
        [InlineData(CCMClientAction.HardwareInv)]
        [InlineData(CCMClientAction.FullHardwareInv)]
        public void Action_IsAccepted(CCMClientAction action) => Client.Actions.InvokeAction(action);

        [LiveMutatingFact]
        public void CacheSize_ChangesAndIsRestored()
        {
            var size = (int)Client.Cache.GetCacheInfo()!.Size!.Value;
            try
            {
                Assert.True(Client.Cache.SetCacheSize(size + 1));
            }
            finally
            {
                Client.Cache.SetCacheSize(size);
            }
        }
    }
}
