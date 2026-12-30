using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    public sealed class PerformanceLogEntry : LogEntryBase
    {
        /// <summary>
        /// Name of the process or logical operation group being measured.
        /// Example: InspectionCycle, CameraProcessing.
        /// </summary>
        [CsvOrder(5)]
        public string ProcessName { get; set; }

        /// <summary>
        /// Performance metrics indexed by operation name.
        /// </summary>
        public IDictionary<string, PerformanceMetric> Metrics { get; } = new Dictionary<string, PerformanceMetric>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Adds a performance metric.
        /// </summary>
        public void AddMetric(PerformanceMetric metric)
        {
            if (metric == null)
                throw new ArgumentNullException(nameof(metric));

            if (string.IsNullOrWhiteSpace(metric.OperationName))
                throw new ArgumentException("Performance metric must have an OperationName.", nameof(metric));

            Metrics[metric.OperationName] = metric;
        }

        /// <summary>
        /// Gets a metric by operation name.
        /// Returns null when the operation is not present.
        /// </summary>
        public PerformanceMetric GetMetric(string operationName)
        {
            if (string.IsNullOrWhiteSpace(operationName))
                return null;

            Metrics.TryGetValue(operationName, out var metric);
            return metric;
        }

        /// <summary>
        /// Returns true when a metric exists for the specified operation.
        /// </summary>
        public bool ContainsMetric(string operationName)
        {
            return !string.IsNullOrWhiteSpace(operationName) && Metrics.ContainsKey(operationName);
        }

        public void StartProcess(string operationName)
        {
            var metric = GetMetric(operationName);
            metric.StartProcess();
        }

        public void StopProcess(string operationName)
        {
            var metric = GetMetric(operationName);
            metric.StopProcess();
        }
    }
}
