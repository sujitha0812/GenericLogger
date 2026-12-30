using CoreLogger.Core;
using CoreLogger.Manager;

namespace CoreLogger.UI.TestApp
{
    /// <summary>Abstraction over "however entries actually get written," so
    /// PerfTestRunner doesn't depend on LogManager's exact shape directly.</summary>
    public interface ILogWriteTarget
    {
        void Write(string categoryKey, LogEntryBase entry);
    }

    /// <summary>
    /// Default adapter onto CoreLogger.Manager.LogManager. This assumes
    /// LogManager exposes a static ProcessorCollection dictionary keyed by
    /// category name, whose values expose Write(LogEntryBase) - matching
    /// LogEntryProcessor&lt;T&gt;.Write(LogEntryBase entry) elsewhere in this
    /// project. If your current LogManager's public write API differs
    /// (e.g. an instance method, a different dictionary name), this is the
    /// one class to change - nothing else in the perf-test feature needs to
    /// know about it.
    /// </summary>
    public sealed class LogManagerWriteTarget : ILogWriteTarget
    {
        public void Write(string categoryKey, LogEntryBase entry)
        {
            LogManager.ProcessorCollection[categoryKey].Log(entry);
        }
    }
}
