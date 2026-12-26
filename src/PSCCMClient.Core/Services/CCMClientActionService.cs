using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Schedules and policy.</summary>
    public sealed class CCMClientActionService
    {
        private const string HardwareInventoryId = "{00000000-0000-0000-0000-000000000001}";

        /// <summary>IDs of the built-in schedules by name, as in Get-CCMLastScheduleTrigger.</summary>
        public static readonly IReadOnlyDictionary<string, string> Schedules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Hardware Inventory"] = "{00000000-0000-0000-0000-000000000001}",
            ["Software Inventory"] = "{00000000-0000-0000-0000-000000000002}",
            ["Discovery Inventory"] = "{00000000-0000-0000-0000-000000000003}",
            ["File Collection"] = "{00000000-0000-0000-0000-000000000010}",
            ["IDMIF Collection"] = "{00000000-0000-0000-0000-000000000011}",
            ["Request Machine Assignments"] = "{00000000-0000-0000-0000-000000000021}",
            ["Evaluate Machine Policies"] = "{00000000-0000-0000-0000-000000000022}",
            ["Refresh Default MP Task"] = "{00000000-0000-0000-0000-000000000023}",
            ["LS (Location Service) Refresh Locations Task"] = "{00000000-0000-0000-0000-000000000024}",
            ["LS Timeout Refresh Task"] = "{00000000-0000-0000-0000-000000000025}",
            ["Policy Agent Request Assignment (User)"] = "{00000000-0000-0000-0000-000000000026}",
            ["Policy Agent Evaluate Assignment (User)"] = "{00000000-0000-0000-0000-000000000027}",
            ["Software Metering Generating Usage Report"] = "{00000000-0000-0000-0000-000000000031}",
            ["Source Update Message"] = "{00000000-0000-0000-0000-000000000032}",
            ["Clearing proxy settings cache"] = "{00000000-0000-0000-0000-000000000037}",
            ["Machine Policy Agent Cleanup"] = "{00000000-0000-0000-0000-000000000040}",
            ["User Policy Agent Cleanup"] = "{00000000-0000-0000-0000-000000000041}",
            ["Policy Agent Validate Machine Policy / Assignment"] = "{00000000-0000-0000-0000-000000000042}",
            ["Policy Agent Validate User Policy / Assignment"] = "{00000000-0000-0000-0000-000000000043}",
            ["Retrying/Refreshing certificates in AD on MP"] = "{00000000-0000-0000-0000-000000000051}",
            ["Peer DP Status reporting"] = "{00000000-0000-0000-0000-000000000061}",
            ["Peer DP Pending package check schedule"] = "{00000000-0000-0000-0000-000000000062}",
            ["SUM Updates install schedule"] = "{00000000-0000-0000-0000-000000000063}",
            ["Hardware Inventory Collection Cycle"] = "{00000000-0000-0000-0000-000000000101}",
            ["Software Inventory Collection Cycle"] = "{00000000-0000-0000-0000-000000000102}",
            ["Discovery Data Collection Cycle"] = "{00000000-0000-0000-0000-000000000103}",
            ["File Collection Cycle"] = "{00000000-0000-0000-0000-000000000104}",
            ["IDMIF Collection Cycle"] = "{00000000-0000-0000-0000-000000000105}",
            ["Software Metering Usage Report Cycle"] = "{00000000-0000-0000-0000-000000000106}",
            ["Windows Installer Source List Update Cycle"] = "{00000000-0000-0000-0000-000000000107}",
            ["Software Updates Policy Action Software Updates Assignments Evaluation Cycle"] = "{00000000-0000-0000-0000-000000000108}",
            ["PDP Maintenance Policy Branch Distribution Point Maintenance Task"] = "{00000000-0000-0000-0000-000000000109}",
            ["DCM policy"] = "{00000000-0000-0000-0000-000000000110}",
            ["Send Unsent State Message"] = "{00000000-0000-0000-0000-000000000111}",
            ["State System policy cache cleanout"] = "{00000000-0000-0000-0000-000000000112}",
            ["Update source policy"] = "{00000000-0000-0000-0000-000000000113}",
            ["Update Store Policy"] = "{00000000-0000-0000-0000-000000000114}",
            ["State system policy bulk send high"] = "{00000000-0000-0000-0000-000000000115}",
            ["State system policy bulk send low"] = "{00000000-0000-0000-0000-000000000116}",
            ["Application manager policy action"] = "{00000000-0000-0000-0000-000000000121}",
            ["Application manager user policy action"] = "{00000000-0000-0000-0000-000000000122}",
            ["Application manager global evaluation action"] = "{00000000-0000-0000-0000-000000000123}",
            ["Power management start summarizer"] = "{00000000-0000-0000-0000-000000000131}",
            ["Endpoint deployment reevaluate"] = "{00000000-0000-0000-0000-000000000221}",
            ["Endpoint AM policy reevaluate"] = "{00000000-0000-0000-0000-000000000222}",
            ["External event detection"] = "{00000000-0000-0000-0000-000000000223}",
        };

        private static readonly Dictionary<CCMClientAction, string> ActionIds = new Dictionary<CCMClientAction, string>
        {
            [CCMClientAction.HardwareInv] = HardwareInventoryId,
            [CCMClientAction.FullHardwareInv] = HardwareInventoryId,
            [CCMClientAction.SoftwareInv] = "{00000000-0000-0000-0000-000000000002}",
            [CCMClientAction.UpdateScan] = "{00000000-0000-0000-0000-000000000113}",
            [CCMClientAction.UpdateEval] = "{00000000-0000-0000-0000-000000000108}",
            [CCMClientAction.MachinePol] = "{00000000-0000-0000-0000-000000000021}",
            [CCMClientAction.AppEval] = "{00000000-0000-0000-0000-000000000121}",
            [CCMClientAction.DDR] = "{00000000-0000-0000-0000-000000000003}",
            [CCMClientAction.RefreshDefaultMP] = "{00000000-0000-0000-0000-000000000023}",
            [CCMClientAction.SourceUpdateMessage] = "{00000000-0000-0000-0000-000000000032}",
            [CCMClientAction.SendUnsentStateMessage] = "{00000000-0000-0000-0000-000000000111}"
        };

        private readonly ICCMConnection _connection;

        public CCMClientActionService(ICCMConnection connection) => _connection = connection;

        /// <summary>Starts a client action. The client reports no result; not throwing means that it was accepted.</summary>
        public void InvokeAction(CCMClientAction action)
        {
            if (!ActionIds.TryGetValue(action, out var scheduleId))
            {
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown client action.");
            }

            if (action == CCMClientAction.FullHardwareInv)
            {
                // Without its history the client sends a full inventory. If this fails it would send a delta, so let it throw
                foreach (var history in _connection.Query(CCMNamespaces.InventoryAgent,
                    "SELECT * FROM InventoryActionStatus WHERE InventoryActionID = " + Wql.Quote(HardwareInventoryId)))
                {
                    _connection.Delete(history);
                }
            }

            TriggerSchedule(scheduleId);
        }

        /// <summary>Triggers a schedule by ID: a GUID in braces, or a scheduled message ID of a deployment.</summary>
        public void TriggerSchedule(string scheduleId)
        {
            if (string.IsNullOrWhiteSpace(scheduleId))
            {
                throw new ArgumentException("The schedule ID is empty.", nameof(scheduleId));
            }

            _connection.InvokeMethod(CCMNamespaces.Client, "SMS_Client", "TriggerSchedule", new Dictionary<string, object?> { ["sScheduleID"] = scheduleId });
        }

        /// <summary>Resets policy.</summary>
        public void ResetPolicy(CCMPolicyReset reset)
        {
            if (!Enum.IsDefined(typeof(CCMPolicyReset), reset))
            {
                throw new ArgumentOutOfRangeException(nameof(reset), reset, "Unknown reset type.");
            }

            _connection.InvokeMethod(CCMNamespaces.Client, "SMS_Client", "ResetPolicy", new Dictionary<string, object?> { ["uFlags"] = (uint)reset });
        }

        /// <summary>
        /// Gets when schedules last ran. With <paramref name="wildcard"/>, IDs may contain %; IDs without % match
        /// anywhere in the schedule ID.
        /// </summary>
        public IReadOnlyList<CCMScheduleHistory> GetScheduleHistory(IEnumerable<string> scheduleIds, bool wildcard = false)
        {
            var ids = scheduleIds.ToList();
            if (ids.Count == 0)
            {
                return Array.Empty<CCMScheduleHistory>();
            }

            var where = wildcard
                ? " WHERE " + string.Join(" OR ", ids.Select(id => "ScheduleID LIKE " + Wql.Quote(id.Contains("%") ? id : $"%{id}%")))
                : Wql.WhereAny(("ScheduleID", ids));
            return _connection.Query(CCMNamespaces.Scheduler, "SELECT * FROM CCM_Scheduler_History" + where)
                .Select(source => new CCMScheduleHistory
                {
                    ComputerName = _connection.ComputerName,
                    ScheduleID = source.GetString("ScheduleID"),
                    Schedule = Schedules.FirstOrDefault(s => string.Equals(s.Value, source.GetString("ScheduleID"), StringComparison.OrdinalIgnoreCase)).Key,
                    UserSID = source.GetString("UserSID"),
                    FirstEvalTime = source.GetDate("FirstEvalTime"),
                    ActivationMessageSent = source.Get("ActivationMessageSent"),
                    ActivationMessageSentIsGMT = source.GetBoolean("ActivationMessageSentIsGMT"),
                    ExpirationMessageSent = source.Get("ExpirationMessageSent"),
                    ExpirationMessageSentIsGMT = source.GetBoolean("ExpirationMessageSentIsGMT"),
                    LastTriggerTime = source.GetDate("LastTriggerTime"),
                    TriggerState = source.GetString("TriggerState")
                })
                .ToList();
        }
    }
}
