namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies when buffered log data is flushed to the target.
    /// </summary>
    public enum FlushMode
    {
        /// <summary>
        /// Flushes log data immediately after it is written.
        /// </summary>
        Immediate,

        /// <summary>
        /// Buffers log data and flushes it according to the configured buffer policy.
        /// </summary>
        Buffer
    }
}
