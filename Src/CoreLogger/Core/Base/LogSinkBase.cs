using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using System;
using System.Diagnostics;
using System.Threading;

namespace CoreLogger.Core
{
    /// <summary>
    /// Provides the base functionality for writing log entries to a configurable log target,
    /// including target management, flushing, rolling, settings updates, and resource cleanup.
    /// </summary>
    public abstract class LogSinkBase<T> : ILogSink<T>, IDisposable
    {
        protected LogCategory Settings;

        private readonly ILogWorker Worker;
        protected bool IsTargetOpen;
        private volatile bool IsDisposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="LogSinkBase{T}"/> class
        /// using the specified logging settings.
        /// </summary>
        /// <param name="settings">The logging settings used to configure the sink.</param>
        protected LogSinkBase(LogCategory settings)
        {
            Settings = settings;
            Worker = LogWorkerProvider.Create(settings.LogName, settings.WorkerMode);
        }

        /// <summary>
        /// Adds a log entry to the sink for writing.
        /// </summary>
        /// <param name="entry">The log entry to write.</param>
        public void AddEntry(T entry)
        {
            if (IsDisposed) return;
            Worker.Enqueue(() => WriteLineInternal(entry));
        }

        /// <summary>
        /// Flushes any buffered log data to the target. 
        /// Used for only non database sink
        /// </summary>
        public void Flush()
        {
            if (IsDisposed) return;
            using (var signal = new ManualResetEventSlim(false))
            {
                Worker.Enqueue(() =>
                {
                    try
                    {
                        FlushTarget();
                    }
                    catch (Exception ex)
                    {
                        InternalDiagnostics.Report(Settings.LogName, ex.ToString());
                    }
                }, signal);
                signal.Wait(TimeSpan.FromSeconds(5));
            }
        }

        /// <summary>
        /// Releases the resources used by the log sink.
        /// </summary>
        public virtual void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;

            Flush();

            using (var signal = new ManualResetEventSlim(false))
            {
                Worker.Enqueue((Action)(() =>
                {
                    if (IsTargetOpen) this.ReleaseHandle();
                    IsTargetOpen = false;
                }), signal);
                signal.Wait(TimeSpan.FromSeconds(5));
            }

            Worker.ReleaseHandle();
        }

        /// <summary>
        /// Rolls the current logging period and prepares the sink for the new period.
        /// </summary>
        public void RollPeriod()
        {
            if (IsDisposed)
                return;

            Worker.Enqueue((Action)(() =>
            {
                try
                {
                    if (!IsTargetOpen) return;

                    if (!this.ReleaseHandle())
                    {
                        InternalDiagnostics.Report(Settings.LogName,"Failed to close target during period rollover.");
                    }

                    IsTargetOpen = false;

                    OnPeriodRolled();
                }
                catch (Exception ex)
                {
                    InternalDiagnostics.Report(Settings.LogName, ex.ToString());
                }
            }));
        }

        /// <summary>
        /// Updates the sink configuration and optionally forces a target rollover.
        /// </summary>
        /// <param name="newSettings">The new logging settings.</param>
        /// <param name="isForcedRollOver">
        /// A value indicating whether the target should be rolled over even when
        /// the settings do not otherwise require a rollover.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the settings were updated; otherwise, <see langword="false"/>.
        /// </returns>
        public bool SetSettings(LogCategory newSettings, bool isForcedRollOver)
        {
            if (IsSettingsChanged(newSettings) || isForcedRollOver)
            {
                Settings = newSettings;
                RollTarget();
                EnsureTargetOpen(true);
                return true;
            }
            return false;
        }


        private void WriteLineInternal(T logEntry)
        {
            try
            {
                EnsureTargetOpen(false);
                if(GetCurrentTargetSizeBytes() >= Math.Max(1, Settings.MaxFileSizeBytes))
                {
                    RollTarget();
                    EnsureTargetOpen(true);
                }
                WriteLogEntry(logEntry);
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
            }
        }

        private void EnsureTargetOpen(bool rollTarget)
        {
            if (IsTargetOpen) return;
            if (OpenTargetHandle(rollTarget))
            {
                IsTargetOpen = true;
            }
        }

        private void RollTarget()
        {
            if (!IsTargetOpen) return;

            var closed = ReleaseHandle();

            if (!closed)
                InternalDiagnostics.Report(Settings.LogName, $"Roll incomplete (closed={closed})");

            IsTargetOpen = false;
        }

        /// <summary>
        /// Determines whether the specified settings differ from the current sink settings
        /// in a way that requires the target to be updated or rolled over.
        /// </summary>
        /// <param name="newSettings">The new logging settings to compare.</param>
        /// <returns>
        /// <see langword="true"/> if the settings have changed; otherwise, <see langword="false"/>.
        /// </returns>
        protected abstract bool IsSettingsChanged(LogCategory newSettings);

        /// <summary>
        /// Opens the target used by the sink for writing.
        /// </summary>
        /// <param name="rollTarget">
        /// A value indicating whether the target should be rolled as part of opening it.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the target was opened successfully; otherwise, <see langword="false"/>.
        /// </returns>
        protected abstract bool OpenTargetHandle(bool rollTarget);

        /// <summary>
        /// Releases the handle associated with the current logging target.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the handle was released successfully; otherwise, <see langword="false"/>.
        /// </returns>
        public abstract bool ReleaseHandle();

        /// <summary>
        /// Writes a log entry to the configured target.
        /// </summary>
        /// <param name="logEntry">The log entry to write.</param>
        protected abstract void WriteLogEntry(T logEntry);

        /// <summary>
        /// Flushes any buffered data maintained by the target.
        /// </summary>
        protected abstract void FlushTarget();

        /// <summary>
        /// Gets the current size of the target in bytes.
        /// </summary>
        /// <returns>The current target size in bytes.</returns>
        protected abstract long GetCurrentTargetSizeBytes();

        /// <summary>
        /// Performs target-specific actions after the logging period has been rolled.
        /// </summary>
        protected abstract void OnPeriodRolled();
    }
}
