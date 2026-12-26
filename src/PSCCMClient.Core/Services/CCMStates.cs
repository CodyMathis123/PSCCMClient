using System.Collections.Generic;

namespace PSCCMClient.Core.Services
{
    internal static class CCMStates
    {
        /// <summary>
        /// Text for a state number. A number the PowerShell module does not know is shown as "Unknown (n)" instead of
        /// being dropped.
        /// </summary>
        public static string? Describe(long? state, IReadOnlyList<string?> names)
        {
            if (state == null)
            {
                return null;
            }

            return (state >= 0 && state < names.Count ? names[(int)state] : null) ?? $"Unknown ({state})";
        }
    }
}
