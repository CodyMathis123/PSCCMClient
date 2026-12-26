using System;
using System.IO;
using System.Linq;
using PSCCMClient.Core;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;
using Xunit;
using static PSCCMClient.Tests.FakeConnection;

namespace PSCCMClient.Tests
{
    /// <summary>
    /// Checks what the services send to the client against the PowerShell functions, and how they read the answers.
    /// That a real client gives such answers is for the live tests.
    /// </summary>
    public class ServiceTests
    {
        private const string Sdk = @"root\ccm\clientsdk";
        private const string ActualConfig = @"root\ccm\policy\machine\actualconfig";
        private const string Trigger = @"METHOD root\ccm: SMS_Client.TriggerSchedule(sScheduleID={0})";

        private readonly FakeConnection _fake = new();
        private readonly CCMClient _client;

        public ServiceTests() => _client = new CCMClient(_fake);

        [Fact]
        public void Applications_FilterByExactNameOrId()
        {
            _fake.OnQuery("CCM_Application", Instance(("Name", "Visio"), ("Id", "1")), Instance(("Name", "Visio Viewer"), ("Id", "2")), Instance(("Name", "Notepad++"), ("Id", "3")));

            Assert.Equal(3, _client.Applications.GetApplications().Count);
            Assert.Equal("1", Assert.Single(_client.Applications.GetApplications(names: new[] { "visio" })).Id);
            Assert.Equal(new[] { "2", "3" }, _client.Applications.GetApplications(names: new[] { "Notepad++" }, ids: new[] { "2" }).Select(a => a.Id));
            Assert.Empty(_client.Applications.GetApplications(names: Array.Empty<string>()));
            Assert.Equal($"QUERY {Sdk}: SELECT * FROM CCM_Application", _fake.Calls[0]);
        }

        [Fact]
        public void Applications_KeepArraysAndLargeErrorCodes()
        {
            _fake.OnQuery("CCM_Application", Instance(("AllowedActions", new[] { "Install", "Repair" }), ("ErrorCode", 0x87D00664u), ("EvaluationState", 4u), ("Icon", "abc")));

            var application = Assert.Single(_client.Applications.GetApplications());
            Assert.Equal(new[] { "Install", "Repair" }, application.AllowedActions);
            Assert.Equal(0x87D00664L, application.ErrorCode);
            Assert.Equal("Application last failed to enforce (install/uninstall).", application.EvaluationState);
            Assert.Null(application.Icon);
            Assert.Equal("abc", _client.Applications.GetApplications(includeIcon: true)[0].Icon);
        }

        [Theory]
        [InlineData(CCMApplicationAction.Install)]
        [InlineData(CCMApplicationAction.Uninstall)]
        [InlineData(CCMApplicationAction.Repair)]
        public void Applications_InvokePassesArguments(CCMApplicationAction action)
        {
            _client.Applications.InvokeApplication(action, "app", "2", true, CCMEnforcePreference.AdminSchedule);

            Assert.Equal($"METHOD {Sdk}: CCM_Application.{action}(ID=app, Revision=2, IsMachineTarget=True, EnforcePreference=2u, Priority=High, IsRebootIfNeeded=False)", Assert.Single(_fake.Calls));
        }

        [Fact]
        public void FailureCodes_Throw()
        {
            _fake.OnMethod("Install", Instance(("ReturnValue", 0x87D00001u)));
            _fake.OnMethod("Repair", Instance());

            var error = Assert.Throws<CCMMethodException>(() => _client.Applications.InvokeApplication(CCMApplicationAction.Install, "app", "1", true));
            Assert.Equal(0x87D00001L, error.ReturnValue);
            Assert.Contains("0x87D00001", error.Message);
            Assert.Throws<InvalidOperationException>(() => _client.Applications.InvokeApplication(CCMApplicationAction.Repair, "app", "1", true));
        }

        [Fact]
        public void Packages_FilterAsPowerShellDoes()
        {
            _client.SoftwareDistribution.GetPackages();
            _client.SoftwareDistribution.GetPackages(new[] { "A1", "A2" }, new[] { "it's" }, new[] { "run" });
            _client.SoftwareDistribution.GetTaskSequences(new[] { "A1", "A2" }, new[] { "OSD" });

            Assert.Equal(new[]
            {
                $"QUERY {ActualConfig}: SELECT * FROM CCM_SoftwareDistribution",
                $@"QUERY {ActualConfig}: SELECT * FROM CCM_SoftwareDistribution WHERE PKG_PackageID = 'A1' OR PKG_PackageID = 'A2' OR PKG_Name = 'it\'s' OR PRG_ProgramName = 'run'",
                $"QUERY {ActualConfig}: SELECT * FROM CCM_TaskSequence WHERE PKG_PackageID = 'A1' OR PKG_PackageID = 'A2' OR PKG_Name = 'OSD'"
            }, _fake.Calls);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Advertisements_StartThroughTheirSchedule(bool force)
        {
            _fake.OnQuery("CCM_TaskSequence", Instance(("ADV_AdvertisementID", "ABC20001")));
            _fake.OnQuery("ScheduledMessage", Instance(("ScheduledMessageID", "ABC20001-ABC00001-6F6BCC28")));

            var started = _client.SoftwareDistribution.Invoke(_client.SoftwareDistribution.GetTaskSequences().Single(), force);

            Assert.Equal("ABC20001-ABC00001-6F6BCC28", Assert.Single(started));
            Assert.Contains($"QUERY {ActualConfig}: SELECT ScheduledMessageID FROM CCM_Scheduler_ScheduledMessage WHERE ScheduledMessageID LIKE 'ABC20001%'", _fake.Calls);
            var trigger = string.Format(Trigger, "ABC20001-ABC00001-6F6BCC28");
            Assert.Equal(force ? new[] { "UPDATE ADV_RepeatRunBehavior=RerunAlways, ADV_MandatoryAssignments=True", trigger } : new[] { trigger }, _fake.Actions);
        }

        [Fact]
        public void Advertisements_WithoutAnIdAreNotStarted()
        {
            _fake.OnQuery("CCM_SoftwareDistribution", Instance(("PKG_Name", "x")));
            _fake.OnQuery("ScheduledMessage", Instance(("ScheduledMessageID", "everything")));

            Assert.Throws<ArgumentException>(() => _client.SoftwareDistribution.Invoke(_client.SoftwareDistribution.GetPackages().Single()));
            Assert.Empty(_fake.Actions);
        }

        [Fact]
        public void Updates_QueryAndMap()
        {
            _fake.OnQuery("CCM_SoftwareUpdate", Instance(("ArticleID", "500"), ("ErrorCode", 0x80240022u), ("ComplianceState", 0u), ("EvaluationState", 13u)));

            var update = Assert.Single(_client.SoftwareUpdates.GetSoftwareUpdates());
            _client.SoftwareUpdates.GetSoftwareUpdates(includeDefinitions: true);

            Assert.Equal(("500", 0x80240022L, "NotPresent", "Error"), (update.ArticleID, update.ErrorCode!.Value, update.ComplianceState, update.EvaluationState));
            Assert.Equal(new[]
            {
                $"QUERY {Sdk}: SELECT * FROM CCM_SoftwareUpdate WHERE NOT (Name LIKE '%Definition%' OR Name LIKE 'Security Intelligence Update%') AND ComplianceState = 0",
                $"QUERY {Sdk}: SELECT * FROM CCM_SoftwareUpdate WHERE ComplianceState = 0"
            }, _fake.Calls);
        }

        [Fact]
        public void Updates_InstallPassesTheInstances()
        {
            _fake.OnQuery("CCM_SoftwareUpdate", Instance(("ArticleID", "1")), Instance(("ArticleID", "2")));

            Assert.Equal(2, _client.SoftwareUpdates.InstallUpdates(new[] { "1", "2" }).Count);
            Assert.Equal(new[]
            {
                $"QUERY {Sdk}: SELECT * FROM CCM_SoftwareUpdate WHERE ComplianceState = 0 AND (ArticleID = '1' OR ArticleID = '2')",
                $"METHOD {Sdk}: CCM_SoftwareUpdatesManager.InstallUpdates(CCMUpdates=[2 instances])"
            }, _fake.Calls);
        }

        [Fact]
        public void Updates_InstallNothingForAnEmptySelectionOrNoMatch()
        {
            Assert.Empty(_client.SoftwareUpdates.InstallUpdates());
            Assert.Empty(_fake.Actions);

            _fake.OnQuery("CCM_SoftwareUpdate", Instance(("ArticleID", "1")));
            Assert.Empty(_client.SoftwareUpdates.InstallUpdates(Array.Empty<string>()));
            Assert.Empty(_fake.Actions);
        }

        [Fact]
        public void UpdateGroups_ReadXmlAndCompliance()
        {
            _fake.OnQuery("CCM_UpdateCIAssignment", Instance(
                ("AssignmentID", "{1}"), ("AssignmentName", "SUG"), ("SuppressReboot", 3u),
                ("Reserved1", "<SUMReserved><UserUIExperience>true</UserUIExperience></SUMReserved>"),
                ("AssignedCIs", new[] { "<CI><ID>a</ID></CI>", "<CI><ID>b</ID></CI>" })));
            _fake.OnQuery("CCM_AssignmentCompliance", Instance(("IsCompliant", true)));

            var group = Assert.Single(_client.SoftwareUpdates.GetSoftwareUpdateGroups(new[] { "SUG" }, new[] { "{1}" }));

            Assert.Equal(("true", null, "Workstations and Servers Suppressed", true), (group.UserUIExperience, group.UseBranchCache, group.SuppressReboot, group.AssignmentCompliance));
            Assert.Equal(new[] { "a", "b" }, group.AssignedCIs.Select(ci => ci["ID"]!.InnerText));
            Assert.Equal(new[]
            {
                $"QUERY {ActualConfig}: SELECT * FROM CCM_UpdateCIAssignment WHERE AssignmentName = 'SUG' OR AssignmentID = '{{1}}'",
                @"QUERY root\ccm\softwareupdates\deploymentagent: SELECT IsCompliant FROM CCM_AssignmentCompliance WHERE AssignmentID = '{1}'"
            }, _fake.Calls);
        }

        [Fact]
        public void Baselines_PassOnlyTheArgumentsTheyHave()
        {
            _fake.OnQuery("SMS_DesiredConfiguration", Instance(("DisplayName", "B"), ("Name", "Scope/1"), ("Version", "3"), ("IsMachineTarget", true), ("LastComplianceStatus", 4u)));

            var baseline = Assert.Single(_client.Baselines.GetBaselines(new[] { "B" }));
            _client.Baselines.InvokeBaseline(baseline);

            Assert.Equal("Error", baseline.LastComplianceStatus);
            Assert.Equal(new[]
            {
                @"QUERY root\ccm\dcm: SELECT * FROM SMS_DesiredConfiguration WHERE DisplayName = 'B'",
                @"METHOD root\ccm\dcm: SMS_DesiredConfiguration.TriggerEvaluation(IsMachineTarget=True, Name=Scope/1, Version=3)"
            }, _fake.Calls);
        }

        [Theory]
        [InlineData(CCMClientAction.HardwareInv, "001")]
        [InlineData(CCMClientAction.SoftwareInv, "002")]
        [InlineData(CCMClientAction.UpdateScan, "113")]
        [InlineData(CCMClientAction.UpdateEval, "108")]
        [InlineData(CCMClientAction.MachinePol, "021")]
        [InlineData(CCMClientAction.AppEval, "121")]
        [InlineData(CCMClientAction.DDR, "003")]
        [InlineData(CCMClientAction.RefreshDefaultMP, "023")]
        [InlineData(CCMClientAction.SourceUpdateMessage, "032")]
        [InlineData(CCMClientAction.SendUnsentStateMessage, "111")]
        public void Actions_TriggerTheirSchedule(CCMClientAction action, string id)
        {
            _client.Actions.InvokeAction(action);
            Assert.Equal(string.Format(Trigger, $"{{00000000-0000-0000-0000-000000000{id}}}"), Assert.Single(_fake.Calls));
        }

        [Fact]
        public void Actions_FullInventoryDeletesHistoryFirst()
        {
            _fake.OnQuery("InventoryActionStatus", Instance());
            _client.Actions.InvokeAction(CCMClientAction.FullHardwareInv);

            Assert.Equal(new[] { "DELETE", string.Format(Trigger, "{00000000-0000-0000-0000-000000000001}") }, _fake.Actions);
        }

        [Fact]
        public void Actions_ResetPolicyFlags()
        {
            _client.Actions.ResetPolicy(CCMPolicyReset.Purge);
            _client.Actions.ResetPolicy(CCMPolicyReset.ForceFull);
            Assert.Throws<ArgumentOutOfRangeException>(() => _client.Actions.ResetPolicy((CCMPolicyReset)7));

            Assert.Equal(new[] { @"METHOD root\ccm: SMS_Client.ResetPolicy(uFlags=1u)", @"METHOD root\ccm: SMS_Client.ResetPolicy(uFlags=0u)" }, _fake.Calls);
        }

        [Fact]
        public void Actions_ScheduleHistory()
        {
            _fake.OnQuery("CCM_Scheduler_History", Instance(("ScheduleID", "{00000000-0000-0000-0000-000000000113}")));

            Assert.Equal("Update source policy", Assert.Single(_client.Actions.GetScheduleHistory(new[] { "x" })).Schedule);
            _client.Actions.GetScheduleHistory(new[] { "x", "y%" }, wildcard: true);
            Assert.Equal(new[]
            {
                @"QUERY root\ccm\scheduler: SELECT * FROM CCM_Scheduler_History WHERE ScheduleID = 'x'",
                @"QUERY root\ccm\scheduler: SELECT * FROM CCM_Scheduler_History WHERE ScheduleID LIKE '%x%' OR ScheduleID LIKE 'y%'"
            }, _fake.Calls);
        }

        [Theory]
        [InlineData(@"D:\Folder", @"D:\Folder", @"D:\Folder\ccmcache")]
        [InlineData(@"D:\Folder\CCMCache\", @"D:\Folder", @"D:\Folder\ccmcache")]
        [InlineData(@"D:\ccmcache", @"D:\", @"D:\ccmcache")]
        [InlineData(@"D:\my-ccmcache", @"D:\my-ccmcache", @"D:\my-ccmcache\ccmcache")]
        public void Cache_LocationIsSetThroughCom(string location, string expectedValue, string expectedPath)
        {
            var current = @"C:\Windows\ccmcache";
            _fake.OnQuery("CacheConfig", () =>
            {
                var answer = new[] { Instance(("Location", current)) };
                current = expectedPath;
                return answer;
            });

            Assert.True(_client.Cache.SetCacheLocation(location));
            Assert.Equal($"COM UIResource.UIResourceMgr.GetCacheInfo.Location = {expectedValue}", Assert.Single(_fake.Actions));
            Assert.False(_client.Cache.SetCacheLocation(location));
        }

        [Fact]
        public void Cache_ReportsAChangeThatDidNotHappen()
        {
            _fake.OnQuery("CacheConfig", Instance(("Location", @"C:\Windows\ccmcache"), ("Size", 5120u)));

            Assert.False(_client.Cache.SetCacheSize(5120));
            Assert.Empty(_fake.Actions);
            Assert.Throws<InvalidOperationException>(() => _client.Cache.SetCacheSize(100));
            Assert.Equal("COM UIResource.UIResourceMgr.GetCacheInfo.TotalSize = 100", Assert.Single(_fake.Actions));
            Assert.Throws<InvalidOperationException>(() => _client.Cache.SetCacheLocation(@"D:\"));
            Assert.Throws<ArgumentException>(() => _client.Cache.SetCacheLocation("ccmcache"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _client.Cache.SetCacheSize(0));
        }

        [Theory]
        [InlineData(@"C:\Windows\ccmcache", false)]
        [InlineData(@"C:\\Windows\ccmcache\ccmcache", true)]
        public void Cache_RepairFixesTheLocation(string location, bool broken)
        {
            var current = location;
            _fake.OnQuery("CacheConfig", () => new[] { Instance(("Location", _fake.Actions.Any() ? @"C:\Windows\ccmcache" : current)) });

            Assert.Equal(broken, _client.Cache.RepairCacheLocation());
            Assert.Equal(broken ? new[] { @"COM UIResource.UIResourceMgr.GetCacheInfo.Location = C:\Windows" } : Array.Empty<string>(), _fake.Actions);
        }

        [Fact]
        public void Cache_ContentIsRemovedThroughCom()
        {
            _fake.OnQuery("CacheInfoEx", Instance(("ContentId", "c"), ("CacheID", "{id}")));
            var content = Assert.Single(_client.Cache.GetCacheContent());

            _client.Cache.RemoveCacheContent(content);
            _client.Cache.RemoveCacheContent(content, force: true);
            Assert.Throws<ArgumentException>(() => _client.Cache.RemoveCacheContent(new CCMCacheContent()));
            Assert.Equal(new[]
            {
                "COM UIResource.UIResourceMgr.GetCacheInfo.DeleteCacheElement({id})",
                "COM UIResource.UIResourceMgr.GetCacheInfo.DeleteCacheElementEx({id}, 1)"
            }, _fake.Actions);
        }

        [Fact]
        public void Windows_QueryAndMap()
        {
            var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            _fake.OnQuery("CCM_ServiceWindow", Instance(("StartTime", start.ToLocalTime()), ("Duration", 93600u), ("Type", 4u)));
            _fake.OnQuery("Win32_TimeZone", Instance(("Caption", "UTC")));

            var window = Assert.Single(_client.MaintenanceWindows.GetMaintenanceWindows(CCMWindowType.AllDeployment, CCMWindowType.SoftwareUpdate));
            _client.MaintenanceWindows.GetServiceWindows(CCMWindowType.Program);

            Assert.Equal((start, "1 Day 2 Hours", "Software Update Service Window", "UTC"), (window.StartTime, window.DurationDescription, window.Type, window.TimeZone));
            Assert.Equal($"QUERY {Sdk}: SELECT * FROM CCM_ServiceWindow WHERE Type = 1 OR Type = 4", _fake.Calls[0]);
            Assert.Equal($"QUERY {ActualConfig}: SELECT * FROM CCM_ServiceWindow WHERE ServiceWindowType = 2", _fake.Calls[2]);
        }

        [Theory]
        // Updates: the client's window and setting decide
        [InlineData(CCMWindowType.SoftwareUpdate, false, false, false, true)]
        [InlineData(CCMWindowType.SoftwareUpdate, true, true, false, false)]
        [InlineData(CCMWindowType.SoftwareUpdate, false, true, true, true)]
        // Others: the caller decides
        [InlineData(CCMWindowType.Program, false, false, true, false)]
        [InlineData(CCMWindowType.Program, true, true, false, true)]
        public void Windows_AvailabilityUsesTheRightFallback(CCMWindowType type, bool requested, bool hasUpdateWindow, bool setting, bool expected)
        {
            if (hasUpdateWindow)
            {
                _fake.OnQuery("WHERE Type = 4", Instance(("Duration", 60u)));
            }

            _fake.OnQuery("ServiceWindowManagement", Instance(("ServiceWindowManagement", setting)));
            _fake.OnMethod("GetCurrentWindowAvailableTime", Instance(("WindowAvailableTime", 90u)));
            _fake.OnMethod("IsWindowAvailableNow", Instance(("CanProgramRunNow", true)));

            var result = _client.MaintenanceWindows.TestWindowAvailableNow(type, 30, requested);

            Assert.Equal((true, expected, TimeSpan.FromSeconds(90)), (result.CanProgramRunNow!.Value, result.FallbackToAllProgramsWindow, result.WindowAvailableTime));
            Assert.Equal(new[]
            {
                $"METHOD {Sdk}: CCM_ServiceWindowManager.GetCurrentWindowAvailableTime(FallbackToAllProgramsWindow={expected}, ServiceWindowType={(uint)type}u)",
                $"METHOD {Sdk}: CCM_ServiceWindowManager.IsWindowAvailableNow(FallbackToAllProgramsWindow={expected}, ServiceWindowType={(uint)type}u, MaxRuntime=30u)"
            }, _fake.Actions);
        }

        [Fact]
        public void Site_UsesTheClientComObject()
        {
            _fake.OnMethod("GetAssignedSite", "PS1");
            _fake.OnMethod("IsClientOnInternet", true);

            Assert.Equal("PS1", _client.Site.GetSiteCode());
            Assert.Equal("", _client.Site.GetDnsSuffix());
            Assert.True(_client.Site.IsClientOnInternet());
            Assert.Throws<InvalidOperationException>(() => _client.Site.IsClientAlwaysOnInternet());
            _fake.Calls.Clear();

            _client.Site.SetSiteCode("PS2");
            _client.Site.SetDnsSuffix("contoso.com");
            _client.Site.SetCurrentManagementPoint("mp.contoso.com");
            _client.Site.SetClientAlwaysOnInternet(true);
            Assert.Equal(new[]
            {
                "COM Microsoft.SMS.Client.SetAssignedSite(PS2, 0)",
                "COM Microsoft.SMS.Client.SetDNSSuffix(contoso.com)",
                "COM Microsoft.SMS.Client.SetCurrentManagementPoint(mp.contoso.com, 1)",
                @"WRITE HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CCM\Security: ClientAlwaysOnInternet = 1 DWORD"
            }, _fake.Calls);
        }

        [Fact]
        public void Site_ReadsPointsFromPowerShellsClasses()
        {
            _fake.OnQuery("SMS_Authority", Instance(("CurrentManagementPoint", "mp")));

            Assert.Equal("mp", _client.Site.GetCurrentManagementPoint());
            Assert.Null(_client.Site.GetCurrentSoftwareUpdatePoint());
            Assert.Equal(new[]
            {
                @"QUERY root\ccm: SELECT CurrentManagementPoint FROM SMS_Authority",
                @"QUERY root\ccm\softwareupdates\wuahandler: SELECT ContentLocation FROM CCM_UpdateSource"
            }, _fake.Calls);
        }

        [Fact]
        public void Info_KeepsGoingWhenAPartFails()
        {
            var changed = new DateTime(2026, 1, 2);
            _fake.OnQuery("ClientVersion", Instance(("ClientVersion", "5.0")));
            _fake.OnQuery("ClientIDChangeDate", Instance(("ClientID", "GUID:1"), ("ClientIDChangeDate", changed)));
            _fake.OnQuery("000000000003", Instance(("LastMajorReportVersion", 7u)));
            _fake.OnMethod("GetAssignedSite", new InvalidOperationException("denied"));
            _fake.OnMethod("IsClientOnInternet", false);
            _fake.OnMethod("IsClientAlwaysOnInternet", false);

            var info = _client.Info.GetClientInfo();

            Assert.Equal(("5.0", changed, 7L, false), (info.ClientVersion, info.Guid!.ClientGUIDChangeDate, info.Heartbeat!.LastMajorReportVersion, info.IsClientOnInternet));
            Assert.Null(info.SiteCode);
            Assert.Equal("denied", Assert.Single(info.Errors).Value);
        }

        [Fact]
        public void Info_ThrowsWhenTheClientCannotBeReached()
        {
            _fake.OnQuery("ClientVersion", () => throw new UnauthorizedAccessException());
            Assert.Throws<UnauthorizedAccessException>(() => _client.Info.GetClientInfo());
        }

        [Fact]
        public void Info_ServiceStartupAndUsers()
        {
            var started = new DateTime(2026, 1, 2);
            _fake.OnQuery("Win32_Service", Instance(("State", "Running"), ("ProcessID", 42u)));
            _fake.OnQuery("ProcessID = 42", Instance(("CreationDate", started)));
            _fake.OnQuery("CCM_PrimaryUser", Instance(("User", "a")), Instance(("User", "b")));

            Assert.Equal(started, _client.Info.GetExecStartup()!.StartupTime);
            Assert.Equal(new[] { "a", "b" }, _client.Info.GetPrimaryUsers());
        }

        [Fact]
        public void Info_ProvisioningModeComesFromTheRegistry()
        {
            _fake.Registry["ProvisioningMode"] = "true";
            _fake.Registry["ProvisioningEnabledTime"] = "1767225600";
            _fake.Registry["ProvisioningMaxMinutes"] = 2880u;

            var mode = _client.Info.GetProvisioningMode();
            Assert.Equal(("true", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), 2880L), (mode.ProvisioningMode, mode.ProvisioningEnabledTime!.Value.ToUniversalTime(), mode.ProvisioningMaxMinutes));

            _client.Info.SetProvisioningMode(false);
            _client.Info.SetProvisioningMaxMinutes(60);
            Assert.Throws<ArgumentOutOfRangeException>(() => _client.Info.SetProvisioningMaxMinutes(59));
            Assert.Equal(new[]
            {
                @"METHOD root\ccm: SMS_Client.SetClientProvisioningMode(bEnable=False)",
                @"WRITE HKEY_LOCAL_MACHINE\Software\Microsoft\CCM\CcmExec: ProvisioningMaxMinutes = 60 DWORD"
            }, _fake.Actions);
        }

        [Fact]
        public void Logging_WritesOnlyWhatWasGiven()
        {
            _client.Logging.SetLoggingConfiguration(CCMLogLevel.Verbose, maxHistory: 3);
            Assert.Equal(new[]
            {
                @"WRITE HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CCM\Logging\@Global: LogLevel = 0 DWORD",
                @"WRITE HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CCM\Logging\@Global: LogMaxHistory = 3 DWORD"
            }, _fake.Calls);
        }

        [Theory]
        [InlineData(1, null, true, CCMLogState.Active)]
        [InlineData(5, null, true, CCMLogState.Stale)]
        [InlineData(null, 5, true, CCMLogState.Active)]
        [InlineData(null, 30, true, CCMLogState.Stale)]
        [InlineData(null, 5, false, CCMLogState.NotFound)]
        public void Logging_StaleLogs(int? logHours, int? setupHours, bool fallback, CCMLogState expected)
        {
            _fake.Registry["LogDirectory"] = @"C:\Windows\CCM\Logs";
            _fake.OnQuery("Win32_OperatingSystem", Instance(("WindowsDirectory", @"C:\Windows")));
            CCMInstance[] File(int? hours) => hours == null ? Array.Empty<CCMInstance>() : new[] { Instance(("LastModified", DateTime.Now.AddHours(-hours.Value))) };
            _fake.OnQuery(@"C:\\Windows\\CCM\\Logs\\CcmExec.log", File(logHours));
            _fake.OnQuery(@"C:\\Windows\\ccmsetup\\Logs\\ccmsetup.log", File(setupHours));

            Assert.Equal(expected, _client.Logging.TestLog("CcmExec", TimeSpan.FromHours(3), fallback).State);
        }

        [Fact]
        public void CMTraceLog_FormatsAndRollsOver()
        {
            var time = new DateTimeOffset(2026, 1, 2, 3, 4, 5, 6, TimeSpan.FromHours(-5));
            Assert.StartsWith("<![LOG[hi]LOG]!><time=\"03:04:05.006-300\" date=\"01-02-2026\" component=\"c\" context=\"", CMTraceLog.Format("hi", CCMLogSeverity.Error, "c", time));
            Assert.Contains("+0\" date", CMTraceLog.Format("hi", CCMLogSeverity.Error, "c", time.ToUniversalTime()));

            var folder = Directory.CreateTempSubdirectory();
            try
            {
                var path = Path.Combine(folder.FullName, "a.log");
                foreach (var message in new[] { "1", "2", "3", "4" })
                {
                    CMTraceLog.Write(path, new[] { message }, maxFileSize: 1, logsToKeep: 2);
                }

                string Read(string name) => File.ReadAllText(Path.Combine(folder.FullName, name));
                Assert.Contains("[LOG[4]", Read("a.log"));
                Assert.Contains("[LOG[3]", Read("a_1.lo_"));
                Assert.Contains("[LOG[2]", Read("a_2.lo_"));
                Assert.Equal(3, folder.GetFiles().Length);
            }
            finally
            {
                folder.Delete(true);
            }
        }
    }
}
