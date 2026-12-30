using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace CoreLogger.Formatters
{
    /// <summary>
    /// Formats log entries into plain text format for file-based logging.
    /// </summary>
    public sealed class PlainTextLogFormatter : FileFormatterBase
    {
        public PlainTextLogFormatter(string template)
        {
            Template = template;
        }

        public override string BuildHeader(Type logEntryType)
        {
            return string.Empty;
        }

        public override string BuildFormat(LogEntryBase entry)
        {
            if (entry == null)
                return string.Empty;

            if (UseAllProperties)
            {
                var properties = GetAllProperties(entry.GetType()).Where(p => p.CanRead).OrderByDescending(p => p.Name.Equals(nameof(LogEntryBase.Timestamp), StringComparison.OrdinalIgnoreCase)).ToList();

                var parts = new List<string>();
                foreach (PropertyInfo property in properties)
                {
                    if (!property.CanRead) continue;

                    object value = property.GetValue(entry, null);
                    value = ConvertValueToString(value);

                    parts.Add($"{property.Name}={PlainEscape(value?.ToString())}");
                }

                return string.Join(" | ", parts);
            }

            string result = Template;

            foreach (string token in GetPropertyTokens(Template))
            {
                string value = ConvertPropertyTokenToString(token, entry);
                value = PlainEscape(value);

                result = result.Replace("{" + token + "}",value ?? string.Empty);
            }

            return result;
        }

        private static string PlainEscape(string value)
        {
            if (value == null)
                return string.Empty;

            return value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("|", "\\|");
        }

        public static T ParseLogEntry<T>(string line, string template = null) where T : LogEntryBase, new()
        {
            if (string.IsNullOrWhiteSpace(line))
                return null;

            var entry = new T();

            Action<string, string> SetProperty = (propertyName, value) =>
            {
                PropertyInfo property = typeof(T).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (property == null || !property.CanWrite) return;

                object convertedValue = ParsePropertyValue(property.PropertyType, value); 
                property.SetValue(entry, convertedValue);
            };

            bool useAllProperties = string.IsNullOrWhiteSpace(template);
            if (useAllProperties)
            {
                foreach (string part in line.Split(new[] { " | " }, StringSplitOptions.None))
                {
                    string[] keyValue = part.Split(new[] { '=' }, 2);

                    if (keyValue.Length == 2)
                    {
                        SetProperty(keyValue[0], keyValue[1]);
                    }
                }

                return entry;
            }

            var tokens = GetPropertyTokens(template);
            string pattern = Regex.Escape(template);

            foreach (string token in tokens)
            {
                if (string.IsNullOrWhiteSpace(token))
                    continue;

                string escapedToken = Regex.Escape("{" + token + "}");

                pattern = pattern.Replace(escapedToken, "(?<" + token + ">.*?)");
            }

            Match match = Regex.Match(line, "^" + pattern + "$");

            if (!match.Success)
            {
                throw new FormatException("Log line does not match the configured template.");
            }

            foreach (string token in tokens)
            {
                if (string.IsNullOrWhiteSpace(token))
                    continue;

                SetProperty(token, match.Groups[token].Value);
            }

            return entry;
        }
    }
}
