using System;

namespace CoreLogger.Core
{
    /// <summary>
    /// Common metadata carried by every log entry, regardless of category
    /// </summary>
    public class LogEntryBase
    {
        [CsvOrder(0)]
        public DateTime Timestamp { get; internal set; } = DateTime.Now;

        [CsvOrder(1)]
        public string AppVersion { get; set; }

        [CsvOrder(2)]
        public string Station { get; set; }

        [CsvOrder(3)]
        public int ThreadId { get; set; } = System.Threading.Thread.CurrentThread.ManagedThreadId;

        [CsvOrder(4)]
        public string CorrelationId { get; set; }
    }
}
