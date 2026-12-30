using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace CoreLogger.Tests.Common
{
    [TestClass]
    public class CategoryTest
    {
        private static Random rnd = new Random();
        private static LogSettingsConfig SettingsConfig;
        private static LogCategory StandardCategoryConfig, AuditCategoryConfig;

        [TestInitialize]
        public void LoggerSetup()
        {
            LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);
            CreateAndSaveDefaultConfig();
            StandardCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Application.ToString());
            AuditCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Audit.ToString());
        }

        public static void CreateAndSaveDefaultConfig()
        {
            var config = new LogSettingsConfig
            {
                Application = "CoreLogger",
                Version = "1.0.0.0",
                DefaultLogPath = TestConstants.TestLogFolder,
                CorrelationMode = CorrelationMode.AsyncLocal,
                RollingPeriod = RollingPeriod.Daily,
                BackupJob = new BackupJobSettings
                {
                    BackupType = BackupType.Incremental,
                    SourceRoot = TestConstants.TestLogFolder,
                    Destination = TestConstants.TestBackupFolder
                }
            };

            foreach (var key in Enum.GetValues(typeof(MandatoryKeys)))
            {
                config.LogContainers.Add(new LogCategory
                {
                    LogName = key.ToString(),
                    Enabled = true,
                    IsPerformanceLog = false,
                    LogPath = "",
                    FileFormat = FileFormat.Csv,
                    MinLevel = LogLevel.Trace,
                    WorkerMode = WorkerMode.Common,
                    Template = "",
                    EnableAuditChain = false,
                    ChainServiceType = ChainServiceType.Sha256,
                    FlushMode = FlushMode.Immediate,
                    BufferSizeInBytes = 4096,
                    SinkMode = SinkMode.File,
                    ConnectionString = "",
                    EnableFileSizeRotation = true,
                    MaxFileSizeBytes = 35000,
                });
            }

            config.LogContainers.Add(new LogCategory
            {
                LogName = "Performance",
                Enabled = true,
                IsPerformanceLog = true,
                LogPath = "",
                FileFormat = FileFormat.Csv,
                MinLevel = LogLevel.Trace,
                WorkerMode = WorkerMode.Common,
                BufferSizeInBytes = 4096,
                SinkMode = SinkMode.File,
                EnableFileSizeRotation = true
            });

            config.LogContainers.Add(new LogCategory
            {
                LogName = "Acquisition",
                Enabled = true,
                IsPerformanceLog = false,
                LogPath = "",
                FileFormat = FileFormat.PlainText,
                MinLevel = LogLevel.Trace,
                WorkerMode = WorkerMode.Common,
                BufferSizeInBytes = 4096,
                SinkMode = SinkMode.File,
                EnableFileSizeRotation = true,
                MaxFileSizeBytes = 35000,
            });

            config.LogContainers.Add(new LogCategory
            {
                LogName = "Inspection",
                Enabled = true,
                IsPerformanceLog = false,
                LogPath = "",
                FileFormat = FileFormat.Json,
                MinLevel = LogLevel.Trace,
                WorkerMode = WorkerMode.Common,
                BufferSizeInBytes = 4096,
                SinkMode = SinkMode.File,
                EnableFileSizeRotation = true,
                MaxFileSizeBytes = 35000,
            });

            SettingsConfig = config;

            LogManager.SaveConfig(config.DeepClone(), TestConstants.LoggerFilename);
        }


        [DataTestMethod]
        [DataRow(LogLevel.Trace, LogLevel.Trace, true)]
        [DataRow(LogLevel.Trace, LogLevel.Debug, true)]
        [DataRow(LogLevel.Trace, LogLevel.Info, true)]
        [DataRow(LogLevel.Trace, LogLevel.Warning, true)]
        [DataRow(LogLevel.Trace, LogLevel.Error, true)]
        [DataRow(LogLevel.Trace, LogLevel.Critical, true)]

        [DataRow(LogLevel.Debug, LogLevel.Trace, false)]
        [DataRow(LogLevel.Debug, LogLevel.Debug, true)]
        [DataRow(LogLevel.Debug, LogLevel.Info, true)]
        [DataRow(LogLevel.Debug, LogLevel.Warning, true)]
        [DataRow(LogLevel.Debug, LogLevel.Error, true)]
        [DataRow(LogLevel.Debug, LogLevel.Critical, true)]

        [DataRow(LogLevel.Info, LogLevel.Trace, false)]
        [DataRow(LogLevel.Info, LogLevel.Debug, false)]
        [DataRow(LogLevel.Info, LogLevel.Info, true)]
        [DataRow(LogLevel.Info, LogLevel.Warning, true)]
        [DataRow(LogLevel.Info, LogLevel.Error, true)]
        [DataRow(LogLevel.Info, LogLevel.Critical, true)]

        [DataRow(LogLevel.Warning, LogLevel.Trace, false)]
        [DataRow(LogLevel.Warning, LogLevel.Debug, false)]
        [DataRow(LogLevel.Warning, LogLevel.Info, false)]
        [DataRow(LogLevel.Warning, LogLevel.Warning, true)]
        [DataRow(LogLevel.Warning, LogLevel.Error, true)]
        [DataRow(LogLevel.Warning, LogLevel.Critical, true)]

        [DataRow(LogLevel.Error, LogLevel.Trace, false)]
        [DataRow(LogLevel.Error, LogLevel.Debug, false)]
        [DataRow(LogLevel.Error, LogLevel.Info, false)]
        [DataRow(LogLevel.Error, LogLevel.Warning, false)]
        [DataRow(LogLevel.Error, LogLevel.Error, true)]
        [DataRow(LogLevel.Error, LogLevel.Critical, true)]

        [DataRow(LogLevel.Critical, LogLevel.Trace, false)]
        [DataRow(LogLevel.Critical, LogLevel.Debug, false)]
        [DataRow(LogLevel.Critical, LogLevel.Info, false)]
        [DataRow(LogLevel.Critical, LogLevel.Warning, false)]
        [DataRow(LogLevel.Critical, LogLevel.Error, false)]
        [DataRow(LogLevel.Critical, LogLevel.Critical, true)]
        public void Log_ShouldRespectMinimumLogLevel(LogLevel minLevel, LogLevel logLevel, bool shouldLog)
        {
            // Arrange
            StandardCategoryConfig.MinLevel = minLevel;
            StandardCategoryConfig.Enabled = true;
            StandardCategoryConfig.IsPerformanceLog = false;
            StandardCategoryConfig.EnableFileSizeRotation = false;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            string message = "Log level test message";

            // Act
            LogManager.Log(StandardCategoryConfig.LogName, logLevel, message, null, "CoreLogger");

            // Assert
            var entry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(StandardCategoryConfig);

            if (shouldLog)
            {
                Assert.AreEqual(message, entry.Message);
                Assert.AreEqual(logLevel, entry.Level);
            }
            else
            {
                Assert.AreEqual(null, entry, $"Expected {logLevel} to be ignored when MinLevel is {minLevel}.");
            }
        }


        [DataTestMethod]
        [DataRow(LogLevel.Trace, LogLevel.Trace)]
        [DataRow(LogLevel.Trace, LogLevel.Debug)]
        [DataRow(LogLevel.Trace, LogLevel.Info)]
        [DataRow(LogLevel.Trace, LogLevel.Warning)]
        [DataRow(LogLevel.Trace, LogLevel.Error)]
        [DataRow(LogLevel.Trace, LogLevel.Critical)]

        [DataRow(LogLevel.Debug, LogLevel.Trace)]
        [DataRow(LogLevel.Debug, LogLevel.Debug)]
        [DataRow(LogLevel.Debug, LogLevel.Info)]
        [DataRow(LogLevel.Debug, LogLevel.Warning)]
        [DataRow(LogLevel.Debug, LogLevel.Error)]
        [DataRow(LogLevel.Debug, LogLevel.Critical)]

        [DataRow(LogLevel.Info, LogLevel.Trace)]
        [DataRow(LogLevel.Info, LogLevel.Debug)]
        [DataRow(LogLevel.Info, LogLevel.Info)]
        [DataRow(LogLevel.Info, LogLevel.Warning)]
        [DataRow(LogLevel.Info, LogLevel.Error)]
        [DataRow(LogLevel.Info, LogLevel.Critical)]

        [DataRow(LogLevel.Warning, LogLevel.Trace)]
        [DataRow(LogLevel.Warning, LogLevel.Debug)]
        [DataRow(LogLevel.Warning, LogLevel.Info)]
        [DataRow(LogLevel.Warning, LogLevel.Warning)]
        [DataRow(LogLevel.Warning, LogLevel.Error)]
        [DataRow(LogLevel.Warning, LogLevel.Critical)]

        [DataRow(LogLevel.Error, LogLevel.Trace)]
        [DataRow(LogLevel.Error, LogLevel.Debug)]
        [DataRow(LogLevel.Error, LogLevel.Info)]
        [DataRow(LogLevel.Error, LogLevel.Warning)]
        [DataRow(LogLevel.Error, LogLevel.Error)]
        [DataRow(LogLevel.Error, LogLevel.Critical)]

        [DataRow(LogLevel.Critical, LogLevel.Trace)]
        [DataRow(LogLevel.Critical, LogLevel.Debug)]
        [DataRow(LogLevel.Critical, LogLevel.Info)]
        [DataRow(LogLevel.Critical, LogLevel.Warning)]
        [DataRow(LogLevel.Critical, LogLevel.Error)]
        [DataRow(LogLevel.Critical, LogLevel.Critical)]
        public void LogAudit_ShouldLogAllLogLevels(LogLevel minLevel, LogLevel logLevel)
        {
            AuditCategoryConfig.MinLevel = minLevel;
            AuditCategoryConfig.Enabled = true;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = false;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            string message = "Log level test message";

            AuditLogEntry auditEntry = new AuditLogEntry
            {
                Action = "TestAction",
                Message = message,
                Level = logLevel
            };

            // Act
            LogManager.LogAudit(auditEntry);

            // Assert
            var lastEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(AuditCategoryConfig);

            Assert.AreEqual(message, lastEntry.Message);
            Assert.AreEqual(logLevel, lastEntry.Level);
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Log_ShouldRespectEnabled(bool enabled)
        {
            AuditCategoryConfig.MinLevel = LogLevel.Trace;
            AuditCategoryConfig.Enabled = enabled;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = false;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            string message = "Log level test message";

            AuditLogEntry auditEntry = new AuditLogEntry
            {
                Message = message,
            };

            // Act
            LogManager.LogAudit(auditEntry);

            // Assert
            var lastEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(AuditCategoryConfig);

            Assert.AreEqual(message, lastEntry.Message);
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void LogAudit_ShouldIgnoreEnabled(bool enabled)
        {
            // Arrange
            StandardCategoryConfig.MinLevel = LogLevel.Trace;
            StandardCategoryConfig.Enabled = enabled;
            StandardCategoryConfig.IsPerformanceLog = false;
            StandardCategoryConfig.EnableFileSizeRotation = false;
            StandardCategoryConfig.MaxFileSizeBytes = rnd.Next(1000, 100000);
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            string message = "Log level test message";

            // Act
            LogManager.Log(StandardCategoryConfig.LogName, LogLevel.Critical, message, null, "CoreLogger");

            // Assert
            var entry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(StandardCategoryConfig);

            if (enabled)
            {
                Assert.AreEqual(message, entry.Message);
            }
            else
            {
                Assert.AreEqual(null, entry);
            }
        }

        [DataTestMethod]
        [DataRow(@"D:\Lucid\TesLogPath1", true)]
        [DataRow(@"C:\Program Files\Lucid\TesLogPath1", false)]
        [DataRow(@"Z:\Lucid\TesLogPath1", false)]
        public void Log_ShouldWriteToConfiguredLogPath(string logPath, bool shouldLog)
        {
            StandardCategoryConfig.LogPath = logPath;
            StandardCategoryConfig.Enabled = true;
            StandardCategoryConfig.IsPerformanceLog = false;
            StandardCategoryConfig.MinLevel = LogLevel.Trace;
            StandardCategoryConfig.EnableFileSizeRotation = false;
            
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            string message = "Log path test message";

            // Act
            LogManager.Log(StandardCategoryConfig.LogName, LogLevel.Info, message, null, "CoreLogger");

            if (!shouldLog) return;

            // Assert
            string categoryDirectory = LogPathManager.GetCategoryDirectoryName(StandardCategoryConfig);
            
            Assert.IsTrue(Directory.Exists(categoryDirectory), $"Expected category directory to exist at '{categoryDirectory}'.");

            string extension = LogPathManager.GetLogExtension(StandardCategoryConfig.FileFormat);
            string searchPattern = $"{StandardCategoryConfig.LogName}*{extension}";
            string[] files = Directory.GetFiles(categoryDirectory, searchPattern);

            Assert.IsTrue(files.Length > 0, $"Expected log file to be created under '{categoryDirectory}'.");
        }

        [DataTestMethod]
        [DataRow(4096)]
        [DataRow(9000)]
        [DataRow(3000)]
        public void Log_ShouldWriteOnlyAfterBufferIsFilled(int bufferSize)
        {
            AuditCategoryConfig.MinLevel = LogLevel.Trace;
            AuditCategoryConfig.Enabled = true;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = false;
            AuditCategoryConfig.FlushMode = FlushMode.Buffer;
            AuditCategoryConfig.BufferSizeInBytes = bufferSize;

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Create a message smaller than the configured buffer
            string message = new string('A', bufferSize / 4);

            AuditLogEntry auditEntry = new AuditLogEntry
            {
                Message = message,
            };

            // Act - first log should only go to the buffer
            LogManager.LogAudit(auditEntry);
            LogManager.LogAudit(auditEntry);
            LogManager.LogAudit(auditEntry);

            // Assert - buffer is not full, so nothing should be written yet
            string logPath = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);
            var auditEntries = LogEntryReader.GetLogEntries<AuditLogEntry>(AuditCategoryConfig, logPath);
            Assert.AreEqual(0, auditEntries.Count);

            // Add enough data to fill the buffer
            LogManager.LogAudit(auditEntry);
            LogManager.ReleaseHandles();
            // Assert - buffer should now have been flushed
            auditEntries = LogEntryReader.GetLogEntries<AuditLogEntry>(AuditCategoryConfig, logPath);
            
            Assert.AreEqual(4, auditEntries.Count);
        }

        [TestMethod]
        public void WeeklyRolling_Test()
        {
            var clock = new MockDateTimeProvider();

            SettingsConfig.RollingPeriod = RollingPeriod.Daily;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            clock.Start(new DateTime(2000, 1, 9, 23, 59, 59));
            LogManager.DateTimeProvider = clock;
            SettingsConfig.RollingPeriod = RollingPeriod.Weekly;
            LogManager.SaveConfig(SettingsConfig.DeepClone());


            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "First message"
            });

            string folder1 = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);
            string file1 = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);
            Thread.Sleep(3000);

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "Second message"
            });

            string folder2 = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);
            string file2 = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);
            LogManager.ReleaseHandles();

            Assert.IsTrue(Directory.Exists(folder1));
            Assert.IsTrue(Directory.Exists(folder2));

            Assert.IsTrue(File.Exists(file1));
            Assert.IsTrue(File.Exists(file2));

            Directory.Delete(folder1, true);
            Directory.Delete(folder2, true);
        }

        [TestMethod]
        public void DailyRolling_Test()
        {
            var clock = new MockDateTimeProvider();
            clock.Start(new DateTime(2000, 1, 9, 23, 59, 59));

            SettingsConfig.RollingPeriod = RollingPeriod.Weekly;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            LogManager.DateTimeProvider = clock;
            SettingsConfig.RollingPeriod = RollingPeriod.Daily;
            LogManager.SaveConfig(SettingsConfig.DeepClone());

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "First message"
            });

            string folder1 = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);
            string file1 = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);
            Thread.Sleep(3000);

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "Second message"
            });

            string folder2 = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);
            string file2 = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);
            LogManager.ReleaseHandles();

            Assert.IsTrue(Directory.Exists(folder1));
            Assert.IsTrue(Directory.Exists(folder2));

            Assert.IsTrue(File.Exists(file1));
            Assert.IsTrue(File.Exists(file2));

            Directory.Delete(folder1, true);
            Directory.Delete(folder2, true);
        }

        [TestCleanup]
        public void TestClean()
        {
            //LogManager.ReleaseHandles();
            LogManager.Shutdown();
            if (!Directory.Exists(TestConstants.TestLogFolder))
                return;

            foreach (string directory in Directory.GetDirectories(TestConstants.TestLogFolder))
            {
                foreach (string file in Directory.GetFiles(directory))
                {
                    File.Delete(file);
                }
            }
        }

    }
}
