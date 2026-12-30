namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the format used to serialize log entries to a file.
    /// </summary>
    public enum FileFormat
    {
        /// <summary>
        /// Plain text format.
        /// </summary>
        PlainText,

        /// <summary>
        /// JSON format.
        /// </summary>
        Json,

        /// <summary>
        /// Comma-separated values (CSV) format.
        /// </summary>
        Csv
    }
}
