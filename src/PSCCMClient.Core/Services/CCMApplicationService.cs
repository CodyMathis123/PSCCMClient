using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>Deployed applications.</summary>
    public sealed class CCMApplicationService
    {
        private static readonly string[] EvaluationStates =
        {
            "No state information is available.",
            "Application is enforced to desired/resolved state.",
            "Application is not required on the client.",
            "Application is available for enforcement (install or uninstall based on resolved state). Content may/may not have been downloaded.",
            "Application last failed to enforce (install/uninstall).",
            "Application is currently waiting for content download to complete.",
            "Application is currently waiting for content download to complete.",
            "Application is currently waiting for its dependencies to download.",
            "Application is currently waiting for a service (maintenance) window.",
            "Application is currently waiting for a previously pending reboot.",
            "Application is currently waiting for serialized enforcement.",
            "Application is currently enforcing dependencies.",
            "Application is currently enforcing.",
            "Application install/uninstall enforced and soft reboot is pending.",
            "Application installed/uninstalled and hard reboot is pending.",
            "Update is available but pending installation.",
            "Application failed to evaluate.",
            "Application is currently waiting for an active user session to enforce.",
            "Application is currently waiting for all users to logoff.",
            "Application is currently waiting for a user logon.",
            "Application in progress, waiting for retry.",
            "Application is waiting for presentation mode to be switched off.",
            "Application is pre-downloading content (downloading outside of install job).",
            "Application is pre-downloading dependent content (downloading outside of install job).",
            "Application download failed (downloading during install job).",
            "Application pre-downloading failed (downloading outside of install job).",
            "Download success (downloading during install job).",
            "Post-enforce evaluation.",
            "Waiting for network connectivity.",
        };

        private readonly ICCMConnection _connection;

        public CCMApplicationService(ICCMConnection connection) => _connection = connection;

        /// <summary>
        /// Gets applications whose name or ID is exactly one of the given ones (ignoring case), or all without filters.
        /// </summary>
        public IReadOnlyList<CCMApplication> GetApplications(IEnumerable<string>? names = null, IEnumerable<string>? ids = null, bool includeIcon = false)
        {
            var nameFilter = names == null ? null : new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
            var idFilter = ids == null ? null : new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);

            // CCM_Application does not support WHERE clauses, so filter here
            return _connection.Query(CCMNamespaces.ClientSdk, "SELECT * FROM CCM_Application")
                .Where(a => (nameFilter == null && idFilter == null)
                    || nameFilter?.Contains(a.GetString("Name") ?? "") == true
                    || idFilter?.Contains(a.GetString("Id") ?? "") == true)
                .Select(a => Map(a, includeIcon))
                .ToList();
        }

        /// <summary>
        /// Asks the client to install, uninstall or repair an application. Returns once the client has accepted the
        /// request, not when it is finished. Throws <see cref="CCMMethodException"/> if the client refuses it.
        /// </summary>
        public void InvokeApplication(
            CCMApplicationAction action,
            string id,
            string revision,
            bool isMachineTarget,
            CCMEnforcePreference enforcePreference = CCMEnforcePreference.Immediate,
            CCMApplicationPriority priority = CCMApplicationPriority.High,
            bool isRebootIfNeeded = false)
        {
            var result = _connection.InvokeMethod(CCMNamespaces.ClientSdk, "CCM_Application", action.ToString(), new Dictionary<string, object?>
            {
                ["ID"] = id,
                ["Revision"] = revision,
                ["IsMachineTarget"] = isMachineTarget,
                ["EnforcePreference"] = (uint)enforcePreference,
                ["Priority"] = priority.ToString(),
                ["IsRebootIfNeeded"] = isRebootIfNeeded
            });
            CCMMethodException.ThrowIfFailed($"CCM_Application.{action}", result);
        }

        private CCMApplication Map(CCMInstance source, bool includeIcon) => new CCMApplication
        {
            ComputerName = _connection.ComputerName,
            Name = source.GetString("Name"),
            FullName = source.GetString("FullName"),
            SoftwareVersion = source.GetString("SoftwareVersion"),
            Publisher = source.GetString("Publisher"),
            Description = source.GetString("Description"),
            Id = source.GetString("Id"),
            Revision = source.GetString("Revision"),
            ErrorCode = source.GetInteger("ErrorCode"),
            AllowedActions = source.GetStrings("AllowedActions"),
            ResolvedState = source.GetString("ResolvedState"),
            InstallState = source.GetString("InstallState"),
            ApplicabilityState = source.GetString("ApplicabilityState"),
            ConfigureState = source.GetString("ConfigureState"),
            LastEvalTime = source.GetDate("LastEvalTime"),
            LastInstallTime = source.GetDate("LastInstallTime"),
            StartTime = source.GetDate("StartTime"),
            Deadline = source.GetDate("Deadline"),
            NextUserScheduledTime = source.GetDate("NextUserScheduledTime"),
            IsMachineTarget = source.GetBoolean("IsMachineTarget"),
            IsPreflightOnly = source.GetBoolean("IsPreflightOnly"),
            NotifyUser = source.GetBoolean("NotifyUser"),
            UserUIExperience = source.GetBoolean("UserUIExperience"),
            OverrideServiceWindow = source.GetBoolean("OverrideServiceWindow"),
            RebootOutsideServiceWindow = source.GetBoolean("RebootOutsideServiceWindow"),
            AppDTs = source.Get("AppDTs"),
            ContentSize = source.GetInteger("ContentSize"),
            DeploymentReport = source.Get("DeploymentReport"),
            EnforcePreference = source.Get("EnforcePreference"),
            EstimatedInstallTime = source.Get("EstimatedInstallTime"),
            FileTypes = source.Get("FileTypes"),
            HighImpactDeployment = source.GetBoolean("HighImpactDeployment"),
            InformativeUrl = source.GetString("InformativeUrl"),
            InProgressActions = source.Get("InProgressActions"),
            PercentComplete = source.GetInteger("PercentComplete"),
            ReleaseDate = source.GetDate("ReleaseDate"),
            SupersessionState = source.GetString("SupersessionState"),
            Type = source.Get("Type"),
            EvaluationState = CCMStates.Describe(source.GetInteger("EvaluationState"), EvaluationStates),
            Icon = includeIcon ? source.GetString("Icon") : null
        };
    }
}
