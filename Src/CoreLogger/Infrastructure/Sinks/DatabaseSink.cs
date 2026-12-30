using CoreLogger.Core;
using CoreLogger.Manager;
using Newtonsoft.Json;
using System;

namespace CoreLogger.Infrastructure
{
    public sealed class DatabaseSink : LogSinkBase<LogEntryBase>
    {
        private readonly string ConnectionString;

        private LogDbContext DBContext;

        public DatabaseSink(LogCategory settings) : base(settings)
        {
            ConnectionString = Settings.ConnectionString;
        }

        protected override bool OpenTargetHandle(bool rollTarget)
        {
            try
            {
                DBContext = new LogDbContext(ConnectionString);
                DBContext.Database.CreateIfNotExists();

                return true;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());

                CloseContext();
                return false;
            }
        }

        public override bool ReleaseHandle()
        {
            try
            {
                CloseContext();
                return true;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
                return false;
            }
        }

        protected override void FlushTarget()
        {
            ;
        }

        protected override void WriteLogEntry(LogEntryBase entry)
        {
            if (DBContext == null) return;

            try
            {
                DBContext.LogRecords.Add(new LogRecord
                {
                    InsertedAt = LogManager.DateTimeProvider.Now,
                    RawLine = JsonConvert.SerializeObject(entry) ?? string.Empty,
                    Category = Settings.LogName,
                });
                DBContext.SaveChanges();
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
                throw;
            }
        }

        protected override long GetCurrentTargetSizeBytes()
        {
            return 0;
        }

        protected override void OnPeriodRolled()
        {
            ;
        }

        private int GetNextLogSequence()
        {
            return 0;
        }

        private void CloseContext()
        {
            DBContext?.Dispose();
            DBContext = null;
        }

        protected override bool IsSettingsChanged(LogCategory newSettings)
        {
            return Settings.ConnectionString != newSettings.ConnectionString
                || Settings.FlushMode != newSettings.FlushMode
                || Settings.EnableFileSizeRotation != newSettings.EnableFileSizeRotation
                || Settings.MaxFileSizeBytes != newSettings.MaxFileSizeBytes;
        }
    }
}