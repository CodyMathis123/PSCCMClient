using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>
    /// Deployed packages and task sequences. The client treats both as advertisements: they are read from machine
    /// policy and started by triggering their schedule.
    /// </summary>
    public sealed class CCMSoftwareDistributionService
    {
        private readonly ICCMConnection _connection;
        private readonly CCMClientActionService _actions;

        public CCMSoftwareDistributionService(ICCMConnection connection)
        {
            _connection = connection;
            _actions = new CCMClientActionService(connection);
        }

        /// <summary>Gets package programs that match any of the given values exactly, or all without filters.</summary>
        public IReadOnlyList<CCMAdvertisement> GetPackages(IEnumerable<string>? packageIds = null, IEnumerable<string>? packageNames = null, IEnumerable<string>? programNames = null) =>
            Get("CCM_SoftwareDistribution", ("PKG_PackageID", packageIds), ("PKG_Name", packageNames), ("PRG_ProgramName", programNames));

        /// <summary>Gets task sequences that match any of the given values exactly, or all without filters.</summary>
        public IReadOnlyList<CCMAdvertisement> GetTaskSequences(IEnumerable<string>? packageIds = null, IEnumerable<string>? names = null) =>
            Get("CCM_TaskSequence", ("PKG_PackageID", packageIds), ("PKG_Name", names));

        /// <summary>
        /// Starts a package program or task sequence, and returns the schedule IDs that were triggered. An empty list
        /// means that the client has no schedule for it, so nothing was started.
        /// </summary>
        /// <param name="advertisement">What to start.</param>
        /// <param name="force">Changes the local policy so that it runs even if it already ran.</param>
        public IReadOnlyList<string> Invoke(CCMAdvertisement advertisement, bool force = false)
        {
            // Without this check the LIKE below would match every schedule on the client
            if (string.IsNullOrWhiteSpace(advertisement.AdvertisementID))
            {
                throw new ArgumentException($"'{advertisement.Name}' has no advertisement ID.", nameof(advertisement));
            }

            if (force)
            {
                _connection.Update(advertisement.Instance, new Dictionary<string, object?>
                {
                    ["ADV_RepeatRunBehavior"] = "RerunAlways",
                    ["ADV_MandatoryAssignments"] = true
                });
            }

            var scheduleIds = _connection
                .Query(CCMNamespaces.ActualConfig, "SELECT ScheduledMessageID FROM CCM_Scheduler_ScheduledMessage WHERE ScheduledMessageID LIKE " + Wql.StartsWith(advertisement.AdvertisementID!))
                .Select(m => m.GetString("ScheduledMessageID")!)
                .ToList();
            foreach (var scheduleId in scheduleIds)
            {
                _actions.TriggerSchedule(scheduleId);
            }

            return scheduleIds;
        }

        private IReadOnlyList<CCMAdvertisement> Get(string className, params (string, IEnumerable<string>?)[] filters) =>
            _connection.Query(CCMNamespaces.ActualConfig, $"SELECT * FROM {className}{Wql.WhereAny(filters)}")
                .Select(i => new CCMAdvertisement(_connection.ComputerName, i))
                .ToList();
    }
}
