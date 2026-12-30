using CoreLogger.Core;
using CoreLogger.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Manager
{
    public class LogEntryProcessor<T> : LogEntryProcessorBase
    {
        private IChainService ChainService;
        protected IFileFormatter FileFormatter;
        protected readonly ILogSink<T> Sink;
        private readonly object WriteLock = new object();

        public string Key => Settings.LogName;

        public LogEntryProcessor(LogCategory settings, IFileFormatter formatter, ILogSink<T> sink, IChainService chainService, string headerLine) : base(settings)
        {
            ChainService = chainService;
            Settings = settings;
            FileFormatter = formatter;
            Sink = sink;
            ConfigureHeader(headerLine);
        }

        public override string Log(LogEntryBase entry)
        {
            lock (WriteLock)
            {
                string hashKey = BeforeWrite(entry);

                switch (Settings.SinkMode)
                {
                    case SinkMode.Database:
                        {
                            var databaseSink = Sink as DatabaseSink;
                            databaseSink.AddEntry(entry);
                            break;
                        }

                    case SinkMode.File:
                    default:
                        {
                            var fileSink = Sink as FileSink;
                            var formatted = FileFormatter.BuildFormat(entry);
                            fileSink.AddEntry(formatted);
                            break;
                        }
                }

                AfterWrite(entry);
                return hashKey;
            }
        }

        public override LogVerificationReport VerifyChain(List<AuditLogEntry> entries)
        {
            return ChainService.VerifyChain(entries);
        }

        internal override void UpdateSettings(LogCategory newSettings, bool isForcedRollOver)
        {
            bool isFileFormatterChanged = FileFormatter.SetTemplate(newSettings.Template);
            if (isFileFormatterChanged || Sink is FileSink fileSink && Settings.FileFormat == FileFormat.Csv && string.IsNullOrWhiteSpace(fileSink.HeaderLine))
            {

                var type = newSettings.IsPerformanceLog
                    ? typeof(PerformanceLogEntry)
                    : newSettings.LogName == MandatoryKeys.Audit.ToString()
                        ? typeof(AuditLogEntry)
                        : typeof(StandardLogEntryBase);

                ConfigureHeader(FileFormatter.BuildHeader(type));
            }


            bool isSinkChanged = Sink.SetSettings(newSettings, isForcedRollOver);
            if (isSinkChanged)
            {
                ChainService.ResetChain();
            }

            bool isEnableChanged = Settings.Enabled != newSettings.Enabled;

            if (isFileFormatterChanged || isSinkChanged || isEnableChanged)
            {
                Settings = newSettings;
            }
        }

        public override void Flush()
        {
            Sink.Flush();
        }

        public override void RollPeriod()
        {
            Sink.RollPeriod();
        }

        public override void Dispose()
        {
            (Sink as IDisposable)?.Dispose();
        }

        internal override void ReleaseHandle()
        {
            Sink.ReleaseHandle();
        }

        protected virtual string BeforeWrite(LogEntryBase entry)
        {
            if(ChainService == null || !Settings.EnableAuditChain || Settings.LogName != MandatoryKeys.Audit.ToString()) return "";
            var audit = entry as AuditLogEntry;
            if (audit == null)
            {
                InternalDiagnostics.Report(Settings.LogName, "AuditLogCategory received a plain LogEntry. Use LogManager.LogAudit(AuditLogEntry) for Audit writes.");
            }
            return ChainService.Assign(audit);
        }

        protected virtual void AfterWrite(LogEntryBase entry)
        {

        }

        private void ConfigureHeader(string headerLine)
        {
            if (Sink is FileSink fileSink)
                fileSink.HeaderLine = headerLine;
        }

        internal override void UpdateProcessor(IFileFormatter formatter, IChainService chain)
        {
            if (formatter != null)
                FileFormatter = formatter;

            if (chain != null)
                ChainService = chain;
        }
    }
}
