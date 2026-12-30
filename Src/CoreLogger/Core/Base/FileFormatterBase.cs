using CoreLogger.Constants;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace CoreLogger.Core
{
    /// <summary>
    /// Provides the base functionality for formatting log entries, including template-based
    /// formatting, property-based formatting, header generation, and property value conversion.
    /// </summary>
    public abstract class FileFormatterBase : IFileFormatter
    {
        protected bool UseAllProperties => string.IsNullOrWhiteSpace(Template);

        /// <summary>
        /// Gets or sets the template used to format log entries.
        /// </summary>
        public virtual string Template { get; set; }

        /// <summary>
        /// Builds the header for the specified log entry type.
        /// </summary>
        /// <param name="logEntryType">The type of log entry for which the header is generated.</param>
        /// <returns>The formatted header.</returns>
        public abstract string BuildHeader(Type logEntryType);

        /// <summary>
        /// Builds the formatted representation of a log entry using the configured template,
        /// or all readable properties when no template is configured.
        /// </summary>
        /// <param name="entry">The log entry to format.</param>
        /// <returns>The formatted log entry.</returns>
        public abstract string BuildFormat(LogEntryBase entry);

        /// <summary>
        /// Updates the formatting template.
        /// </summary>
        /// <param name="newTemplate">The new formatting template.</param>
        /// <returns>
        /// <see langword="true"/> if the template was changed; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        public virtual bool SetTemplate(string newTemplate)
        {
            if (Template == newTemplate)
                return false;

            Template = newTemplate;
            return true;
        }

        /// <summary>
        /// Extracts property tokens from the specified formatting template.
        /// </summary>
        /// <param name="template">The formatting template containing property tokens.</param>
        /// <returns>
        /// A sequence of property token names found in the template.
        /// </returns>
        protected static IEnumerable<string> GetPropertyTokens(string template)
        {
            if (string.IsNullOrWhiteSpace(template))
                yield break;

            foreach (Match match in Regex.Matches(template, LoggerConstants.TemplateTokenPattern))
            {
                yield return match.Groups[1].Value.Trim();
            }
        }

        /// <summary>
        /// Gets all public instance properties that can be read from the specified type.
        /// </summary>
        /// <param name="entry">The log entry type to inspect.</param>
        /// <returns>
        /// A sequence of readable public instance properties.
        /// </returns>
        protected static IEnumerable<PropertyInfo> GetAllProperties(Type entry)
        {
            if (entry == null) yield break;

            foreach (PropertyInfo property in entry.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.CanRead)
                    yield return property;
            }
        }

        /// <summary>
        /// Converts a property value to its display representation.
        /// </summary>
        /// <param name="property">The property containing the value.</param>
        /// <param name="value">The property value to convert.</param>
        /// <returns>
        /// The display representation of the value, or <see langword="null"/> when the value is null.
        /// </returns>
        protected virtual string ConvertValueToString(object value)
        {
            if (value == null) return string.Empty;

            if (value is DateTime dateTime)
                return dateTime.ToString(LoggerConstants.DateTimeFormat, CultureInfo.InvariantCulture);

            if (value is Exception exception)
                return exception.ToString();

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Resolves a template token to the corresponding property value
        /// from the specified log entry.
        /// </summary>
        /// <param name="propertyName">The property name represented by the token.</param>
        /// <param name="entry">The log entry from which the value is retrieved.</param>
        /// <returns>
        /// The formatted property value, or an empty string if the property cannot be found.
        /// </returns>
        protected virtual string ConvertPropertyTokenToString(string propertyName, LogEntryBase entry)
        {
            var property = entry.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            if (property == null) return string.Empty;

            object value = property.GetValue(entry, null);

            return ConvertValueToString(value);
        }

        /// Converts a textual value to the specified property type.
        /// </summary>
        /// <param name="propertyType">The target property type.</param>
        /// <param name="value">The textual value to convert.</param>
        /// <returns>
        /// The converted value, or the default value for the target type when the input is empty.
        /// </returns>
        protected static object ParsePropertyValue(Type propertyType, string value)
        {
            value = LogEntryReader.PlainUnescape(value);
            Type underlyingType = Nullable.GetUnderlyingType(propertyType);
            bool isNullable = underlyingType != null;

            if (string.IsNullOrWhiteSpace(value))
            {
                if (isNullable) return null;

                return propertyType.IsValueType? Activator.CreateInstance(propertyType) : null;
            }

            if (isNullable) 
                propertyType = underlyingType;

            if (typeof(Exception).IsAssignableFrom(propertyType))
            {
                return new Exception(value);
            }

            if (propertyType.IsEnum)
            {
                return Enum.Parse(propertyType, value);
            }

            return Convert.ChangeType(value, propertyType);
        }
    }
}
