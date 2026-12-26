using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management;

namespace PSCCMClient.Core.Services.Infrastructure
{
    /// <summary>
    /// Registry access through WMI StdRegProv, as Get-CCMRegistryProperty and Set-CCMRegistryProperty do it.
    /// Failures throw. Null, or false from SetValue, only ever means that the value does not exist.
    /// </summary>
    public static class RegistryHelper
    {
        private const string Namespace = "root\\default";
        private const string ClassName = "StdRegProv";
        private const long FileNotFound = 2;

        /// <summary>
        /// Gets the numeric value of a registry hive
        /// </summary>
        /// <param name="hive">Hive name, long (HKEY_LOCAL_MACHINE) or short (HKLM)</param>
        /// <exception cref="ArgumentException">The hive is not known</exception>
        public static uint GetHiveValue(string hive)
        {
            return hive?.ToUpperInvariant() switch
            {
                "HKEY_CLASSES_ROOT" => 0x80000000,
                "HKCR" => 0x80000000,
                "HKEY_CURRENT_USER" => 0x80000001,
                "HKCU" => 0x80000001,
                "HKEY_LOCAL_MACHINE" => 0x80000002,
                "HKLM" => 0x80000002,
                "HKEY_USERS" => 0x80000003,
                "HKU" => 0x80000003,
                "HKEY_CURRENT_CONFIG" => 0x80000005,
                "HKCC" => 0x80000005,
                "HKEY_DYN_DATA" => 0x80000006,
                _ => throw new ArgumentException($"Unknown registry hive '{hive}'.", nameof(hive))
            };
        }

        /// <summary>
        /// Gets a registry value in its native type: string, uint, ulong, string[] or byte[]
        /// </summary>
        /// <returns>The value, or null if the key or value does not exist</returns>
        public static object? GetValue(CCMTarget target, string hive, string subKey, string valueName)
        {
            var hiveValue = GetHiveValue(hive);
            var type = FindValueType(target, hiveValue, subKey, valueName);
            if (type == null)
            {
                return null;
            }

            var (method, property) = GetReadMethod(type.Value);
            using var result = Invoke(target, method, hiveValue, subKey, valueName);
            ThrowOnError(result, method, hive, subKey, valueName);
            return result[property];
        }

        /// <summary>
        /// Sets a registry value
        /// </summary>
        /// <param name="target">Target computer</param>
        /// <param name="hive">Registry hive</param>
        /// <param name="subKey">Registry subkey path</param>
        /// <param name="valueName">Value name</param>
        /// <param name="value">Value to set</param>
        /// <param name="valueType">String, ExpandedString, Binary, DWORD, MultiString or QWORD</param>
        /// <param name="force">Create the value if it does not exist</param>
        /// <returns>True if written, false if the value does not exist and force is false</returns>
        public static bool SetValue(CCMTarget target, string hive, string subKey, string valueName, object value, string valueType, bool force)
        {
            var hiveValue = GetHiveValue(hive);
            var (method, property, converted) = GetWriteMethod(valueType, value);

            if (!force && FindValueType(target, hiveValue, subKey, valueName) == null)
            {
                return false;
            }

            using var result = Invoke(target, method, hiveValue, subKey, valueName, property, converted);
            ThrowOnError(result, method, hive, subKey, valueName);
            return true;
        }

        /// <summary>
        /// Maps a registry type number to the StdRegProv method that reads it and the output property to take
        /// </summary>
        internal static (string Method, string Property) GetReadMethod(int registryType)
        {
            return registryType switch
            {
                1 => ("GetStringValue", "sValue"),
                2 => ("GetExpandedStringValue", "sValue"),
                3 => ("GetBinaryValue", "uValue"),
                4 => ("GetDWORDValue", "uValue"),
                7 => ("GetMultiStringValue", "sValue"),
                11 => ("GetQWORDValue", "uValue"),
                _ => throw new NotSupportedException($"Registry type {registryType} is not supported.")
            };
        }

        /// <summary>
        /// Maps a value type name to the StdRegProv method that writes it, and converts the value
        /// </summary>
        internal static (string Method, string Property, object Value) GetWriteMethod(string valueType, object value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return valueType?.ToUpperInvariant() switch
            {
                "STRING" => ("SetStringValue", "sValue", ToText(value)),
                "EXPANDEDSTRING" => ("SetExpandedStringValue", "sValue", ToText(value)),
                "BINARY" => ("SetBinaryValue", "uValue", Items(value).Select(Convert.ToByte).ToArray()),
                "DWORD" => ("SetDWORDValue", "uValue", Convert.ToUInt32(value)),
                "MULTISTRING" => ("SetMultiStringValue", "sValue", Items(value).Select(ToText).ToArray()),
                "QWORD" => ("SetQWORDValue", "uValue", Convert.ToUInt64(value)),
                _ => throw new ArgumentException($"Unknown registry value type '{valueType}'.", nameof(valueType))
            };
        }

        private static string ToText(object value)
        {
            if (value is IEnumerable && !(value is string))
            {
                throw new ArgumentException("A collection cannot be written as a string value.", nameof(value));
            }

            return value?.ToString() ?? "";
        }

        private static IEnumerable<object> Items(object value)
        {
            return value is IEnumerable items && !(value is string) ? items.Cast<object>() : new[] { value };
        }

        private static int? FindValueType(CCMTarget target, uint hive, string subKey, string valueName)
        {
            using var result = Invoke(target, "EnumValues", hive, subKey);
            var code = Convert.ToInt64(result["ReturnValue"]);
            if (code == FileNotFound)
            {
                return null;
            }
            if (code != 0)
            {
                throw new InvalidOperationException($"EnumValues failed for '{subKey}' with code {code}.");
            }

            // Both are null when the key has no values
            var names = result["sNames"] as string[] ?? Array.Empty<string>();
            var index = Array.FindIndex(names, name => string.Equals(name, valueName, StringComparison.OrdinalIgnoreCase));
            return index < 0 ? (int?)null : Convert.ToInt32(((Array)result["Types"]).GetValue(index));
        }

        private static ManagementBaseObject Invoke(CCMTarget target, string method, uint hive, string subKey,
            string? valueName = null, string? valueProperty = null, object? value = null)
        {
            var path = WMIHelper.GetNamespacePath(target.ComputerName, Namespace);
            using var parameters = WMIHelper.GetClassMethodParameters(path, ClassName, method, target.Username, target.Password, target.Domain);
            parameters["hDefKey"] = hive;
            parameters["sSubKeyName"] = subKey;
            if (valueName != null)
            {
                parameters["sValueName"] = valueName;
            }
            if (valueProperty != null)
            {
                parameters[valueProperty] = value;
            }

            return WMIHelper.InvokeClassMethod(path, ClassName, method, parameters, target.Username, target.Password, target.Domain)
                ?? throw new InvalidOperationException($"{method} returned no result.");
        }

        private static void ThrowOnError(ManagementBaseObject result, string method, string hive, string subKey, string valueName)
        {
            if (!WMIHelper.IsMethodCallSuccessful(result))
            {
                throw new InvalidOperationException($"{method} failed for '{valueName}' under '{hive}\\{subKey}' with code {result["ReturnValue"]}.");
            }
        }
    }
}
