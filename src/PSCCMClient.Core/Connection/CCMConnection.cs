using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Security;

namespace PSCCMClient.Core.Connection
{
    /// <summary>Connection to a real client over WMI (DCOM), COM and the WMI registry provider.</summary>
    public sealed class CCMConnection : ICCMConnection
    {
        private readonly CCMTarget _target;
        private readonly string? _username;
        private readonly SecureString? _password;
        private readonly string? _domain;

        public CCMConnection(string? computerName = null, string? username = null, SecureString? password = null, string? domain = null)
        {
            _target = new CCMTarget(computerName, username, password, domain);
            _username = username;
            _password = password;
            _domain = domain;
            IsLocal = _target.IsLocal;
            ComputerName = IsLocal ? Environment.MachineName : computerName!;
        }

        public string ComputerName { get; }

        public bool IsLocal { get; }

        public IReadOnlyList<CCMInstance> Query(string wmiNamespace, string query)
        {
            using var results = WMIHelper.QueryObjects(Path(wmiNamespace), query, _username, _password, _domain);
            return results.Cast<ManagementBaseObject>().Select(o => new CCMInstance(o)).ToList();
        }

        public CCMInstance InvokeMethod(string wmiNamespace, string className, string methodName, IReadOnlyDictionary<string, object?>? arguments = null)
        {
            ManagementBaseObject? parameters = null;
            if (arguments != null && arguments.Count > 0)
            {
                parameters = WMIHelper.GetClassMethodParameters(Path(wmiNamespace), className, methodName, _username, _password, _domain);
                foreach (var argument in arguments)
                {
                    parameters[argument.Key] = argument.Value is IEnumerable<CCMInstance> instances
                        ? instances.Select(Source).ToArray()
                        : argument.Value;
                }
            }

            var result = WMIHelper.InvokeClassMethod(Path(wmiNamespace), className, methodName, parameters, _username, _password, _domain);
            return result != null
                ? new CCMInstance(result)
                : throw new InvalidOperationException($"{className}.{methodName} returned no result object.");
        }

        public void Update(CCMInstance instance, IReadOnlyDictionary<string, object?> properties)
        {
            var source = (ManagementObject)Source(instance);
            foreach (var property in properties)
            {
                source[property.Key] = property.Value;
            }

            source.Put();
        }

        public void Delete(CCMInstance instance) => ((ManagementObject)Source(instance)).Delete();

        public object? InvokeCom(string progId, string methodName, params object?[] arguments) => IsLocal
            ? COMHelper.InvokeMethod(progId, methodName, arguments)
            : RemoteCOMHelper.InvokeMethod(_target, progId, methodName, arguments);

        public void SetComProperty(string progId, string objectMethod, string propertyName, object value)
        {
            var member = objectMethod + "." + propertyName;
            if (IsLocal)
            {
                COMHelper.SetProperty(progId, member, value);
            }
            else
            {
                RemoteCOMHelper.SetProperty(_target, progId, member, value);
            }
        }

        public object? GetRegistryValue(string hive, string subKey, string valueName) =>
            RegistryHelper.GetValue(_target, hive, subKey, valueName);

        public bool SetRegistryValue(string hive, string subKey, string valueName, object value, string valueType, bool force) =>
            RegistryHelper.SetValue(_target, hive, subKey, valueName, value, valueType, force);

        private string Path(string wmiNamespace) => WMIHelper.GetNamespacePath(IsLocal ? "." : ComputerName, wmiNamespace);

        private static ManagementBaseObject Source(CCMInstance instance) =>
            instance.Source ?? throw new ArgumentException("The instance does not come from a query on this connection.", nameof(instance));
    }
}
