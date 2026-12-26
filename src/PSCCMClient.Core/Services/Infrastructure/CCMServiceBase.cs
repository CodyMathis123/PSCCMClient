using System;
using System.Management;
using System.Security;
using PSCCMClient.Core.Services.Infrastructure;

namespace PSCCMClient.Core.Services.Infrastructure
{
    /// <summary>
    /// Abstract base class for all CCM services providing common functionality
    /// </summary>
    public abstract class CCMServiceBase
    {
        protected readonly string _computerName;
        protected readonly string? _username;
        protected readonly SecureString? _password;
        protected readonly string? _domain;

        protected CCMServiceBase(string computerName)
        {
            _computerName = computerName ?? ".";
            _username = null;
            _password = null;
            _domain = null;
        }

        protected CCMServiceBase(string computerName, string? username, SecureString? password, string? domain = null)
        {
            _computerName = computerName ?? ".";
            _username = username;
            _password = password;
            _domain = domain;
        }

        /// <summary>
        /// The target computer with its credentials, for the registry and remote COM helpers
        /// </summary>
        protected CCMTarget Target => new CCMTarget(_computerName, _username, _password, _domain);

        /// <summary>
        /// Determines if the target computer is the local machine
        /// </summary>
        protected bool IsLocalComputer => WMIHelper.IsLocalComputer(_computerName);

        /// <summary>
        /// Gets the actual computer name (converts "." and "localhost" to the machine name)
        /// </summary>
        protected string ActualComputerName => IsLocalComputer ? Environment.MachineName : _computerName;

        /// <summary>
        /// Gets the appropriate WMI namespace path for local or remote operations
        /// </summary>
        /// <param name="baseNamespace">Base namespace (e.g., "root\\CCM")</param>
        /// <returns>Full namespace path</returns>
        protected string GetNamespacePath(string baseNamespace)
        {
            return WMIHelper.GetNamespacePath(_computerName, baseNamespace);
        }

        /// <summary>
        /// Converts WMI datetime string to DateTime
        /// </summary>
        /// <param name="wmiDateTime">WMI datetime string</param>
        /// <returns>Converted DateTime or null</returns>
        protected DateTime? ConvertWmiDateTime(object? wmiDateTime)
        {
            return WMIHelper.ConvertWmiDateTime(wmiDateTime);
        }

        /// <summary>
        /// Executes a WMI query and returns the first result
        /// </summary>
        /// <param name="namespacePath">WMI namespace path</param>
        /// <param name="query">WMI query</param>
        /// <returns>First ManagementObject or null</returns>
        protected ManagementObject? QueryFirstWMIObject(string namespacePath, string query)
        {
            return WMIHelper.QueryFirstObject(namespacePath, query, _username, _password, _domain);
        }

        /// <summary>
        /// Executes a WMI query and returns all results
        /// </summary>
        /// <param name="namespacePath">WMI namespace path</param>
        /// <param name="query">WMI query</param>
        /// <returns>Collection of ManagementObjects</returns>
        protected ManagementObjectCollection QueryWMIObjects(string namespacePath, string query)
        {
            return WMIHelper.QueryObjects(namespacePath, query, _username, _password, _domain);
        }

        /// <summary>
        /// Gets the input parameters object for a WMI class method, using the service's credentials
        /// </summary>
        /// <param name="namespacePath">WMI namespace path</param>
        /// <param name="className">WMI class name</param>
        /// <param name="methodName">Method name</param>
        /// <returns>Method parameters object</returns>
        protected ManagementBaseObject GetWMIClassMethodParameters(string namespacePath, string className, string methodName)
        {
            return WMIHelper.GetClassMethodParameters(namespacePath, className, methodName, _username, _password, _domain);
        }

        /// <summary>
        /// Invokes a WMI class method (static method on the class)
        /// </summary>
        /// <param name="namespacePath">WMI namespace path</param>
        /// <param name="className">WMI class name</param>
        /// <param name="methodName">Method name</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>Method output parameters</returns>
        protected ManagementBaseObject? InvokeWMIClassMethod(string namespacePath, string className, string methodName, ManagementBaseObject? parameters = null)
        {
            return WMIHelper.InvokeClassMethod(namespacePath, className, methodName, parameters, _username, _password, _domain);
        }

        /// <summary>
        /// Invokes a method on a WMI object instance
        /// </summary>
        /// <param name="wmiObject">WMI object instance</param>
        /// <param name="methodName">Method name</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>Method output parameters</returns>
        protected ManagementBaseObject? InvokeWMIInstanceMethod(ManagementObject wmiObject, string methodName, ManagementBaseObject? parameters = null)
        {
            return WMIHelper.InvokeInstanceMethod(wmiObject, methodName, parameters);
        }

        /// <summary>
        /// Calls a COM method, in this process for the local machine or through PowerShell on a remote one.
        /// Returning without an exception means that the method succeeded.
        /// </summary>
        /// <param name="progId">COM object ProgID</param>
        /// <param name="methodName">Method name</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>Method result, null if the method returns nothing</returns>
        protected object? InvokeCOMMethod(string progId, string methodName, params object?[] parameters)
        {
            return IsLocalComputer
                ? COMHelper.InvokeMethod(progId, methodName, parameters)
                : RemoteCOMHelper.InvokeMethod(Target, progId, methodName, parameters);
        }

        /// <summary>
        /// Calls a COM method that answers a yes/no question. Not for setters: those return nothing.
        /// </summary>
        /// <param name="progId">COM object ProgID</param>
        /// <param name="methodName">Method name</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>The method's answer</returns>
        protected bool InvokeCOMMethodBool(string progId, string methodName, params object?[] parameters)
        {
            var result = InvokeCOMMethod(progId, methodName, parameters)
                ?? throw new InvalidOperationException($"COM method '{methodName}' returned no value.");
            return Convert.ToBoolean(result);
        }

        /// <summary>
        /// Calls a COM method that returns text
        /// </summary>
        /// <param name="progId">COM object ProgID</param>
        /// <param name="methodName">Method name</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>The text, empty if the method returned nothing</returns>
        protected string InvokeCOMMethodString(string progId, string methodName, params object?[] parameters)
        {
            return InvokeCOMMethod(progId, methodName, parameters)?.ToString() ?? "";
        }

        /// <summary>
        /// Creates a standard exception with computer name context
        /// </summary>
        /// <param name="operation">The operation that failed</param>
        /// <param name="innerException">The inner exception</param>
        /// <returns>InvalidOperationException with context</returns>
        protected InvalidOperationException CreateException(string operation, Exception innerException)
        {
            return new InvalidOperationException($"Failed to {operation} on {_computerName}: {innerException.Message}", innerException);
        }

        /// <summary>
        /// Creates a standard exception with computer name context
        /// </summary>
        /// <param name="operation">The operation that failed</param>
        /// <param name="message">Custom error message</param>
        /// <returns>InvalidOperationException with context</returns>
        protected InvalidOperationException CreateException(string operation, string message)
        {
            return new InvalidOperationException($"Failed to {operation} on {_computerName}: {message}");
        }
    }
}
