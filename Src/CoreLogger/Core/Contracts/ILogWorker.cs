using System;
using System.Threading;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for processing log entries and coordinating
    /// their delivery to a logging sink.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="Infrastructure.SharedLogWorker"/> and <see cref="Infrastructure.DedicatedLogWorker"/>.
    /// </remarks>
    public interface ILogWorker
    {
        void Enqueue(Action workItem, ManualResetEventSlim signal = null);
        void ReleaseHandle();
    }
}
