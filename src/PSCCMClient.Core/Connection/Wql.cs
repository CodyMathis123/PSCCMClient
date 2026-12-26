using System.Collections.Generic;
using System.Linq;

namespace PSCCMClient.Core.Connection
{
    /// <summary>Builds WQL conditions from caller input.</summary>
    internal static class Wql
    {
        /// <summary>Quotes a string literal.</summary>
        public static string Quote(string value) => "'" + value.Replace("\\", "\\\\").Replace("'", "\\'") + "'";

        /// <summary>Quotes a LIKE pattern that matches values starting with the text.</summary>
        public static string StartsWith(string value) =>
            Quote(value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%");

        /// <summary>
        /// WHERE clause that matches any of the values of any of the properties, as the PowerShell functions combine
        /// their filters. Empty when there are no values.
        /// </summary>
        public static string WhereAny(params (string Property, IEnumerable<string>? Values)[] filters)
        {
            var terms = filters.SelectMany(f => (f.Values ?? Enumerable.Empty<string>()).Select(v => $"{f.Property} = {Quote(v)}")).ToList();
            return terms.Count == 0 ? "" : " WHERE " + string.Join(" OR ", terms);
        }
    }
}
