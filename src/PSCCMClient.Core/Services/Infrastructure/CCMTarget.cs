using System;
using System.Security;

namespace PSCCMClient.Core.Services.Infrastructure
{
    /// <summary>
    /// The computer an operation runs against, with the credentials to use for it.
    /// Passed as one object so that credentials cannot be left out by accident.
    /// </summary>
    public sealed class CCMTarget
    {
        /// <summary>Creates a target. Credentials apply to remote computers only: WMI rejects them locally.</summary>
        public CCMTarget(string? computerName = null, string? username = null, SecureString? password = null, string? domain = null)
        {
            ComputerName = string.IsNullOrWhiteSpace(computerName) ? "." : computerName!;
            Username = username;
            Password = password;
            Domain = domain;
        }

        /// <summary>Computer name, "." for the local machine</summary>
        public string ComputerName { get; }

        /// <summary>Username, optionally DOMAIN\user or user@domain</summary>
        public string? Username { get; }

        /// <summary>Password</summary>
        public SecureString? Password { get; }

        /// <summary>Domain, if it is not part of the username</summary>
        public string? Domain { get; }

        /// <summary>Whether the target is this machine</summary>
        public bool IsLocal => WMIHelper.IsLocalComputer(ComputerName);

        /// <summary>
        /// Separates DOMAIN\user. An explicit domain wins over one in the username.
        /// </summary>
        internal static (string User, string? Domain) SplitUsername(string username, string? domain)
        {
            var separator = username.IndexOf('\\');
            if (separator < 0)
            {
                return (username, string.IsNullOrEmpty(domain) ? null : domain);
            }

            return (username.Substring(separator + 1),
                string.IsNullOrEmpty(domain) ? username.Substring(0, separator) : domain);
        }
    }
}
