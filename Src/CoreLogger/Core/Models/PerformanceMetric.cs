using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

namespace CoreLogger.Core
{
    public class PerformanceMetric
    {
        public string OperationName { get; set; }

        public long StartTick { get; private set; }

        public long EndTick { get; private set; }

        public double ElapsedMilliseconds { get; private set; }

        public double ElapsedTicks { get; private set; }

        public long? ItemsProcessed { get; set; }

        public double? ItemsPerSecond { get; private set; }

        public double? CpuUsagePercent { get; set; }

        public long? MemoryUsageBytes { get; set; }

        public void StartProcess()
        {
            StartTick = Stopwatch.GetTimestamp();
            EndTick = 0;
            ElapsedMilliseconds = 0;
            ItemsPerSecond = null;
        }

        public void StopProcess()
        {
            EndTick = Stopwatch.GetTimestamp();

            if (EndTick <= StartTick)
            {
                ElapsedMilliseconds = 0;
                ItemsPerSecond = null;
                return;
            }

            long elapsedTicks = EndTick - StartTick;
            ElapsedMilliseconds = elapsedTicks * 1000.0 / Stopwatch.Frequency;

            if (ItemsProcessed.HasValue && ElapsedMilliseconds > 0)
            {
                ItemsPerSecond = ItemsProcessed.Value / (ElapsedMilliseconds / 1000.0);
            }
        }
    }
}
