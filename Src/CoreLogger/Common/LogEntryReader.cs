using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger
{
    /// <summary>
    /// Provides helper methods for reading and parsing log entries from log files in CSV, JSON, and plain-text formats.
    /// </summary>
    public static class LogEntryReader
    {
        /// <summary>
        /// Reads log entries from the specified log file and parses them according to
        /// the configured log format and template.
        /// </summary>
        /// <typeparam name="T">
        /// The type of log entry to create. The type must derive from
        /// <see cref="LogEntryBase"/> and have a parameterless constructor.
        /// </typeparam>
        /// <param name="categoryConfig">
        /// The category configuration containing the log format and optional template.
        /// </param>
        /// <param name="logPath">
        /// The path of the log file to read.
        /// </param>
        /// <returns>
        /// A list containing the parsed log entries.
        /// </returns>
        public static List<T> GetLogEntries<T>(LogCategory categoryConfig, string logPath) where T : LogEntryBase, new()
        {
            var entries = new List<T>();

            using (var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                if (categoryConfig.FileFormat == FileFormat.Csv)
                {
                    List<string> records = ReadAllCsvRecords(reader);

                    foreach (string record in records.Skip(1)) // Skip Header for CSV
                    {
                        T entry = string.IsNullOrWhiteSpace(categoryConfig.Template)
                            ? CsvLogFormatter.ParseCsvLogEntry<T>(record)
                            : CsvLogFormatter.ParseCsvLogEntry<T>(record, categoryConfig.Template);

                        entries.Add(entry);
                    }
                }
                else
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        T entry;

                        switch (categoryConfig.FileFormat)
                        {
                            case FileFormat.Json:
                                entry = string.IsNullOrWhiteSpace(categoryConfig.Template)
                                    ? JsonLogFormatter.ParseLogEntry<T>(line)
                                    : JsonLogFormatter.ParseLogEntry<T>(line, categoryConfig.Template);
                                break;

                            case FileFormat.PlainText:
                            default:
                                entry = string.IsNullOrWhiteSpace(categoryConfig.Template)
                                    ? PlainTextLogFormatter.ParseLogEntry<T>(line)
                                    : PlainTextLogFormatter.ParseLogEntry<T>(line, categoryConfig.Template);
                                break;
                        }

                        entries.Add(entry);
                    }
                }
            }

            return entries;
        }


        /// <summary> 
        /// Converts supported escape sequences in a plain-text log value back to their corresponding characters. 
        /// </summary> 
        /// <param name="value">
        /// The escaped value to unescape. 
        /// </param> 
        /// <returns> 
        /// The unescaped value. Unknown escape sequences are preserved. 
        /// </returns>
        public static string PlainUnescape(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var result = new StringBuilder(value.Length);

            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];

                if (current == '\\' && i + 1 < value.Length)
                {
                    char next = value[++i];

                    switch (next)
                    {
                        case 'r':
                            result.Append('\r');
                            break;

                        case 'n':
                            result.Append('\n');
                            break;

                        case '|':
                            result.Append('|');
                            break;

                        case '\\':
                            result.Append('\\');
                            break;

                        default:
                            // Preserve unknown escape sequences.
                            result.Append('\\');
                            result.Append(next);
                            break;
                    }
                }
                else
                {
                    result.Append(current);
                }
            }

            return result.ToString();
        }

        private static List<string> ReadAllCsvRecords(StreamReader reader)
        {
            var records = new List<string>();
            var record = new StringBuilder();
            bool insideQuotes = false;

            string line;

            while ((line = reader.ReadLine()) != null)
            {
                if (record.Length > 0)
                    record.Append(Environment.NewLine);

                record.Append(line);

                for (int i = 0; i < line.Length; i++)
                {
                    if (line[i] != '"') continue;

                    // Escaped CSV quote: ""
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        i++;
                        continue;
                    }

                    insideQuotes = !insideQuotes;
                }

                // Complete CSV record
                if (!insideQuotes)
                {
                    if (!string.IsNullOrWhiteSpace(record.ToString()))
                        records.Add(record.ToString());

                    record.Clear();
                }
            }

            return records;
        }
    }
}
