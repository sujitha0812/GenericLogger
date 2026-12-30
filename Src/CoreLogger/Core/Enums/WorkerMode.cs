namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies how log entries are processed by logging workers.
    /// </summary>
    public enum WorkerMode
    {
        /// <summary>
        /// Uses a dedicated worker for the logging category.
        /// </summary>
        Dedicated,

        /// <summary>
        /// Uses a shared worker for multiple logging categories.
        /// </summary>
        Common
    }
}
