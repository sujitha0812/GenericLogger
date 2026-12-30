using System;
using System.Collections.Generic;
using CoreLogger.Infrastructure;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the base functionality for processing log entries, including logging,
    /// period rolling, flushing, audit-chain verification, configuration updates,
    /// and resource management.
    /// </summary>
    public abstract class LogEntryProcessorBase : IDisposable
    {
        public virtual LogCategory Settings { get; protected set; }
        protected LogEntryProcessorBase(LogCategory settings)
        {
            Settings = settings;
        }

        /// <summary>
        /// Processes and writes the specified log entry.
        /// </summary>
        /// <param name="entry">The log entry to process.</param>
        /// <returns>
        /// The formatted representation or result of the processed log entry.
        /// </returns>
        public abstract string Log(LogEntryBase entry);

        /// <summary>
        /// Rolls the current logging period and prepares the processor for the next period.
        /// </summary>
        public abstract void RollPeriod();

        /// <summary>
        /// Flushes any buffered log data to its underlying destination.
        /// </summary>
        public abstract void Flush();

        /// <summary>
        /// Verifies the integrity of the audit log entries using the configured
        /// audit-chain mechanism.
        /// </summary>
        /// <param name="entries">
        /// The audit log entries to verify.
        /// </param>
        /// <returns>
        /// The result of the log-file verification.
        /// </returns>
        public abstract LogVerificationReport VerifyChain(List<AuditLogEntry> entries);

        /// <summary>
        /// Updates the processor configuration and optionally forces a log-period rollover.
        /// </summary>
        /// <param name="newSettings">
        /// The new configuration settings to apply.
        /// </param>
        /// <param name="isForcedRollOver">
        /// Indicates whether the configuration update should force a logging-period rollover.
        /// </param>
        internal abstract void UpdateSettings(LogCategory newSettings, bool isForcedRollOver);
       
        /// <summary>
        /// Releases resources used by the log entry processor.
        /// </summary>
        public abstract void Dispose();

        /// <summary>
        /// Releases the active log file or other processor handle.
        /// </summary>
        internal abstract void ReleaseHandle();

        /// <summary>
        /// Updates the formatter and chain service used by the processor.
        /// </summary>
        /// <param name="formatter">
        /// The log formatter used to format log entries.
        /// </param>
        /// <param name="chain">
        /// The chain service used to maintain or verify the audit chain.
        /// </param>
        internal abstract void UpdateProcessor(IFileFormatter formatter, IChainService chain);
    }
}
