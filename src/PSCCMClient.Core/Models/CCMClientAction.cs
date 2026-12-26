namespace PSCCMClient.Core.Models
{
    /// <summary>Client actions, named as in Invoke-CCMClientAction.</summary>
    public enum CCMClientAction
    {
        HardwareInv,
        FullHardwareInv,
        SoftwareInv,
        UpdateScan,
        UpdateEval,
        MachinePol,
        AppEval,
        DDR,
        RefreshDefaultMP,
        SourceUpdateMessage,
        SendUnsentStateMessage
    }

    /// <summary>How to reset policy. The numbers are what the client expects.</summary>
    public enum CCMPolicyReset : uint
    {
        /// <summary>Requests full policy.</summary>
        ForceFull = 0,

        /// <summary>Deletes all policy first.</summary>
        Purge = 1
    }
}
