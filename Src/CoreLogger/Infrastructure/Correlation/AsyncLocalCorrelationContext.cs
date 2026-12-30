using System;
using System.Threading;
using CoreLogger.Core;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// AsyncLocalCorrelationContext maintains a correlation ID and operation name 
    /// that are automatically available throughout the current asynchronous execution flow. 
    /// It is useful for request tracing, logging, diagnostics, and correlating related operations.
    /// </summary>
    public sealed class AsyncLocalCorrelationContext : ICorrelationContext
    {
        private static readonly AsyncLocal<CorrelationData> Current = new AsyncLocal<CorrelationData>();

        public string CurrentId => Current.Value?.CorrelationId;

        public string OperationName => Current.Value?.OperationName;

        public IDisposable Begin(string operationName)
        {
            var previous = Current.Value;

            Current.Value = new CorrelationData
            {
                CorrelationId = Guid.NewGuid().ToString("N"),
                OperationName = operationName
            };

            return new Scope(previous);
        }

        private sealed class Scope : IDisposable
        {
            private readonly CorrelationData Previous;

            public Scope(CorrelationData previous)
            {
                Previous = previous;
            }

            public void Dispose()
            {
                Current.Value = Previous;
            }
        }

        private sealed class CorrelationData
        {
            public string CorrelationId { get; set; }
            public string OperationName { get; set; }
        }
    }
}
