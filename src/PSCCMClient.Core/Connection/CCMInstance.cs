using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;

namespace PSCCMClient.Core.Connection
{
    /// <summary>
    /// A WMI object as plain .NET values: dates are local <see cref="DateTime"/>, intervals are <see cref="TimeSpan"/>.
    /// Getters return null when the property is absent or empty, and throw when the value does not convert.
    /// </summary>
    public sealed class CCMInstance
    {
        private readonly Dictionary<string, object?> _properties;

        public CCMInstance(IEnumerable<KeyValuePair<string, object?>> properties)
        {
            _properties = properties.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);
        }

        internal CCMInstance(ManagementBaseObject source)
            : this(source.Properties.Cast<PropertyData>().Select(p => new KeyValuePair<string, object?>(p.Name, Convert(p))))
        {
            Source = source;
        }

        /// <summary>The WMI object, needed to update it or to pass it to a method. Null for test data.</summary>
        internal ManagementBaseObject? Source { get; }

        /// <summary>All properties, for output that passes the WMI object through.</summary>
        public IReadOnlyDictionary<string, object?> Properties => _properties;

        /// <summary>True when the class has the property, even if it is empty.</summary>
        public bool Has(string name) => _properties.ContainsKey(name);

        public object? Get(string name) => _properties.TryGetValue(name, out var value) ? value : null;

        public string? GetString(string name) => Get(name) is { } value ? System.Convert.ToString(value, CultureInfo.InvariantCulture) : null;

        public string[]? GetStrings(string name)
        {
            switch (Get(name))
            {
                case null: return null;
                case string single: return new[] { single };
                case Array many: return many.Cast<object?>().Select(v => System.Convert.ToString(v, CultureInfo.InvariantCulture) ?? "").ToArray();
                case var other: throw new InvalidCastException($"Property {name} is {other!.GetType().Name}, not a string array.");
            }
        }

        public bool? GetBoolean(string name) => Get(name) is { } value ? System.Convert.ToBoolean(value, CultureInfo.InvariantCulture) : (bool?)null;

        /// <summary>Any WMI integer. 64 bits, so that uint32 HRESULTs such as 0x87D00664 fit.</summary>
        public long? GetInteger(string name) => Get(name) is { } value ? System.Convert.ToInt64(value, CultureInfo.InvariantCulture) : (long?)null;

        public DateTime? GetDate(string name)
        {
            switch (Get(name))
            {
                case null: return null;
                case DateTime date: return date;
                case string text: return WMIHelper.ConvertWmiDateTime(text);
                case var other: throw new InvalidCastException($"Property {name} is {other!.GetType().Name}, not a date.");
            }
        }

        private static object? Convert(PropertyData property)
        {
            if (property.Type != CimType.DateTime || !(property.Value is string text))
            {
                return property.Value;
            }

            // Intervals look like 00000000010000.000000:000
            return text.Length == 25 && text[21] == ':'
                ? (object)ManagementDateTimeConverter.ToTimeSpan(text)
                : WMIHelper.ConvertWmiDateTime(text);
        }
    }
}
