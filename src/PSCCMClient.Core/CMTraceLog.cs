using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core
{
    /// <summary>Writes log lines that CMTrace can read. Needs no ConfigMgr client.</summary>
    public static class CMTraceLog
    {
        /// <summary>Formats one entry.</summary>
        public static string Format(string message, CCMLogSeverity severity, string? component, DateTimeOffset time)
        {
            // The offset is in minutes and always has a sign, such as +60 or -300
            var offset = ((int)time.Offset.TotalMinutes).ToString("+0;-0;+0", CultureInfo.InvariantCulture);
            using var process = Process.GetCurrentProcess();
            return string.Format(CultureInfo.InvariantCulture,
                "<![LOG[{0}]LOG]!><time=\"{1:HH:mm:ss.fff}{2}\" date=\"{1:MM-dd-yyyy}\" component=\"{3}\" context=\"{4}\" type=\"{5}\" thread=\"{6}\" file=\"\">",
                message, time, offset, component, $"{Environment.UserDomainName}\\{Environment.UserName}", (int)severity, process.Id);
        }

        /// <summary>
        /// Appends entries to a file. A file that has reached <paramref name="maxFileSize"/> bytes is first moved to
        /// name_1.lo_, and older ones to name_2.lo_ and so on.
        /// </summary>
        /// <param name="maxFileSize">0 for no limit.</param>
        /// <param name="logsToKeep">How many old files to keep, 0 for all.</param>
        public static void Write(string path, IEnumerable<string> messages, CCMLogSeverity severity = CCMLogSeverity.Informational,
            string? component = null, long maxFileSize = 5 * 1024 * 1024, int logsToKeep = 0)
        {
            var file = new FileInfo(path);
            if (maxFileSize > 0 && file.Exists && file.Length >= maxFileSize)
            {
                RollOver(file.FullName, logsToKeep);
            }

            using var writer = new StreamWriter(path, append: true);
            foreach (var message in messages)
            {
                writer.WriteLine(Format(message, severity, component, DateTimeOffset.Now));
            }
        }

        private static void RollOver(string path, int logsToKeep)
        {
            string Old(int number) => Path.Combine(Path.GetDirectoryName(path)!, $"{Path.GetFileNameWithoutExtension(path)}_{number}.lo_");

            var last = 0;
            while (File.Exists(Old(last + 1)))
            {
                last++;
            }

            for (; last > 0; last--)
            {
                if (logsToKeep > 0 && last >= logsToKeep)
                {
                    File.Delete(Old(last));
                }
                else
                {
                    File.Move(Old(last), Old(last + 1));
                }
            }

            File.Move(path, Old(1));
        }
    }
}
