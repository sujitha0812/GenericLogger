using CoreLogger.Core;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Provides a shared, thread-safe background worker for asynchronously processing queued logging operations, 
    /// with reference-counted lifecycle management, exception handling, and optional completion signaling.
    /// </summary>
    public sealed class SharedLogWorker : ILogWorker
    {
        public static readonly SharedLogWorker Instance = new SharedLogWorker();

        private readonly object RefCountLock = new object();
        private BlockingCollection<WorkItem> Queue = new BlockingCollection<WorkItem>();
        private readonly Thread Thread;
        private const string OwnerKey = "SharedWorker";
        private int RefCount;

        private SharedLogWorker()
        {
            Thread = new Thread(ProcessQueue)
            {
                IsBackground = true,
                Name = "CoreLogger.SharedWorker"
            };

            Thread.Start();
        }

        public void Acquire()
        {
            lock (RefCountLock) { RefCount++; }
        }

        public void Enqueue(Action workItem, ManualResetEventSlim signal = null) =>
            Queue.Add(new WorkItem { LogAction = workItem, Signal = signal });

        public void ReleaseHandle()
        {
            lock (RefCountLock)
            {
                RefCount--;
                if (RefCount > 0) return; 
            }

            Queue.CompleteAdding();
            Thread.Join(TimeSpan.FromSeconds(5));
        }

        private void ProcessQueue()
        {
            foreach (var item in Queue.GetConsumingEnumerable())
            {
                try
                {
                    item.LogAction?.Invoke();
                }
                catch (Exception ex)
                {
                    InternalDiagnostics.Report(OwnerKey, ex.ToString());
                }
                finally
                {
                    item.Signal?.Set();
                }
            }
        }
    }
}
