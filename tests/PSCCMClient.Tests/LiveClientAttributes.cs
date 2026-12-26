using System;
using Xunit;

namespace PSCCMClient.Tests
{
    /// <summary>
    /// Decides whether tests that talk to a real ConfigMgr client may run.
    /// PSCCM_LIVE_TESTS=1 enables read-only live tests. PSCCM_LIVE_MUTATING=1 (in addition) enables
    /// tests that change client state: policy reset/purge, inventory triggers, installs, settings.
    /// </summary>
    internal static class LiveClient
    {
        private static bool IsSet(string name) => Environment.GetEnvironmentVariable(name) == "1";

        internal static string? ReadSkipReason =>
            !OperatingSystem.IsWindows() ? "Requires Windows with a ConfigMgr client"
            : !IsSet("PSCCM_LIVE_TESTS") ? "Set PSCCM_LIVE_TESTS=1 on a machine with a ConfigMgr client"
            : null;

        internal static string? MutatingSkipReason =>
            ReadSkipReason ?? (IsSet("PSCCM_LIVE_MUTATING")
                ? null
                : "Changes ConfigMgr client state. Set PSCCM_LIVE_MUTATING=1 on a disposable client");
    }

    /// <summary>Test that needs Windows but no ConfigMgr client. Runs in CI, so it must clean up after itself.</summary>
    public sealed class WindowsFactAttribute : FactAttribute
    {
        public WindowsFactAttribute() { Skip = OperatingSystem.IsWindows() ? null : "Requires Windows"; }
    }

    /// <summary>Read-only test against a real client.</summary>
    public sealed class LiveFactAttribute : FactAttribute
    {
        public LiveFactAttribute() { Skip = LiveClient.ReadSkipReason; }
    }

    /// <summary>Read-only theory against a real client.</summary>
    public sealed class LiveTheoryAttribute : TheoryAttribute
    {
        public LiveTheoryAttribute() { Skip = LiveClient.ReadSkipReason; }
    }

    /// <summary>Test that changes the state of a real client.</summary>
    public sealed class LiveMutatingFactAttribute : FactAttribute
    {
        public LiveMutatingFactAttribute() { Skip = LiveClient.MutatingSkipReason; }
    }

    /// <summary>Theory that changes the state of a real client.</summary>
    public sealed class LiveMutatingTheoryAttribute : TheoryAttribute
    {
        public LiveMutatingTheoryAttribute() { Skip = LiveClient.MutatingSkipReason; }
    }
}
