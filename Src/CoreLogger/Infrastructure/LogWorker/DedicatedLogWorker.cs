using CoreLogger.Core;
using System;
using System.Collections.Concurrent;
using System.Threading;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Provides an isolated background worker for asynchronously processing logging operations on a dedicated thread, 
    /// with per-owner diagnostics, completion signaling, and safe lifecycle management.
    /// </summary>
    public sealed class DedicatedLogWorker : ILogWorker
    {
        private readonly BlockingCollection<WorkItem> Queue = new BlockingCollection<WorkItem>();
        private readonly Thread Thread;
        private readonly string OwnerKey;
        private bool IsReleased;

        public DedicatedLogWorker(string ownerKey)
        {
            OwnerKey = ownerKey;
            Thread = new Thread(ProcessQueue) { IsBackground = true, Name = $"CoreLogger.{ownerKey}" };
            Thread.Start();
        }

        public void Enqueue(Action workItem, ManualResetEventSlim signal = null) =>
            Queue.Add(new WorkItem { LogAction = workItem, Signal = signal });

        public void ReleaseHandle()
        {
            if (IsReleased) return; 

            IsReleased = true;
            Queue.CompleteAdding();
            Thread.Join(TimeSpan.FromSeconds(5));
            Queue.Dispose();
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
