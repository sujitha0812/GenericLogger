namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the severity level of a log entry.
    /// </summary>
    public enum LogLevel
    {
        /// <summary>
        /// Detailed diagnostic information used for tracing execution.
        /// </summary>
        Trace = 0,

        /// <summary>
        /// Information useful for debugging the application.
        /// </summary>
        Debug = 1,

        /// <summary>
        /// General informational message about application activity.
        /// </summary>
        Info = 2,

        /// <summary>
        /// Indicates a potentially unexpected condition that does not prevent operation.
        /// </summary>
        Warning = 3,

        /// <summary>
        /// Indicates an error that affects an operation.
        /// </summary>
        Error = 4,

        /// <summary>
        /// Indicates a severe error requiring immediate attention.
        /// </summary>
        Critical = 5
    }
}
