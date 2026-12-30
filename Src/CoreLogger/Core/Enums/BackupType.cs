namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the type of backup performed for log files.
    /// </summary>
    public enum BackupType
    {
        /// <summary>
        /// Creates a complete backup of the source data.
        /// </summary>
        Full,

        /// <summary>
        /// Backs up data changed since the last full backup.
        /// </summary>
        Differential,

        /// <summary>
        /// Backs up data changed since the last backup.
        /// </summary>
        Incremental
    }
}
