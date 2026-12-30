using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace CoreLogger.UI.TestApp
{

    public static class LoggerPerformance
    {
        public static void RunByRecordCount(
            int threadCount,
            int recordsPerThread,
            string csvPath,
            Action logAction)
        {
            if (threadCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(threadCount));

            if (recordsPerThread <= 0)
                throw new ArgumentOutOfRangeException(nameof(recordsPerThread));

            if (logAction == null)
                throw new ArgumentNullException(nameof(logAction));

            var results = new List<PerformanceEntry>[threadCount];
            var threads = new Thread[threadCount];

            // Warm-up before measurement
            logAction();

            for (int i = 0; i < threadCount; i++)
            {
                int workerIndex = i;

                threads[i] = new Thread(() =>
                {
                    results[workerIndex] = RunWorker(
                        workerIndex,
                        recordsPerThread,
                        logAction);
                });

                threads[i].IsBackground = false;
                threads[i].Start();
            }

            for (int i = 0; i < threadCount; i++)
            {
                threads[i].Join();
            }

            // CSV writing happens AFTER performance measurement
            WriteCsv(csvPath, results);
        }

        public static void RunByDuration(
            int threadCount,
            int durationSeconds,
            string csvPath,
            Action logAction)
        {
            if (threadCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(threadCount));

            if (durationSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));

            if (logAction == null)
                throw new ArgumentNullException(nameof(logAction));

            var results = new List<PerformanceEntry>[threadCount];
            var threads = new Thread[threadCount];

            // Warm-up
            logAction();

            var startEvent = new ManualResetEventSlim(false);
            var duration = TimeSpan.FromSeconds(durationSeconds);

            for (int i = 0; i < threadCount; i++)
            {
                int workerIndex = i;

                threads[i] = new Thread(() =>
                {
                    startEvent.Wait();

                    results[workerIndex] = RunWorkerByDuration(
                        workerIndex,
                        duration,
                        logAction);
                });

                threads[i].IsBackground = false;
                threads[i].Start();
            }

            // Start all workers at approximately the same time
            startEvent.Set();

            for (int i = 0; i < threadCount; i++)
            {
                threads[i].Join();
            }

            // CSV writing happens AFTER performance measurement
            WriteCsv(csvPath, results);
        }

        private static List<PerformanceEntry> RunWorker(
            int workerIndex,
            int recordCount,
            Action logAction)
        {
            int threadId = Thread.CurrentThread.ManagedThreadId;

            var results = new List<PerformanceEntry>(recordCount);

            for (int record = 1; record <= recordCount; record++)
            {
                results.Add(
                    MeasureEntry(
                        workerIndex,
                        threadId,
                        record,
                        logAction));
            }

            return results;
        }

        private static List<PerformanceEntry> RunWorkerByDuration(
            int workerIndex,
            TimeSpan duration,
            Action logAction)
        {
            int threadId = Thread.CurrentThread.ManagedThreadId;

            // Capacity is intentionally not specified because
            // the number of records is unknown in duration mode.
            var results = new List<PerformanceEntry>();

            Stopwatch durationTimer = Stopwatch.StartNew();

            int record = 0;

            while (durationTimer.Elapsed < duration)
            {
                record++;

                results.Add(
                    MeasureEntry(
                        workerIndex,
                        threadId,
                        record,
                        logAction));
            }

            return results;
        }

        private static PerformanceEntry MeasureEntry(
            int workerIndex,
            int threadId,
            int record,
            Action logAction)
        {
            long startTimestamp = Stopwatch.GetTimestamp();

            Exception exception = null;

            try
            {
                logAction();
            }
            catch (Exception ex)
            {
                exception = ex;
            }

            long endTimestamp = Stopwatch.GetTimestamp();

            long elapsedTicks =
                endTimestamp - startTimestamp;

            double elapsedSeconds =
                (double)elapsedTicks / Stopwatch.Frequency;

            double elapsedMilliseconds =
                elapsedSeconds * 1000.0;

            return new PerformanceEntry
            {
                WorkerIndex = workerIndex,
                ThreadId = threadId,
                Record = record,
                StartTimestamp = startTimestamp,
                EndTimestamp = endTimestamp,
                ElapsedTicks = elapsedTicks,
                ElapsedMilliseconds = elapsedMilliseconds,
                ElapsedSeconds = elapsedSeconds,
                StopwatchFrequency = Stopwatch.Frequency,
                Status = exception == null
                    ? "Success"
                    : "Failed"
            };
        }

        private static void WriteCsv(
            string csvPath,
            List<PerformanceEntry>[] results)
        {
            string directory = Path.GetDirectoryName(csvPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var builder = new StringBuilder();

            builder.AppendLine(
                "WorkerIndex," +
                "ThreadId," +
                "Record," +
                "StartTimestamp," +
                "EndTimestamp," +
                "ElapsedTicks," +
                "ElapsedMilliseconds," +
                "ElapsedSeconds," +
                "StopwatchFrequency," +
                "Status");

            foreach (List<PerformanceEntry> workerResults in results)
            {
                if (workerResults == null)
                    continue;

                foreach (PerformanceEntry entry in workerResults)
                {
                    builder.Append(entry.WorkerIndex);
                    builder.Append(',');
                    builder.Append(entry.ThreadId);
                    builder.Append(',');
                    builder.Append(entry.Record);
                    builder.Append(',');
                    builder.Append(entry.StartTimestamp);
                    builder.Append(',');
                    builder.Append(entry.EndTimestamp);
                    builder.Append(',');
                    builder.Append(entry.ElapsedTicks);
                    builder.Append(',');
                    builder.Append(
                        entry.ElapsedSeconds.ToString(
                            "G17",
                            System.Globalization.CultureInfo.InvariantCulture));
                    builder.Append(',');
                    builder.Append(entry.StopwatchFrequency);
                    builder.Append(',');
                    builder.Append(entry.Status);
                    builder.AppendLine();
                }
            }

            // Only one file operation after the benchmark
            File.WriteAllText(
                csvPath,
                builder.ToString(),
                Encoding.UTF8);
        }

        public sealed class PerformanceEntry
        {
            public int WorkerIndex { get; set; }

            public int ThreadId { get; set; }

            public int Record { get; set; }

            public long StartTimestamp { get; set; }

            public long EndTimestamp { get; set; }

            public long ElapsedTicks { get; set; }

            public double ElapsedMilliseconds { get; set; }

            public double ElapsedSeconds { get; set; }

            public long StopwatchFrequency { get; set; }

            public string Status { get; set; }
        }
    }
}
