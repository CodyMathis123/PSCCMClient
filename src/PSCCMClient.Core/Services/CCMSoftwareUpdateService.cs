using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Software updates, update groups and their client settings.</summary>
    public sealed class CCMSoftwareUpdateService
    {
        private static readonly string[] EvaluationStates =
        {
            "None",
            "Available",
            "Submitted",
            "Detecting",
            "PreDownload",
            "Downloading",
            "WaitInstall",
            "Installing",
            "PendingSoftReboot",
            "PendingHardReboot",
            "WaitReboot",
            "Verifying",
            "InstallComplete",
            "Error",
            "WaitServiceWindow",
            "WaitUserLogon",
            "WaitUserLogoff",
            "WaitJobUserLogon",
            "WaitUserReconnect",
            "PendingUserLogoff",
            "PendingUpdate",
            "WaitingRetry",
            "WaitPresModeOff",
            "WaitForOrchestration",
        };

        private static readonly string[] ComplianceStates =
        {
            "NotPresent",
            "Present",
            "PresenceUnknown/NotApplicable",
            "EvaluationError",
            "NotEvaluated",
            "NotUpdated",
            "NotConfigured",
        };

        private static readonly string[] SuppressReboot =
        {
            "Not Suppressed",
            "Workstations Suppressed",
            "Servers Suppressed",
            "Workstations and Servers Suppressed",
        };

        private readonly ICCMConnection _connection;

        public CCMSoftwareUpdateService(ICCMConnection connection) => _connection = connection;

        /// <summary>Gets missing updates.</summary>
        /// <param name="includeDefinitions">Includes antimalware definition updates.</param>
        public IReadOnlyList<CCMSoftwareUpdate> GetSoftwareUpdates(bool includeDefinitions = false)
        {
            var filter = includeDefinitions
                ? "ComplianceState = 0"
                : "NOT (Name LIKE '%Definition%' OR Name LIKE 'Security Intelligence Update%') AND ComplianceState = 0";
            return _connection.Query(CCMNamespaces.ClientSdk, "SELECT * FROM CCM_SoftwareUpdate WHERE " + filter).Select(MapUpdate).ToList();
        }

        /// <summary>
        /// Starts installing missing updates, all of them or those with the given article IDs. Returns the updates that
        /// were passed to the client; an empty list means that there was nothing to install.
        /// </summary>
        public IReadOnlyList<CCMSoftwareUpdate> InstallUpdates(IEnumerable<string>? articleIds = null)
        {
            var ids = articleIds?.ToList();
            if (ids != null && ids.Count == 0)
            {
                // Do not let an empty selection mean "everything"
                return Array.Empty<CCMSoftwareUpdate>();
            }

            var query = "SELECT * FROM CCM_SoftwareUpdate WHERE ComplianceState = 0";
            if (ids != null)
            {
                query += $" AND ({string.Join(" OR ", ids.Select(id => "ArticleID = " + Wql.Quote(id)))})";
            }

            var updates = _connection.Query(CCMNamespaces.ClientSdk, query);
            if (updates.Count > 0)
            {
                var result = _connection.InvokeMethod(CCMNamespaces.ClientSdk, "CCM_SoftwareUpdatesManager", "InstallUpdates",
                    new Dictionary<string, object?> { ["CCMUpdates"] = updates });
                CCMMethodException.ThrowIfFailed("CCM_SoftwareUpdatesManager.InstallUpdates", result);
            }

            return updates.Select(MapUpdate).ToList();
        }

        /// <summary>Gets deployed update groups that match any of the given values exactly, or all without filters.</summary>
        public IReadOnlyList<CCMSoftwareUpdateGroup> GetSoftwareUpdateGroups(IEnumerable<string>? assignmentNames = null, IEnumerable<string>? assignmentIds = null) =>
            _connection.Query(CCMNamespaces.ActualConfig,
                    "SELECT * FROM CCM_UpdateCIAssignment" + Wql.WhereAny(("AssignmentName", assignmentNames), ("AssignmentID", assignmentIds)))
                .Select(MapGroup)
                .ToList();

        /// <summary>Gets the client settings. Normally one, empty when the client has none.</summary>
        public IReadOnlyList<CCMSoftwareUpdateSettings> GetSoftwareUpdateSettings() =>
            _connection.Query(CCMNamespaces.ActualConfig, "SELECT * FROM CCM_SoftwareUpdatesClientConfig").Select(MapSettings).ToList();

        private CCMSoftwareUpdate MapUpdate(CCMInstance source) => new CCMSoftwareUpdate
        {
            ComputerName = _connection.ComputerName,
            ArticleID = source.GetString("ArticleID"),
            BulletinID = source.GetString("BulletinID"),
            ContentSize = source.GetInteger("ContentSize"),
            Deadline = source.GetDate("Deadline"),
            Description = source.GetString("Description"),
            ErrorCode = source.GetInteger("ErrorCode"),
            ExclusiveUpdate = source.GetBoolean("ExclusiveUpdate"),
            FullName = source.GetString("FullName"),
            IsUpgrade = source.GetBoolean("IsUpgrade"),
            MaxExecutionTime = source.GetInteger("MaxExecutionTime"),
            Name = source.GetString("Name"),
            NextUserScheduledTime = source.GetDate("NextUserScheduledTime"),
            NotifyUser = source.GetBoolean("NotifyUser"),
            OverrideServiceWindows = source.GetBoolean("OverrideServiceWindows"),
            PercentComplete = source.GetInteger("PercentComplete"),
            Publisher = source.GetString("Publisher"),
            RebootOutsideServiceWindows = source.GetBoolean("RebootOutsideServiceWindows"),
            RestartDeadline = source.GetDate("RestartDeadline"),
            StartTime = source.GetDate("StartTime"),
            UpdateID = source.GetString("UpdateID"),
            URL = source.GetString("URL"),
            UserUIExperience = source.GetBoolean("UserUIExperience"),
            ComplianceState = CCMStates.Describe(source.GetInteger("ComplianceState"), ComplianceStates),
            EvaluationState = CCMStates.Describe(source.GetInteger("EvaluationState"), EvaluationStates)
        };

        private CCMSoftwareUpdateGroup MapGroup(CCMInstance source)
        {
            var compliance = _connection.Query(CCMNamespaces.UpdatesDeployment,
                "SELECT IsCompliant FROM CCM_AssignmentCompliance WHERE AssignmentID = " + Wql.Quote(source.GetString("AssignmentID") ?? ""));
            var reserved = source.GetString("Reserved1") is string xml && xml.Length > 0 ? ParseXml(xml)["SUMReserved"] : null;
            return new CCMSoftwareUpdateGroup
            {
                ComputerName = _connection.ComputerName,
                AssignmentName = source.GetString("AssignmentName"),
                StartTime = source.GetDate("StartTime"),
                EnforcementDeadline = source.GetDate("EnforcementDeadline"),
                UseGMTTimes = source.Get("UseGMTTimes"),
                NotifyUser = source.Get("NotifyUser"),
                OverrideServiceWindows = source.Get("OverrideServiceWindows"),
                RebootOutsideOfServiceWindows = source.Get("RebootOutsideOfServiceWindows"),
                WoLEnabled = source.Get("WoLEnabled"),
                AssignmentAction = source.Get("AssignmentAction"),
                AssignmentFlags = source.Get("AssignmentFlags"),
                AssignmentID = source.GetString("AssignmentID"),
                ConfigurationFlags = source.Get("ConfigurationFlags"),
                DesiredConfigType = source.Get("DesiredConfigType"),
                DisableMomAlerts = source.Get("DisableMomAlerts"),
                DPLocality = source.Get("DPLocality"),
                ExpirationTime = source.GetDate("ExpirationTime"),
                LogComplianceToWinEvent = source.Get("LogComplianceToWinEvent"),
                NonComplianceCriticality = source.Get("NonComplianceCriticality"),
                PersistOnWriteFilterDevices = source.Get("PersistOnWriteFilterDevices"),
                RaiseMomAlertsOnFailure = source.Get("RaiseMomAlertsOnFailure"),
                SendDetailedNonComplianceStatus = source.Get("SendDetailedNonComplianceStatus"),
                SettingTypes = source.Get("SettingTypes"),
                SoftDeadlineEnabled = source.Get("SoftDeadlineEnabled"),
                StateMessagePriority = source.Get("StateMessagePriority"),
                UpdateDeadline = source.GetDate("UpdateDeadline"),
                UseSiteEvaluation = source.Get("UseSiteEvaluation"),
                Reserved2 = source.Get("Reserved2"),
                Reserved3 = source.Get("Reserved3"),
                Reserved4 = source.Get("Reserved4"),
                UserUIExperience = reserved?["UserUIExperience"]?.InnerText,
                StateMessageVerbosity = reserved?["StateMessageVerbosity"]?.InnerText,
                LimitStateMessageVerbosity = reserved?["LimitStateMessageVerbosity"]?.InnerText,
                UseBranchCache = reserved?["UseBranchCache"]?.InnerText,
                RequirePostRebootFullScan = reserved?["RequirePostRebootFullScan"]?.InnerText,
                AssignmentCompliance = compliance.FirstOrDefault()?.GetBoolean("IsCompliant"),
                SuppressReboot = CCMStates.Describe(source.GetInteger("SuppressReboot"), SuppressReboot),
                AssignedCIs = (source.GetStrings("AssignedCIs") ?? Array.Empty<string>())
                    .Select(ci => ParseXml(ci)["CI"] ?? throw new XmlException("AssignedCIs entry without a CI element."))
                    .ToList()
            };
        }

        private CCMSoftwareUpdateSettings MapSettings(CCMInstance source) => new CCMSoftwareUpdateSettings
        {
            ComputerName = _connection.ComputerName,
            ComponentName = source.GetString("ComponentName"),
            Enabled = source.Get("Enabled"),
            WUfBEnabled = source.Get("WUfBEnabled"),
            EnableThirdPartyUpdates = source.Get("EnableThirdPartyUpdates"),
            EnableExpressUpdates = source.Get("EnableExpressUpdates"),
            ServiceWindowManagement = source.Get("ServiceWindowManagement"),
            ReminderInterval = source.Get("ReminderInterval"),
            DayReminderInterval = source.Get("DayReminderInterval"),
            HourReminderInterval = source.Get("HourReminderInterval"),
            AssignmentBatchingTimeout = source.Get("AssignmentBatchingTimeout"),
            BrandingSubTitle = source.GetString("BrandingSubTitle"),
            BrandingTitle = source.GetString("BrandingTitle"),
            ContentDownloadTimeout = source.Get("ContentDownloadTimeout"),
            ContentLocationTimeout = source.Get("ContentLocationTimeout"),
            DynamicUpdateOption = source.Get("DynamicUpdateOption"),
            ExpressUpdatesPort = source.Get("ExpressUpdatesPort"),
            ExpressVersion = source.Get("ExpressVersion"),
            GroupPolicyNotificationTimeout = source.Get("GroupPolicyNotificationTimeout"),
            MaxScanRetryCount = source.Get("MaxScanRetryCount"),
            NEOPriorityOption = source.Get("NEOPriorityOption"),
            PerDPInactivityTimeout = source.Get("PerDPInactivityTimeout"),
            ScanRetryDelay = source.Get("ScanRetryDelay"),
            SiteSettingsKey = source.Get("SiteSettingsKey"),
            TotalInactivityTimeout = source.Get("TotalInactivityTimeout"),
            UserJobPerDPInactivityTimeout = source.Get("UserJobPerDPInactivityTimeout"),
            UserJobTotalInactivityTimeout = source.Get("UserJobTotalInactivityTimeout"),
            WSUSLocationTimeout = source.Get("WSUSLocationTimeout"),
            Reserved1 = source.Get("Reserved1"),
            Reserved2 = source.Get("Reserved2"),
            Reserved3 = source.Get("Reserved3")
        };

        private static XmlDocument ParseXml(string xml)
        {
            // No resolver: the text comes from another machine and must not load external entities
            var document = new XmlDocument { XmlResolver = null };
            document.LoadXml(xml);
            return document;
        }
    }
}
