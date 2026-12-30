using System.Collections.Generic;

namespace CoreLogger.UI.TestApp
{
    /// <summary>How the run terminates: a fixed number of entries per thread,
    /// or free-running until StopCommand cancels it.</summary>
    public enum PerfTestMode
    {
        FixedCount,
        Continuous
    }

    /// <summary>Which entry type the test writes.</summary>
    public enum LogEntryTypeSelection
    {
        Standard,
        Audit
    }

    /// <summary>Fixed configuration for one run, captured at Start time.</summary>
    public sealed class PerfTestSettings
    {
        public int ThreadCount { get; set; }
        public int EntriesPerThread { get; set; }
        public PerfTestMode Mode { get; set; }
        public string CategoryKey { get; set; }
    }

    /// <summary>Result for a single worker thread, finalized when that thread stops.</summary>
    public sealed class ThreadResult
    {
        public int ThreadIndex { get; set; }
        public int ManagedThreadId { get; set; }
        public int EntriesWritten { get; set; }
        public int Errors { get; set; }
        public double AverageLatencyMs { get; set; }
        public double MinLatencyMs { get; set; }
        public double MaxLatencyMs { get; set; }
    }

    /// <summary>Lightweight progress tick reported roughly every 100 writes per
    /// thread, so the UI can show live counts without per-entry overhead.</summary>
    public sealed class PerfProgress
    {
        public PerfProgress(int threadIndex, int entriesWritten, int errors)
        {
            ThreadIndex = threadIndex;
            EntriesWritten = entriesWritten;
            Errors = errors;
        }

        public int ThreadIndex { get; }
        public int EntriesWritten { get; }
        public int Errors { get; }
    }

    /// <summary>Final aggregated result across every thread, once the run completes.</summary>
    public sealed class PerfTestResult
    {
        public int TotalRecords { get; set; }
        public int TotalErrors { get; set; }
        public System.TimeSpan Elapsed { get; set; }
        public double ThroughputPerSecond { get; set; }
        public double AverageLatencyMs { get; set; }
        public double MinLatencyMs { get; set; }
        public double MaxLatencyMs { get; set; }
        public List<ThreadResult> ThreadResults { get; set; } = new List<ThreadResult>();
    }
}
