using System;

namespace CoreLogger.Infrastructure
{
    internal sealed class LogRecord
    {
        public long Id { get; set; }

        public DateTime InsertedAt { get; set; }

        public string Category { get; set; }

        public string RawLine { get; set; }
    }
}