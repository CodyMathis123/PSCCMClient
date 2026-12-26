namespace PSCCMClient.Core.Connection
{
    /// <summary>WMI namespaces that the PowerShell module uses.</summary>
    internal static class CCMNamespaces
    {
        public const string Client = @"root\CCM";
        public const string ClientSdk = @"root\CCM\ClientSDK";
        public const string ActualConfig = @"root\CCM\Policy\Machine\ActualConfig";
        public const string Dcm = @"root\ccm\dcm";
        public const string UpdatesDeployment = @"root\ccm\SoftwareUpdates\DeploymentAgent";
        public const string InventoryAgent = @"root\CCM\InvAgt";
        public const string Scheduler = @"root\CCM\Scheduler";
        public const string Cache = @"root\CCM\SoftMgmtAgent";
        public const string Models = @"root\CCM\CIModels";
        public const string UpdateSource = @"root\ccm\SoftwareUpdates\WUAHandler";
        public const string Windows = @"root\cimv2";
    }
}
