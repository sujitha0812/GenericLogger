using CoreLogger.Core;
using CoreLogger.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CoreLogger.Formatters
{
    /// <summary>
    /// Formats log entries into CSV format for file-based logging.
    /// </summary>
    public sealed class CsvLogFormatter : FileFormatterBase
    {
        public CsvLogFormatter(string template)
        {
            Template = template;
        }

        public override string BuildHeader(Type logEntryType)
        {
            // When the template is empty, format properties in CsvOrder.
            // When a template is specified, format properties in the template order.
            if (UseAllProperties)
            {
                return string.Join(",", GetAllProperties(logEntryType)
                      .OrderBy(CsvOrderAttribute.GetOrder)
                      .Select(property => CsvEscape(property.Name)));
            }

            return string.Join(",", GetPropertyTokens(Template)
                .Select(logEntryType.GetProperty)
                .Where(property => property != null)
                .Select(property => CsvEscape(property.Name)));
        }

        public override string BuildFormat(LogEntryBase entry)
        {
            // When the template is empty, format properties in CsvOrder.
            // When a template is specified, format properties in the template order.
            if (UseAllProperties)
            {
                return string.Join(",", GetAllProperties(entry.GetType())
                        .OrderBy(CsvOrderAttribute.GetOrder)
                        .Select(property => CsvEscape(ConvertValueToString(property.GetValue(entry)))));
            }

            return string.Join(",", GetPropertyTokens(Template)
                        .Select(propertyToken => CsvEscape(ConvertPropertyTokenToString(propertyToken, entry))));
        }

        public static T ParseCsvLogEntry<T>(string line, string template = null) where T : LogEntryBase, new()
        {
            bool useAllProperties = string.IsNullOrWhiteSpace(template);
            var entry = new T();
            var values = ParseCsvLine(line);

            // When the template is empty, format properties in CsvOrder.
            // When a template is specified, format properties in the template order.
            var properties = (useAllProperties ? GetAllProperties(typeof(T)).OrderBy(CsvOrderAttribute.GetOrder) : GetPropertyTokens(template).Select(typeof(T).GetProperty)).ToList();

            if (properties.Count != values.Count)
            {
                InternalDiagnostics.Report(nameof(CsvLogFormatter), $"CSV log line does not match the property count. Expected {properties.Count}, but found {values.Count}. Line: {line}");
            }

            for (int i = 0; i < properties.Count; i++)
            {
                var property = properties[i];
                if (property != null)
                {
                    var convertedValue = ParsePropertyValue(property.PropertyType, values[i]);
                    property.SetValue(entry, convertedValue);
                }
            }

            return entry;
        }

        private static string CsvEscape(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            bool needsQuotes = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            string escaped = value.Replace("\"", "\"\"");
            return needsQuotes ? "\"" + escaped + "\"" : escaped;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var values = new List<string>();
            var current = new System.Text.StringBuilder();

            bool insideQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (insideQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // Escaped quote
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        // Start/end quoted field
                        insideQuotes = !insideQuotes;
                    }
                }
                else if (c == ',' && !insideQuotes)
                {
                    values.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            if (insideQuotes)
            {
                InternalDiagnostics.Report(nameof(CsvLogFormatter), "Invalid CSV: unterminated quoted field.");
            }

            values.Add(current.ToString());
            return values;
        }

    }
}
