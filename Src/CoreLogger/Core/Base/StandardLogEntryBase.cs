using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Represents the standard log entry containing the source, log level,
    /// message, and optional exception details.
    /// </summary>
    public class StandardLogEntryBase : LogEntryBase
    {
        [CsvOrder(5)]
        public string Source { get; set; }

        [CsvOrder(6)]
        public LogLevel Level { get; set; } = LogLevel.Info;

        [CsvOrder(7)]
        public string Message { get; set; }

        [CsvOrder(8)]
        public Exception Exception { get; set; }
    }
}
