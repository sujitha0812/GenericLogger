using CoreLogger.Infrastructure;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for writing log entries of the specified type
    /// to a logging target.
    /// </summary>
    /// <typeparam name="T">The type of log entry handled by the sink.</typeparam>
    /// <remarks>
    /// Implemented by <see cref="LogSinkBase{T}"/>, with concrete implementations
    /// including <see cref="FileSink"/> and <see cref="DatabaseSink"/>.
    /// </remarks>
    public interface ILogSink<T>
    {
        void AddEntry(T entry);
        void Flush();
        void RollPeriod();
        bool ReleaseHandle();
        bool SetSettings(LogCategory newSettings, bool isForcedRollOver);
    }
}
