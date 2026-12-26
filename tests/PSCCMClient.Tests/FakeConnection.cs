using System;
using System.Collections.Generic;
using System.Linq;
using PSCCMClient.Core.Connection;

namespace PSCCMClient.Tests
{
    /// <summary>
    /// A client made of prepared answers. Records every call as text, so that tests can compare namespace, query,
    /// method and arguments with the PowerShell functions. A query without an answer returns nothing.
    /// </summary>
    internal sealed class FakeConnection : ICCMConnection
    {
        private readonly List<(string Part, Func<IReadOnlyList<CCMInstance>> Answer)> _queries = new();
        private readonly Dictionary<string, object?> _answers = new();

        public List<string> Calls { get; } = new();

        /// <summary>Calls that are not queries, so those that change something.</summary>
        public IEnumerable<string> Actions => Calls.Where(c => !c.StartsWith("QUERY") && !c.StartsWith("READ"));

        public Dictionary<string, object?> Registry { get; } = new(StringComparer.OrdinalIgnoreCase);

        public string ComputerName => "TEST";

        public bool IsLocal => true;

        public static CCMInstance Instance(params (string Name, object? Value)[] properties) =>
            new(properties.Select(p => new KeyValuePair<string, object?>(p.Name, p.Value)));

        /// <summary>Answers queries that contain the text. The first match wins.</summary>
        public FakeConnection OnQuery(string part, params CCMInstance[] instances) => OnQuery(part, () => instances);

        public FakeConnection OnQuery(string part, Func<IReadOnlyList<CCMInstance>> answer)
        {
            _queries.Add((part, answer));
            return this;
        }

        /// <summary>Answers a WMI method (a <see cref="CCMInstance"/>) or COM method (a value) by name.</summary>
        public FakeConnection OnMethod(string method, object? answer)
        {
            _answers[method] = answer;
            return this;
        }

        public IReadOnlyList<CCMInstance> Query(string wmiNamespace, string query)
        {
            Calls.Add($"QUERY {wmiNamespace.ToLowerInvariant()}: {query}");
            return _queries.FirstOrDefault(q => query.Contains(q.Part)).Answer?.Invoke() ?? Array.Empty<CCMInstance>();
        }

        public CCMInstance InvokeMethod(string wmiNamespace, string className, string methodName, IReadOnlyDictionary<string, object?>? arguments = null)
        {
            Calls.Add($"METHOD {wmiNamespace.ToLowerInvariant()}: {className}.{methodName}({Show(arguments)})");
            return _answers.TryGetValue(methodName, out var answer) ? (CCMInstance)answer! : Instance(("ReturnValue", 0u));
        }

        public void Update(CCMInstance instance, IReadOnlyDictionary<string, object?> properties) => Calls.Add($"UPDATE {Show(properties)}");

        public void Delete(CCMInstance instance) => Calls.Add("DELETE");

        public object? InvokeCom(string progId, string methodName, params object?[] arguments)
        {
            Calls.Add($"COM {progId}.{methodName}({string.Join(", ", arguments.Select(Show))})");
            return _answers.TryGetValue(methodName, out var answer) ? answer is Exception error ? throw error : answer : null;
        }

        public void SetComProperty(string progId, string objectMethod, string propertyName, object value) =>
            Calls.Add($"COM {progId}.{objectMethod}.{propertyName} = {Show(value)}");

        public object? GetRegistryValue(string hive, string subKey, string valueName)
        {
            Calls.Add($@"READ {hive}\{subKey}: {valueName}");
            return Registry.TryGetValue(valueName, out var value) ? value : null;
        }

        public bool SetRegistryValue(string hive, string subKey, string valueName, object value, string valueType, bool force)
        {
            Calls.Add($@"WRITE {hive}\{subKey}: {valueName} = {Show(value)} {valueType}");
            return true;
        }

        private static string Show(IReadOnlyDictionary<string, object?>? values) =>
            string.Join(", ", (values ?? new Dictionary<string, object?>()).Select(v => $"{v.Key}={Show(v.Value)}"));

        // Types matter to WMI, so unsigned integers are marked
        private static string Show(object? value) => value switch
        {
            null => "null",
            uint number => number + "u",
            IReadOnlyList<CCMInstance> instances => $"[{instances.Count} instances]",
            _ => value.ToString()!
        };
    }
}
