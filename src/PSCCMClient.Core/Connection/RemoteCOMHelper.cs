using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace PSCCMClient.Core.Connection
{
    /// <summary>
    /// Calls a COM method on a remote computer the way Invoke-CCMCommand does: Win32_Process.Create starts
    /// PowerShell on the target, which returns the result through a named pipe.
    /// The target waits for the pipe connection before it calls the method, so if the pipe cannot be
    /// reached the method is not called. Only the connecting account may open the pipe.
    /// </summary>
    internal static class RemoteCOMHelper
    {
        /// <summary>Same default as Invoke-CCMCommand</summary>
        internal const int DefaultTimeoutMilliseconds = 120000;

        /// <summary>
        /// Calls a COM method on a remote computer
        /// </summary>
        /// <param name="target">Remote computer</param>
        /// <param name="progId">COM ProgID, such as "Microsoft.SMS.Client"</param>
        /// <param name="methodName">Method to call. A dotted name calls the last method on what the methods before it return</param>
        /// <param name="parameters">Method parameters: strings, booleans, numbers or null</param>
        /// <param name="timeoutMilliseconds">Limit for the connection, and again for the result</param>
        /// <returns>The method's result, null if it returned nothing</returns>
        /// <exception cref="InvalidOperationException">The call could not be made, or the method failed</exception>
        /// <exception cref="TimeoutException">The target did not connect or answer in time</exception>
        public static object? InvokeMethod(CCMTarget target, string progId, string methodName, object?[]? parameters = null,
            int timeoutMilliseconds = DefaultTimeoutMilliseconds)
        {
            var pipeName = Guid.NewGuid().ToString();
            StartPowerShell(target, BuildScript(pipeName, progId, methodName, parameters, timeoutMilliseconds));
            return ParseResponse(ReadResponse(target, pipeName, timeoutMilliseconds));
        }

        /// <summary>
        /// Sets a property on a remote computer. Names, limits and errors are as for <see cref="InvokeMethod"/>.
        /// </summary>
        public static void SetProperty(CCMTarget target, string progId, string propertyName, object? value,
            int timeoutMilliseconds = DefaultTimeoutMilliseconds)
        {
            var pipeName = Guid.NewGuid().ToString();
            StartPowerShell(target, BuildScript(pipeName, progId, propertyName, new[] { value }, timeoutMilliseconds, setProperty: true));
            ParseResponse(ReadResponse(target, pipeName, timeoutMilliseconds));
        }

        /// <summary>
        /// Builds the script that runs on the target. It must run on Windows PowerShell 5.1.
        /// The branch without pipe security only serves the tests on other platforms.
        /// </summary>
        internal static string BuildScript(string pipeName, string progId, string methodName, object?[]? parameters, int timeoutMilliseconds,
            bool setProperty = false)
        {
            if (!Regex.IsMatch(progId, @"\A[A-Za-z0-9_.]+\z"))
            {
                throw new ArgumentException($"Invalid ProgID '{progId}'.", nameof(progId));
            }
            if (!Regex.IsMatch(methodName, @"\A[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*\z"))
            {
                throw new ArgumentException($"Invalid method name '{methodName}'.", nameof(methodName));
            }

            var arguments = string.Join(", ", (parameters ?? Array.Empty<object?>()).Select(FormatParameter));

            // A.B calls A() and then B on what it returns
            var member = methodName.Replace(".", "().");
            var call = setProperty ? $"$null; $com.{member} = {arguments}" : $"$com.{member}({arguments})";

            return $@"
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Desktop') {{
    $security = [System.IO.Pipes.PipeSecurity]::new()
    $user = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
    $security.AddAccessRule([System.IO.Pipes.PipeAccessRule]::new($user, 'FullControl', 'Allow'))
    $pipe = [System.IO.Pipes.NamedPipeServerStream]::new('{pipeName}', 'Out', 1, 'Byte', 'Asynchronous', 0, 0, $security)
}}
else {{ $pipe = [System.IO.Pipes.NamedPipeServerStream]::new('{pipeName}', 'Out', 1, 'Byte', 'Asynchronous') }}
$wait = $pipe.BeginWaitForConnection($null, $null)
if (-not $wait.AsyncWaitHandle.WaitOne({timeoutMilliseconds})) {{ $pipe.Dispose(); exit 1 }}
$pipe.EndWaitForConnection($wait)
try {{
    $com = New-Object -ComObject '{progId}'
    $value = {call}
    if ($null -eq $value -or $value -is [System.DBNull]) {{ $kind = 'Null'; $text = '' }}
    else {{ $kind = $value.GetType().Name; $text = [Convert]::ToString($value, [cultureinfo]::InvariantCulture) }}
}}
catch {{ $kind = 'Error'; $text = $_.Exception.GetBaseException().Message }}
$writer = [System.IO.StreamWriter]::new($pipe)
$writer.WriteLine($kind + ':' + [Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes($text)))
$writer.Dispose()
$pipe.Dispose()
";
        }

        /// <summary>
        /// Decodes the single line that the script sends back
        /// </summary>
        internal static object? ParseResponse(string? response)
        {
            var separator = response?.IndexOf(':') ?? -1;
            if (separator < 0)
            {
                throw new InvalidOperationException("The remote computer closed the connection without returning a result.");
            }

            var kind = response!.Substring(0, separator);
            var text = Encoding.UTF8.GetString(Convert.FromBase64String(response.Substring(separator + 1)));
            return kind switch
            {
                "Null" => null,
                "Error" => throw new InvalidOperationException(text),
                "Boolean" => bool.Parse(text),
                "Int16" => int.Parse(text, CultureInfo.InvariantCulture),
                "Int32" => int.Parse(text, CultureInfo.InvariantCulture),
                "UInt32" => uint.Parse(text, CultureInfo.InvariantCulture),
                "Int64" => long.Parse(text, CultureInfo.InvariantCulture),
                _ => text
            };
        }

        /// <summary>
        /// Connects to the pipe on the target and reads the response line
        /// </summary>
        internal static string? ReadResponse(CCMTarget target, string pipeName, int timeoutMilliseconds)
        {
            using var pipe = new NamedPipeClientStream(target.IsLocal ? "." : target.ComputerName, pipeName, PipeDirection.In, PipeOptions.Asynchronous);
            try
            {
                RunAs(target, () => pipe.Connect(timeoutMilliseconds));
            }
            catch (Exception ex) when (ex is TimeoutException || ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    $"Could not open the result pipe on {target.ComputerName}, so the method was not called: {ex.Message}", ex);
            }

            using var reader = new StreamReader(pipe);
            var line = reader.ReadLineAsync();
            if (!line.Wait(timeoutMilliseconds))
            {
                throw new TimeoutException($"{target.ComputerName} did not return a result in time. The method may have run.");
            }

            return line.Result;
        }

        private static string FormatParameter(object? parameter)
        {
            return parameter switch
            {
                null => "$null",
                // PowerShell also ends a single-quoted string at these typographic quotes
                string text => "'" + Regex.Replace(text, "['\u2018\u2019\u201A\u201B]", "$0$0") + "'",
                bool flag => flag ? "$true" : "$false",
                int number => number.ToString(CultureInfo.InvariantCulture),
                uint number => number.ToString(CultureInfo.InvariantCulture),
                long number => number.ToString(CultureInfo.InvariantCulture),
                _ => throw new ArgumentException($"Parameters of type {parameter.GetType().Name} are not supported.", nameof(parameter))
            };
        }

        private static void StartPowerShell(CCMTarget target, string script)
        {
            var path = WMIHelper.GetNamespacePath(target.ComputerName, "root\\cimv2");
            using var parameters = WMIHelper.GetClassMethodParameters(path, "Win32_Process", "Create", target.Username, target.Password, target.Domain);
            parameters["CommandLine"] = "powershell.exe -NoProfile -NonInteractive -EncodedCommand "
                + Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

            using var result = WMIHelper.InvokeClassMethod(path, "Win32_Process", "Create", parameters, target.Username, target.Password, target.Domain);
            if (result == null || Convert.ToInt64(result["ReturnValue"]) != 0)
            {
                throw new InvalidOperationException($"Could not start PowerShell on {target.ComputerName}: Win32_Process.Create returned {result?["ReturnValue"] ?? "nothing"}.");
            }
        }

        /// <summary>
        /// Runs an action with the target's credentials for network access. The WMI credentials do not
        /// carry over to the pipe, which is opened over SMB as the current identity.
        /// </summary>
        private static void RunAs(CCMTarget target, Action action)
        {
            if (target.IsLocal || string.IsNullOrEmpty(target.Username))
            {
                action();
                return;
            }

            var (user, domain) = CCMTarget.SplitUsername(target.Username!, target.Domain);
            var password = target.Password == null ? IntPtr.Zero : Marshal.SecureStringToGlobalAllocUnicode(target.Password);
            try
            {
                if (!LogonUser(user, domain, password, LogonNewCredentials, ProviderWinNT50, out var token))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                using (token)
                {
                    WindowsIdentity.RunImpersonated(token, action);
                }
            }
            finally
            {
                if (password != IntPtr.Zero)
                {
                    Marshal.ZeroFreeGlobalAllocUnicode(password);
                }
            }
        }

        // Local identity unchanged, supplied credentials for outbound connections (runas /netonly)
        private const int LogonNewCredentials = 9;
        private const int ProviderWinNT50 = 3;

        [DllImport("advapi32.dll", EntryPoint = "LogonUserW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool LogonUser(string username, string? domain, IntPtr password, int logonType, int provider, out SafeAccessTokenHandle token);
    }
}
