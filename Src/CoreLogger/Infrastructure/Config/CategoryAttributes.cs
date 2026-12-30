using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Represents the configuration attributes for a specific logging category.
    /// Provides property change notifications and supports cloning.
    /// </summary>
    public class LogCategory : ICloneable, INotifyPropertyChanged
    {
        private string logName;
        private bool enabled = true;
        private bool isPerformanceLog;
        private string logPath = "";
        private FileFormat fileFormat;
        private LogLevel minLevel = LogLevel.Info;
        private WorkerMode workerMode;
        private string template = "";

        private bool enableAuditChain;
        private ChainServiceType chainServiceType;

        private FlushMode flushMode;
        private int bufferSizeInBytes = 4096;

        private SinkMode sinkMode;
        private string connectionString = "";

        private bool enableFileSizeRotation;
        private long maxFileSizeBytes = 10 * 1024 * 1024;

        public string LogName
        {
            get { return logName; }
            set
            {
                if (logName != value)
                {
                    logName = value;
                    OnPropertyChanged(nameof(LogName));
                }
            }
        }

        public bool Enabled
        {
            get { return enabled; }
            set
            {
                if (enabled != value)
                {
                    enabled = value;
                    OnPropertyChanged(nameof(Enabled));
                }
            }
        }

        public bool IsPerformanceLog
        {
            get { return isPerformanceLog; }
            set
            {
                if (isPerformanceLog != value)
                {
                    isPerformanceLog = value;
                    OnPropertyChanged(nameof(IsPerformanceLog));
                }
            }
        }

        public string LogPath
        {
            get { return logPath; }
            set
            {
                if (logPath != value)
                {
                    logPath = value;
                    OnPropertyChanged(nameof(LogPath));
                }
            }
        }

        public FileFormat FileFormat
        {
            get { return fileFormat; }
            set
            {
                if (fileFormat != value)
                {
                    fileFormat = value;
                    OnPropertyChanged(nameof(FileFormat));
                }
            }
        }

        public LogLevel MinLevel
        {
            get { return minLevel; }
            set
            {
                if (minLevel != value)
                {
                    minLevel = value;
                    OnPropertyChanged(nameof(MinLevel));
                }
            }
        }

        public WorkerMode WorkerMode
        {
            get { return workerMode; }
            set
            {
                if (workerMode != value)
                {
                    workerMode = value;
                    OnPropertyChanged(nameof(WorkerMode));
                }
            }
        }

        public string Template
        {
            get { return template; }
            set
            {
                if (template != value)
                {
                    template = value;
                    OnPropertyChanged(nameof(Template));
                }
            }
        }

        public bool EnableAuditChain
        {
            get { return enableAuditChain; }
            set
            {
                if (enableAuditChain != value)
                {
                    enableAuditChain = value;
                    OnPropertyChanged(nameof(EnableAuditChain));
                }
            }
        }

        public ChainServiceType ChainServiceType
        {
            get { return chainServiceType; }
            set
            {
                if (chainServiceType != value)
                {
                    chainServiceType = value;
                    OnPropertyChanged(nameof(ChainServiceType));
                }
            }
        }

        public FlushMode FlushMode
        {
            get { return flushMode; }
            set
            {
                if (flushMode != value)
                {
                    flushMode = value;
                    OnPropertyChanged(nameof(FlushMode));
                }
            }
        }

        public int BufferSizeInBytes
        {
            get { return bufferSizeInBytes; }
            set
            {
                if (bufferSizeInBytes != value)
                {
                    bufferSizeInBytes = value;
                    OnPropertyChanged(nameof(BufferSizeInBytes));
                }
            }
        }

        public SinkMode SinkMode
        {
            get { return sinkMode; }
            set
            {
                if (sinkMode != value)
                {
                    sinkMode = value;
                    OnPropertyChanged(nameof(SinkMode));
                }
            }
        }

        public string ConnectionString
        {
            get { return connectionString; }
            set
            {
                if (connectionString != value)
                {
                    connectionString = value;
                    OnPropertyChanged(nameof(ConnectionString));
                }
            }
        }

        public bool EnableFileSizeRotation
        {
            get { return enableFileSizeRotation; }
            set
            {
                if (enableFileSizeRotation != value)
                {
                    enableFileSizeRotation = value;
                    OnPropertyChanged(nameof(EnableFileSizeRotation));
                }
            }
        }

        public long MaxFileSizeBytes
        {
            get { return maxFileSizeBytes; }
            set
            {
                if (maxFileSizeBytes != value)
                {
                    maxFileSizeBytes = value;
                    OnPropertyChanged(nameof(MaxFileSizeBytes));
                }
            }
        }

        public object Clone()
        {
            return new LogCategory
            {
                LogName = LogName,
                Enabled = Enabled,
                IsPerformanceLog = IsPerformanceLog,
                LogPath = LogPath,
                FileFormat = FileFormat,
                MinLevel = MinLevel,
                WorkerMode = WorkerMode,
                Template = Template,
                EnableAuditChain = EnableAuditChain,
                ChainServiceType = ChainServiceType,
                FlushMode = FlushMode,
                BufferSizeInBytes = BufferSizeInBytes,
                SinkMode = SinkMode,
                ConnectionString = ConnectionString,
                EnableFileSizeRotation = EnableFileSizeRotation,
                MaxFileSizeBytes = MaxFileSizeBytes
            };
        }

        public LogCategory DeepClone()
        {
            return (LogCategory)Clone();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// Represents the overall logging configuration for an application,
    /// including application metadata, category-specific logging settings,
    /// rolling configuration, correlation settings, and backup configuration.
    /// </summary>
    public class LogSettingsConfig : ICloneable
    {
        public string Application { get; set; }

        public string Version { get; set; }

        public string DefaultLogPath { get; set; }

        public List<LogCategory> LogContainers { get; set; } = new List<LogCategory>();

        public BackupJobSettings BackupJob { get; set; } = new BackupJobSettings();

        public CorrelationMode CorrelationMode { get; set; }

        public RollingPeriod RollingPeriod { get; set; }

        public object Clone()
        {
            var clone = new LogSettingsConfig
            {
                Application = Application,
                Version = Version,
                DefaultLogPath = DefaultLogPath,
                CorrelationMode = CorrelationMode,
                RollingPeriod = RollingPeriod,
                BackupJob = BackupJob != null ? (BackupJobSettings)BackupJob.Clone() : null
            };

            foreach (var category in LogContainers)
            {
                clone.LogContainers.Add(category != null ? (LogCategory)category.Clone(): null);
            }

            return clone;
        }

        public LogSettingsConfig DeepClone()
        {
            return (LogSettingsConfig)Clone();
        }
    }

    /// <summary>
    /// Represents configuration settings for scheduled or manual
    /// log backup operations.
    /// </summary>
    public class BackupJobSettings : ICloneable
    {
        public BackupType BackupType { get; set; }

        public string SourceRoot { get; set; } = "";

        public string Destination { get; set; } = "";

        public DateTime? LastBackup { get; set; }

        public DateTime? LastFullBackup { get; set; }

        public object Clone()
        {
            return new BackupJobSettings
            {
                BackupType = BackupType,
                SourceRoot = SourceRoot,
                Destination = Destination,
                LastBackup = LastBackup,
                LastFullBackup = LastFullBackup
            };
        }
    }

    /// <summary>
    /// Represents the result of a log backup operation,
    /// including its success status, generated archive, checksum,
    /// status message, and number of processed files.
    /// </summary>
    public class BackupResult
    {
        public bool Success { get; set; }

        public string ArchivePath { get; set; }

        public string Checksum { get; set; }

        public string Message { get; set; }

        public int FileCount { get; set; }
    }
}
