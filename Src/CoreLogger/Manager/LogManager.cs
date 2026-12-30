using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Manager
{
    public static class LogManager
    {
        private static CancellationTokenSource backupCts;
        private static CancellationTokenSource hashVerificationCts;

        public static event EventHandler<BackupResult> BackupCompleted;
        public static event EventHandler<LogVerificationReport> HashChainVerifyUpdate;
        public static event EventHandler<ProcessStatus> HashChainVerifyComplete;

        public static bool IsHashVerifying { get; private set; }
        public static bool IsBackupRunning { get; private set; }

        public static IDateTimeProvider DateTimeProvider;

        public static XmlConfigLoader ConfigLoader;
        public static Exception LastError { get; set; }

        internal static LogSettingsConfig LogSettingsConfig;
        private static readonly object _sync = new object();

        private static string ConfigPath;
        public static LogMetadataManager MetadataHandler;
        internal static ConcurrentDictionary<string, LogEntryProcessorBase> ProcessorCollection;
        internal static RollingPeriodHandler RollingPeriodHandler;
        private static ICorrelationContext Correlation;

        private static string AppVersion;
        private static string Station;

        public static bool IsInitialized { get; private set; }
        private static bool _shutdown;

        public static bool Initialize(string configPath, string station)
        {
            lock (_sync)
            {
                if (IsInitialized) return true;

                if (string.IsNullOrWhiteSpace(configPath))
                    throw new ArgumentException("Configuration path cannot be null or empty.", nameof(configPath));

                ProcessorCollection = new ConcurrentDictionary<string, LogEntryProcessorBase>(StringComparer.OrdinalIgnoreCase);
                AppVersion = GetApplicationVersion();
                if (!string.IsNullOrWhiteSpace(station))
                    Station = station;

                try
                {
                    ConfigLoader = new XmlConfigLoader();
                    LogSettingsConfig = ConfigLoader.Load(configPath);
                    DateTimeProvider = new SystemDateTimeProvider();

                    MetadataHandler = new LogMetadataManager();
                    Correlation = ResolveCorrelation(LogSettingsConfig.CorrelationMode);

                    RollingPeriodHandler = new RollingPeriodHandler(LogSettingsConfig.RollingPeriod);
                    RollingPeriodHandler.PeriodRolled += OnPeriodRolled;
                    RollingPeriodHandler.Initialize();

                    LogPathManager.Initialize(LogSettingsConfig.DefaultLogPath);
                    foreach (var settings in LogSettingsConfig.LogContainers)
                    {
                        if (string.IsNullOrWhiteSpace(settings.LogPath))
                            settings.LogPath = LogSettingsConfig.DefaultLogPath;
                        RegisterCategory(ResolveProcessor(settings));
                        LogPathManager.RegisterCategoryPath(settings);
                    }
                }
                catch (Exception ex)
                {
                    LastError = ex;
                    return false;
                }

                ConfigPath = configPath;
                _shutdown = false;
                return IsInitialized = true;
            }
        }

        public static void SaveConfig(LogSettingsConfig newSettingsConfig, string filePath = null)
        {
            if (filePath == null || filePath == ConfigLoader.LastFilePath)
            {
                bool isForcedRollOver = false;
                if (newSettingsConfig.RollingPeriod != LogSettingsConfig.RollingPeriod)
                {
                    isForcedRollOver = true;
                    RollingPeriodHandler.PeriodRolled -= OnPeriodRolled;
                    RollingPeriodHandler.Dispose();

                    RollingPeriodHandler = new RollingPeriodHandler(newSettingsConfig.RollingPeriod);
                    RollingPeriodHandler.PeriodRolled += OnPeriodRolled;
                    RollingPeriodHandler.Initialize();
                    LogSettingsConfig.RollingPeriod = newSettingsConfig.RollingPeriod;
                }

                foreach (var newSettings in newSettingsConfig.LogContainers)
                {
                    if (ProcessorCollection.TryGetValue(newSettings.LogName, out LogEntryProcessorBase processor))
                    {
                        UpdateProcessor(processor, newSettings, isForcedRollOver);
                    }
                    try
                    {
                        LogPathManager.RegisterCategoryPath(newSettings);
                    }
                    catch (Exception ex)
                    {
                        ;
                    }
                }
                ConfigLoader.Save(newSettingsConfig, ConfigPath);
            }
            else
            {
                ConfigLoader.Save(newSettingsConfig, filePath);
            }
        }

        private static void UpdateProcessor(LogEntryProcessorBase processor, LogCategory newSettings, bool isForcedRollOver)
        {
            var settings = processor.Settings;

            bool shouldReAssignProcessor = false;

            IFileFormatter formatter = null;
            IChainService chain = null;

            if (settings.FileFormat != newSettings.FileFormat)
            {
                formatter = ResolveFormatter(newSettings);
                shouldReAssignProcessor = true;
            }

            if (settings.ChainServiceType != newSettings.ChainServiceType)
            {
                chain = ResolveChainService(newSettings);
                shouldReAssignProcessor = true;
            }

            if (shouldReAssignProcessor)
                processor.UpdateProcessor(formatter, chain);

            processor.UpdateSettings(newSettings, isForcedRollOver);
        }

        public static IDisposable BeginOperation(string correlationId)
        {
            EnsureInitialized();
            return Correlation.Begin(correlationId);
        }

        public static LogSettingsConfig GetLogSettingsConfig()
        {
            return LogSettingsConfig?.DeepClone();
        }

        #region Logger

        public static void Log(string category, LogLevel level, string message, Exception ex = null, string source = null)
        {
            EnsureInitialized();

            if (!ProcessorCollection.TryGetValue(category, out var processor))
            {
                // TODO: 
                return;
            }

            if (processor.Settings.IsPerformanceLog || !processor.Settings.Enabled)
            {
                return;
            }

            if (ex != null && string.IsNullOrWhiteSpace(ex.Message))
            {
                ex = null;
            }

            var entry = CreateLogEntry(category, level, message, ex, source);

            if (processor.Settings.MinLevel <= level)
            {
                string hashKey = processor.Log(entry);
                if (MandatoryKeys.Audit.ToString() == category)
                {
                    MetadataHandler.UpdateCategoryLastHashKey(category, hashKey);
                }
            }
        }

        public static List<BackupHistoryItem> GetBackupHistory()
        {
            return MetadataHandler.GetBackupHistory();
        }

        public static void Log(string category, LogLevel level, string message)
        {
            Log(category, level, message, null, null);
        }

        public static void Log(string category, LogLevel level, string message, string source)
        {
            Log(category, level, message, null, source);
        }

        public static void Log(string category, LogLevel level, string message, Exception exception)
        {
            Log(category, level, message, exception, null);
        }

        public static void Info(string category, string message, string source = null)
        {
            Log(category, LogLevel.Info, message, null, source);
        }

        public static void Debug(string category, string message, string source = null)
        {
            Log(category, LogLevel.Debug, message, null, source);
        }

        public static void Warning(string category, string message, string source = null)
        {
            Log(category, LogLevel.Warning, message, null, source);
        }

        public static void Error(string category, string message, Exception exception = null, string source = null)
        {
            Log(category, LogLevel.Error, message, exception, source);
        }

        public static void Critical(string category, string message, Exception exception = null, string source = null)
        {
            Log(category, LogLevel.Critical, message, exception, source);
        }

        public static void LogPerformance(string category, PerformanceLogEntry entry)
        {
            EnsureInitialized();

            if (entry == null) return;

            entry.Timestamp = DateTimeProvider.Now;
            entry.AppVersion = AppVersion;
            entry.Station = Station;
            entry.CorrelationId = Correlation?.CurrentId;

            if (ProcessorCollection.TryGetValue(category, out var processor))
            {
                if (processor.Settings.Enabled)
                    processor.Log(entry);
            }
            else
            {
                // TODO: 
            }
        }

        public static void LogAudit(AuditLogEntry entry)
        {
            EnsureInitialized();

            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (!ProcessorCollection.TryGetValue(MandatoryKeys.Audit.ToString(), out var auditProcessor))
            {
                throw new InvalidOperationException("The Audit category is not registered. Audit is mandatory.");
            }

            if (entry.Exception != null && string.IsNullOrWhiteSpace(entry.Exception.Message))
            {
                entry.Exception = null;
            }

            entry.Timestamp = DateTimeProvider.Now;
            entry.AppVersion = AppVersion;
            entry.Station = Station;
            entry.CorrelationId = Correlation?.CurrentId;

            string hashKey = auditProcessor.Log(entry);
            MetadataHandler.UpdateCategoryLastHashKey(MandatoryKeys.Audit.ToString(), hashKey);
        }

        private static LogEntryBase CreateLogEntry(string category, LogLevel level, string message, Exception ex, string source)
        {
            StandardLogEntryBase entry = string.Equals(category, MandatoryKeys.Audit.ToString(), StringComparison.OrdinalIgnoreCase) ? new AuditLogEntry() : new StandardLogEntryBase();

            entry.Timestamp = DateTimeProvider.Now;
            entry.AppVersion = AppVersion;
            entry.Station = Station;
            entry.ThreadId = Thread.CurrentThread.ManagedThreadId;
            entry.CorrelationId = Correlation?.CurrentId;
            entry.Level = level;
            entry.Source = source;
            entry.Message = message;
            entry.Exception = ex;

            return entry;
        }
        #endregion

        #region Backup

        public static void StartBackup(bool isSettingsBackupType, BackupType backupType)
        {
            if (IsBackupRunning) return;

            IsBackupRunning = true;
            backupCts = new CancellationTokenSource();
            Task.Run(() => RunBackupAsync(isSettingsBackupType ? LogSettingsConfig.BackupJob.BackupType : backupType, backupCts.Token));
        }

        public static void CancelBackup()
        {
            if (!IsBackupRunning) return;

            backupCts?.Cancel();
            IsBackupRunning = false;
        }

        private static async Task RunBackupAsync(BackupType backupType, CancellationToken cancellationToken)
        {
            BackupResult result = new BackupResult();
            var backupTime = DateTimeProvider.Now;

            try
            {
                var backupConfig = LogSettingsConfig.BackupJob;
                backupConfig.LastBackup = MetadataHandler.GetLastBackup();
                backupConfig.LastFullBackup = MetadataHandler.GetLastFullBackup();

                var backupStrategy = ResolveBackupStrategy(backupType);

                result = await backupStrategy.BackupAsync(backupConfig, cancellationToken).ConfigureAwait(false);
                if(result.Success && result.FileCount == 0)
                {
                    result = new BackupResult
                    {
                        Success = false,
                        Message = "No more items to backup"
                    };
                    return;
                }

                backupTime = DateTimeProvider.Now;
                if (result.Success)
                {

                    switch (backupType)
                    {
                        case BackupType.Full:
                            MetadataHandler.UpdateLastFullBackup(backupTime);
                            MetadataHandler.UpdateLastBackup(backupTime);
                            break;

                        case BackupType.Incremental:
                        case BackupType.Differential:
                            MetadataHandler.UpdateLastBackup(backupTime);
                            break;
                    }

                }
                AddBackupHistory(backupTime, result.ArchivePath, result.Success ? ProcessStatus.Success : ProcessStatus.Fail, result.FileCount, GetDirectorySize(result.ArchivePath));
            }
            catch (OperationCanceledException)
            {
                result = new BackupResult
                {
                    Success = false,
                    Message = "Backup was cancelled."
                };

                AddBackupHistory(backupTime, result.ArchivePath, ProcessStatus.Cancelled, result.FileCount, GetDirectorySize(result.ArchivePath));
            }
            catch (Exception ex)
            {
                result = new BackupResult
                {
                    Success = false,
                    Message = ex.Message
                };

                AddBackupHistory(backupTime, result.ArchivePath, ProcessStatus.Fail, result.FileCount, GetDirectorySize(result.ArchivePath));
            }
            finally
            {
                backupCts?.Dispose();
                backupCts = null;
                BackupCompleted?.Invoke(null, result);
            }

        }

        private static long GetDirectorySize(string fileName)
        {
            if (!File.Exists(fileName))
                return 0;

            return new FileInfo(fileName).Length;
        }

        private static void AddBackupHistory(DateTime backupTime, string destination, ProcessStatus status, int fileCount, long fileSize)
        {
            MetadataHandler.AddBackupHistory(
                new BackupHistoryItem
                {
                    BackupTime = backupTime,
                    FileCount = fileCount,
                    Location = destination,
                    Size = fileSize,
                    Status = status
                });
        }

        #endregion

        #region Hash Chain Verification

        public static void StartHashVerification(string logFolderPath)
        {
            if (IsHashVerifying) return;

            if (string.IsNullOrWhiteSpace(logFolderPath))
                throw new ArgumentException("Log folder path cannot be empty.", nameof(logFolderPath));

            if (!Directory.Exists(logFolderPath))
                throw new DirectoryNotFoundException(logFolderPath);

            IsHashVerifying = true;

            hashVerificationCts = new CancellationTokenSource();
            Task.Run(() => RunVerificationPass(logFolderPath, hashVerificationCts.Token), hashVerificationCts.Token);
        }

        public static void StopHashVerification()
        {
            if (hashVerificationCts == null) return;

            hashVerificationCts.Cancel();

            hashVerificationCts = null;
            IsHashVerifying = false;
        }

        private static void RunVerificationPass(string logFolderPath, CancellationToken cancellationToken)
        {
            string[] logFiles;
            try
            {
                logFiles = Directory.GetFiles(logFolderPath, $"Audit*{LogPathManager.GetLogExtension(ProcessorCollection[MandatoryKeys.Audit.ToString()].Settings.FileFormat)}",
                    SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(nameof(RunVerificationPass), ex.ToString());
                HashChainVerifyComplete?.Invoke(null, ProcessStatus.Fail);
                return;
            }

            foreach (var logFile in logFiles)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    HashChainVerifyComplete?.Invoke(null, ProcessStatus.Cancelled);
                    return;
                }
                var hashVerifyReport = VerifyLogFile(logFile);
                if (hashVerifyReport.TotalRecords != 0)
                    HashChainVerifyUpdate?.Invoke(null, hashVerifyReport);
            }
            HashChainVerifyComplete?.Invoke(null, ProcessStatus.Success);
        }

        private static LogVerificationReport VerifyLogFile(string logFilePath)
        {
            string fileName = Path.GetFileName(logFilePath);

            try
            {
                var auditProcessor = ProcessorCollection[MandatoryKeys.Audit.ToString()];
                List<AuditLogEntry> entries = LogEntryReader.GetLogEntries<AuditLogEntry>(auditProcessor.Settings, logFilePath);

                if (entries.Count == 0)
                {
                    return new LogVerificationReport()
                    {
                        Details = "No entries found in file.",
                        Status = true,
                        Size = FormatFileSize(SafeGetFileLength(logFilePath)),
                        FileName = fileName,
                        TotalRecords = 0,
                        HashStart = "-",
                        HashEnd = "-"
                    };
                }


                LogVerificationReport verification = auditProcessor.VerifyChain(entries);
                verification.Size = FormatFileSize(SafeGetFileLength(logFilePath));
                verification.FileName = fileName;

                return verification;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(fileName, ex.ToString());

                return new LogVerificationReport()
                {
                    Details = ex.Message,
                    Status = false,
                    FileName = fileName,
                    TotalRecords = 0
                };
            }
        }

        private static List<AuditLogEntry> ReadEntries(string logFilePath)
        {
            var entries = new List<AuditLogEntry>();

            foreach (var line in File.ReadLines(logFilePath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var entry = JsonConvert.DeserializeObject<AuditLogEntry>(line);
                if (entry == null)
                    throw new InvalidDataException($"Could not parse line as an audit entry: \"{Truncate(line, 80)}\"");

                entries.Add(entry);
            }

            return entries;
        }

        private static long SafeGetFileLength(string path)
        {
            try { return new FileInfo(path).Length; }
            catch { return 0; }
        }

        internal static string FormatFileSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB" };
            double size = bytes;
            int unitIndex = 0;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:0.##} {units[unitIndex]}";
        }

        private static string Truncate(string value, int maxLength) =>
            value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";

        #endregion

        #region Flush

        public static void Flush(string categoryKey)
        {
            EnsureInitialized();

            if (ProcessorCollection.TryGetValue(categoryKey, out var processor))
                processor.Flush();
        }

        public static void FlushAll()
        {
            EnsureInitialized();

            foreach (var processor in ProcessorCollection.Values)
                processor.Flush();
        }

        public static void Shutdown()
        {
            lock (_sync)
            {
                if (!IsInitialized || _shutdown)
                    return;

                try
                {
                    foreach (var processor in ProcessorCollection.Values)
                    {
                        try
                        {
                            processor.Flush();
                            processor.ReleaseHandle();
                        }
                        catch
                        {
                            // Internal logger diagnostics can record this.
                        }
                    }

                    //foreach (var processor in ProcessorCollection.Values)
                    //{
                    //    try
                    //    {
                    //        if (processor is IDisposable disposable)
                    //            disposable.Dispose();
                    //    }
                    //    catch
                    //    {
                    //        // Internal logger diagnostics can record this.
                    //    }
                    //}
                }
                finally
                {
                    ProcessorCollection.Clear();

                    _shutdown = true;
                    IsInitialized = false;
                }
            }
        }

        public static void ReleaseHandles()
        {
            lock (_sync)
            {
                if (!IsInitialized || _shutdown)
                    return;

                try
                {
                    foreach (var processor in ProcessorCollection.Values)
                    {
                        try
                        {
                            processor.Flush();
                            processor.ReleaseHandle();
                        }
                        catch
                        {
                            // Internal logger diagnostics can record this.
                        }
                    }
                }
                catch
                {
                }
            }
        }

        #endregion

        #region Resolver

        private static LogEntryProcessorBase ResolveProcessor(LogCategory settings)
        {
            var formatter = ResolveFormatter(settings);
            var sink = ResolveSink(settings);
            var chain = ResolveChainService(settings);

            var type = settings.IsPerformanceLog ? typeof(PerformanceLogEntry) 
               : settings.LogName == MandatoryKeys.Audit.ToString() ? typeof(AuditLogEntry) : typeof(StandardLogEntryBase);
            var headerLine = formatter.BuildHeader(type);

            switch (settings.SinkMode)
            {
                case SinkMode.Database:
                    return new LogEntryProcessor<LogEntryBase>(settings, formatter, (ILogSink<LogEntryBase>)sink, chain, headerLine);

                case SinkMode.File:
                default:
                    return new LogEntryProcessor<string>(settings, formatter, (ILogSink<string>)sink, chain, headerLine);
            }
        }

        private static IFileFormatter ResolveFormatter(LogCategory settings)
        {
            if (settings.IsPerformanceLog)
            {
                return new CsvLogFormatter(settings.Template);
            }

            switch (settings.FileFormat)
            {
                case FileFormat.Json:
                    return new JsonLogFormatter(settings.Template);

                case FileFormat.Csv:
                    return new CsvLogFormatter(settings.Template);

                case FileFormat.PlainText:
                default:
                    return new PlainTextLogFormatter(settings.Template);
            }
        }

        private static object ResolveSink(LogCategory settings)
        {
            switch (settings.SinkMode)
            {
                case SinkMode.Database:
                    return new DatabaseSink(settings);

                case SinkMode.File:
                default:
                    return new FileSink(settings);
            }
        }

        private static IChainService ResolveChainService(LogCategory settings)
        {
            string lastHashKey = MetadataHandler.GetCategoryLastHashKey(settings.LogName.ToString());
            switch (settings.ChainServiceType)
            {
                case ChainServiceType.Sha256:
                default:
                    return new Sha256ChainService(lastHashKey);
            }
        }

        private static ICorrelationContext ResolveCorrelation(CorrelationMode correlationMode)
        {
            switch (correlationMode)
            {
                case CorrelationMode.AsyncLocal:
                default:
                    return new AsyncLocalCorrelationContext();
            }
        }

        private static LogEntryBase ResolveLogEntry(LogCategory settings)
        {
            if (settings.IsPerformanceLog)
                return new PerformanceLogEntry();

            if (settings.LogName == MandatoryKeys.Audit.ToString())
                return new AuditLogEntry();

            return new StandardLogEntryBase();
        }

        private static IBackupStrategy ResolveBackupStrategy(BackupType backupType)
        {
            switch (backupType)
            {
                case BackupType.Full:
                default:
                    return new FullBackupStrategy();

                case BackupType.Differential:
                    return new DifferentialBackupStrategy();

                case BackupType.Incremental:
                    return new IncrementalBackupStrategy();
            }
        }
        #endregion

        private static void OnPeriodRolled(object sender, EventArgs e)
        {
            foreach (var processor in ProcessorCollection.Values)
            {
                LogPathManager.RegisterCategoryPath(processor.Settings);
                processor.RollPeriod();
            }
        }

        private static void RegisterCategory(LogEntryProcessorBase processor)
        {
            if (processor == null)
                throw new ArgumentNullException(nameof(processor));

            ProcessorCollection[processor.Settings.LogName] = processor;
        }

        private static void EnsureInitialized()
        {
            if (!IsInitialized || _shutdown)
            {
                throw new InvalidOperationException("CoreLogger has not been initialized. Call LogManager.Initialize() during application startup.");
            }
        }

        private static string GetApplicationVersion()
        {
            var assembly = Assembly.GetEntryAssembly();

            if (assembly == null) return "Unknown";

            var fileVersion = FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion;

            return string.IsNullOrWhiteSpace(fileVersion) ? assembly.GetName().Version?.ToString() : fileVersion;
        }
    }
}
