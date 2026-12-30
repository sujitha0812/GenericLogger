using CoreLogger.Core;
using CoreLogger.Infrastructure;

namespace CoreLogger.Manager
{
    /// <summary>
    /// Resolves the ILogWorker a sink should use, based on its category's
    /// configured WorkerMode. This is the one place that decides Dedicated
    /// vs Common - LogSinkBase&lt;T&gt; just consumes whatever comes back.
    /// </summary>
    public static class LogWorkerProvider
    {
        public static ILogWorker Create(string ownerKey, WorkerMode mode)
        {
            if (mode == WorkerMode.Common)
            {
                SharedLogWorker.Instance.Acquire();
                return SharedLogWorker.Instance;
            }

            return new DedicatedLogWorker(ownerKey);
        }
    }
}
