using System;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for formatting log entries into their target
    /// textual representation.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="FileFormatterBase"/> and its concrete formatters,
    /// including <see cref="Formatters.PlainTextLogFormatter"/>, <see cref="Formatters.JsonLogFormatter"/>,
    /// and <see cref="Formatters.CsvLogFormatter"/>.
    /// </remarks>
    public interface IFileFormatter
    {
        string BuildFormat(LogEntryBase entry);
        string BuildHeader(Type logEntryType);
        bool SetTemplate(string newTemplate);
    }
}
