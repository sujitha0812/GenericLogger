using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CoreLogger.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreLogger.Formatters
{
    /// <summary>
    /// Formats log entries into JSON format for file-based logging.
    /// </summary>
    public sealed class JsonLogFormatter : FileFormatterBase
    {
        public JsonLogFormatter(string template)
        {
            Template = template;
        }

        public override string BuildHeader(Type logEntryType)
        {
            return string.Empty;
        }

        public override string BuildFormat(LogEntryBase entry)
        {
            var fields = new Dictionary<string, object>();

            if (UseAllProperties)
            {
                foreach (PropertyInfo property in GetAllProperties(entry.GetType()))
                {
                    fields[property.Name] = ConvertValueToString(property.GetValue(entry));
                }
            }
            else
            {
                foreach (string propertyToken in GetPropertyTokens(Template))
                {
                    if (string.IsNullOrWhiteSpace(propertyToken)) continue;

                    fields[propertyToken] = ConvertPropertyTokenToString(propertyToken, entry);
                }
            }

            try
            {
                return JsonConvert.SerializeObject(fields);
            }
            catch
            {
                return entry.ToString();
            }
        }

        public static T ParseLogEntry<T>(string line, string template = null) where T : LogEntryBase, new()
        {
            bool useAllProperties = string.IsNullOrWhiteSpace(template);
            if (string.IsNullOrWhiteSpace(line)) return null;

            try
            {
                JObject jsonObject = JObject.Parse(line);
                T entry = new T();

                IEnumerable<PropertyInfo> properties = useAllProperties ? GetAllProperties(typeof(T)) : GetPropertyTokens(template).Select(typeof(T).GetProperty);

                foreach (PropertyInfo property in properties)
                {
                    if (!jsonObject.TryGetValue(property.Name, StringComparison.OrdinalIgnoreCase, out JToken jsonValue))
                        continue;

                    SetPropertyValue(entry, property, jsonValue);
                }

                return entry;
            }
            catch
            {
                return null;
            }
        }

        private static void SetPropertyValue<T>(T entry, PropertyInfo property, JToken token) where T : LogEntryBase
        {
            try
            {
                if (token == null || token.Type == JTokenType.Null)
                {
                    property.SetValue(entry, null, null);
                    return;
                }

                object value;

                if (typeof(Exception).IsAssignableFrom(property.PropertyType))
                {
                    value = token.Type == JTokenType.Null || string.IsNullOrWhiteSpace(token.ToString()) ? null : new Exception(token.ToString());
                }
                else
                {
                    value = token.ToObject(property.PropertyType);
                }

                property.SetValue(entry, value, null);
            }
            catch
            {
                try
                {
                    if (property.PropertyType == typeof(string))
                    {
                        property.SetValue(entry, token.ToString(),
                            null);
                    }
                }
                catch { }
            }
        }

    }
}
