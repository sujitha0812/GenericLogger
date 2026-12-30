namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the type of logging target used to store log entries.
    /// </summary>
    public enum SinkMode
    {
        /// <summary>
        /// Stores log entries in files.
        /// </summary>
        File,

        /// <summary>
        /// Stores log entries in a database.
        /// </summary>
        Database
    }
}
