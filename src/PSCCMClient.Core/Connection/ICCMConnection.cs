using System.Collections.Generic;

namespace PSCCMClient.Core.Connection
{
    /// <summary>
    /// Everything the library does to a ConfigMgr client goes through this interface, so that services can be
    /// tested offline against a fake. Every member throws when the operation fails.
    /// </summary>
    public interface ICCMConnection
    {
        /// <summary>Name of the target, resolved to the machine name when the target is local.</summary>
        string ComputerName { get; }

        /// <summary>True when the target is this machine.</summary>
        bool IsLocal { get; }

        /// <summary>Runs a WQL query. An empty list means that nothing matched.</summary>
        IReadOnlyList<CCMInstance> Query(string wmiNamespace, string query);

        /// <summary>Calls a static WMI method and returns its output parameters.</summary>
        CCMInstance InvokeMethod(string wmiNamespace, string className, string methodName, IReadOnlyDictionary<string, object?>? arguments = null);

        /// <summary>Changes properties of an instance that <see cref="Query"/> returned, and saves it.</summary>
        void Update(CCMInstance instance, IReadOnlyDictionary<string, object?> properties);

        /// <summary>Deletes an instance that <see cref="Query"/> returned.</summary>
        void Delete(CCMInstance instance);

        /// <summary>
        /// Calls a method of a COM object on the target. "GetCacheInfo.DeleteCacheElement" calls the second method on
        /// the object that the first one returns.
        /// </summary>
        object? InvokeCom(string progId, string methodName, params object?[] arguments);

        /// <summary>Sets a property of the object that a method of a COM object returns.</summary>
        void SetComProperty(string progId, string objectMethod, string propertyName, object value);

        /// <summary>Reads a registry value. Null means that it does not exist.</summary>
        object? GetRegistryValue(string hive, string subKey, string valueName);

        /// <summary>Writes a registry value. False means that it does not exist and <paramref name="force"/> is off.</summary>
        bool SetRegistryValue(string hive, string subKey, string valueName, object value, string valueType, bool force);
    }
}
