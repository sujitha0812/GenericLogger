namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the mechanism used to maintain correlation information
    /// across logging operations.
    /// </summary>
    public enum CorrelationMode
    {
        /// <summary>
        /// Maintains correlation information using <see cref="System.Threading.AsyncLocal{T}"/>.
        /// </summary>
        AsyncLocal
    }
}
