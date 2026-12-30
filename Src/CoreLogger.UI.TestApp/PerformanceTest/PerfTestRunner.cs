using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreLogger.Core;

namespace CoreLogger.UI.TestApp
{
    /// <summary>
    /// Runs settings.ThreadCount concurrent workers writing log entries built
    /// by entryFactory, timing each individual write and aggregating the
    /// result once every thread has stopped (either it hit EntriesPerThread,
    /// in FixedCount mode, or the token was cancelled, in Continuous mode).
    /// </summary>
    public sealed class PerfTestRunner
    {
        private readonly ILogWriteTarget _writeTarget;

        public PerfTestRunner(ILogWriteTarget writeTarget)
        {
            _writeTarget = writeTarget;
        }

        /// <param name="entryFactory">Builds one fresh entry per write. Takes a
        /// process-wide sequence number so generated entries are distinguishable
        /// (e.g. appended to Message/EntityId) even under high concurrency.</param>
        public async Task<PerfTestResult> RunAsync(
            PerfTestSettings settings,
            Func<int, LogEntryBase> entryFactory,
            IProgress<PerfProgress> progress,
            CancellationToken cancellationToken)
        {
            var threadResults = new ThreadResult[settings.ThreadCount];
            var sharedSequence = new SequenceCounter();
            var overallStopwatch = Stopwatch.StartNew();

            var tasks = new Task[settings.ThreadCount];
            for (int t = 0; t < settings.ThreadCount; t++)
            {
                int threadIndex = t;
                tasks[t] = Task.Run(
                    () => RunSingleThread(threadIndex, settings, entryFactory, sharedSequence, progress, cancellationToken, threadResults),
                    CancellationToken.None); // the loop itself checks the token - no need to also cancel the Task
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);

            overallStopwatch.Stop();
            return Aggregate(threadResults, overallStopwatch.Elapsed);
        }

        private void RunSingleThread(
            int threadIndex,
            PerfTestSettings settings,
            Func<int, LogEntryBase> entryFactory,
            SequenceCounter sequence,
            IProgress<PerfProgress> progress,
            CancellationToken cancellationToken,
            ThreadResult[] results)
        {
            var latencies = new List<double>(
                settings.Mode == PerfTestMode.FixedCount ? Math.Max(1, settings.EntriesPerThread) : 256);

            int written = 0;
            int errors = 0;
            var stopwatch = new Stopwatch();

            // FixedCount: loop EntriesPerThread times. Continuous: loop until
            // the token is cancelled - int.MaxValue with the cancellation check
            // below is what makes that "until Stopped" rather than "forever
            // regardless of Stop", matching the Start/Stop mode you asked for.
            int target = settings.Mode == PerfTestMode.FixedCount ? settings.EntriesPerThread : int.MaxValue;

            for (int i = 0; i < target; i++)
            {
                if (cancellationToken.IsCancellationRequested) break;

                var entry = entryFactory(sequence.Next());

                stopwatch.Restart();
                try
                {
                    _writeTarget.Write(settings.CategoryKey, entry);
                    stopwatch.Stop();
                    latencies.Add(stopwatch.Elapsed.TotalMilliseconds);
                    written++;
                }
                catch
                {
                    stopwatch.Stop();
                    errors++;
                }

                if (written % 100 == 0)
                    progress?.Report(new PerfProgress(threadIndex, written, errors));
            }

            results[threadIndex] = new ThreadResult
            {
                ThreadIndex = threadIndex,
                ManagedThreadId = Thread.CurrentThread.ManagedThreadId,
                EntriesWritten = written,
                Errors = errors,
                AverageLatencyMs = latencies.Count > 0 ? latencies.Average() : 0,
                MinLatencyMs = latencies.Count > 0 ? latencies.Min() : 0,
                MaxLatencyMs = latencies.Count > 0 ? latencies.Max() : 0
            };

            progress?.Report(new PerfProgress(threadIndex, written, errors)); // final tick
        }

        private static PerfTestResult Aggregate(ThreadResult[] threadResults, TimeSpan elapsed)
        {
            var completed = threadResults.Where(r => r != null).ToList();
            int totalRecords = completed.Sum(r => r.EntriesWritten);
            int totalErrors = completed.Sum(r => r.Errors);

            // Weighted by entries-per-thread, so a thread that wrote more
            // entries influences the overall average proportionally more.
            double averageLatency = totalRecords > 0
                ? completed.Sum(r => r.AverageLatencyMs * r.EntriesWritten) / totalRecords
                : 0;

            return new PerfTestResult
            {
                TotalRecords = totalRecords,
                TotalErrors = totalErrors,
                Elapsed = elapsed,
                ThroughputPerSecond = elapsed.TotalSeconds > 0 ? totalRecords / elapsed.TotalSeconds : 0,
                AverageLatencyMs = averageLatency,
                MinLatencyMs = completed.Count > 0 ? completed.Min(r => r.MinLatencyMs) : 0,
                MaxLatencyMs = completed.Count > 0 ? completed.Max(r => r.MaxLatencyMs) : 0,
                ThreadResults = completed.OrderBy(r => r.ThreadIndex).ToList()
            };
        }

        /// <summary>Thread-safe, allocation-free counter shared across all worker threads.</summary>
        private sealed class SequenceCounter
        {
            private int _value;
            public int Next() => Interlocked.Increment(ref _value);
        }
    }
}
