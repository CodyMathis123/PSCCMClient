using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Configuration baselines.</summary>
    public sealed class CCMBaselineService
    {
        private static readonly string?[] ComplianceStates = { "Non-Compliant", "Compliant", "Compliance State Unknown", null, "Error" };

        /// <summary>Arguments of TriggerEvaluation, copied from the baseline. Not every baseline has all of them.</summary>
        private static readonly string[] EvaluationArguments = { "IsEnforced", "IsMachineTarget", "Name", "PolicyType", "Version" };

        private readonly ICCMConnection _connection;

        public CCMBaselineService(ICCMConnection connection) => _connection = connection;

        /// <summary>Gets baselines whose display name is exactly one of the given ones, or all without names.</summary>
        public IReadOnlyList<CCMBaseline> GetBaselines(IEnumerable<string>? names = null) =>
            _connection.Query(CCMNamespaces.Dcm, "SELECT * FROM SMS_DesiredConfiguration" + Wql.WhereAny(("DisplayName", names)))
                .Select(source => new CCMBaseline
                {
                    ComputerName = _connection.ComputerName,
                    BaselineName = source.GetString("DisplayName"),
                    Version = source.GetString("Version"),
                    LastComplianceStatus = CCMStates.Describe(source.GetInteger("LastComplianceStatus"), ComplianceStates),
                    LastEvalTime = source.GetDate("LastEvalTime"),
                    Instance = source
                })
                .ToList();

        /// <summary>
        /// Starts the evaluation of a baseline from <see cref="GetBaselines"/>. Throws
        /// <see cref="CCMMethodException"/> if the client refuses it.
        /// </summary>
        public void InvokeBaseline(CCMBaseline baseline)
        {
            var source = baseline.Instance ?? throw new ArgumentException("The baseline does not come from GetBaselines.", nameof(baseline));
            var arguments = EvaluationArguments.Where(source.Has).ToDictionary(name => name, source.Get);
            CCMMethodException.ThrowIfFailed("SMS_DesiredConfiguration.TriggerEvaluation",
                _connection.InvokeMethod(CCMNamespaces.Dcm, "SMS_DesiredConfiguration", "TriggerEvaluation", arguments));
        }
    }
}
