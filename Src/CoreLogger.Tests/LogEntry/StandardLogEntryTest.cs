using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Tests.LogEntry
{
    [TestClass]
    public class StandardLogEntryTest
    {
        private LogSettingsConfig SettingsConfig;
        private LogCategory CategoryConfig;
        private bool IsLoggerInitialized;

        [TestInitialize]
        public void LoggerSetup()
        {
            IsLoggerInitialized = LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);
            CreateAndSaveDefaultConfig();
            CategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Application.ToString());
        }
        public void CreateAndSaveDefaultConfig()
        {
            var config = new LogSettingsConfig
            {
                Application = "CoreLogger",
                Version = "1.0.0.0",
                DefaultLogPath = @"D:\Lucid\TestLogs",
                CorrelationMode = CorrelationMode.AsyncLocal,
                RollingPeriod = RollingPeriod.Daily,
                BackupJob = new BackupJobSettings
                {
                    BackupType = BackupType.Incremental,
                    SourceRoot = "D:\\Lucid\\TestLogs",
                    Destination = "D:\\Lucid\\TestBackup"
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
                    FileFormat = FileFormat.PlainText,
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
                    MaxFileSizeBytes = 10 * 1024 * 1024
                });
            }

            config.LogContainers.Add(new LogCategory
            {
                LogName = "Performance",
                Enabled = true,
                IsPerformanceLog = true,
                LogPath = "",
                FileFormat = FileFormat.PlainText,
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
                FileFormat = FileFormat.PlainText,
                MinLevel = LogLevel.Trace,
                WorkerMode = WorkerMode.Common,
                BufferSizeInBytes = 4096,
                SinkMode = SinkMode.File,
                EnableFileSizeRotation = true
            });

            SettingsConfig = config;
            LogManager.SaveConfig(config.DeepClone(), TestConstants.LoggerFilename);
        }

        [DataTestMethod]
        [DynamicData(nameof(LogEntryTestData), DynamicDataSourceType.Method)]
        public void Log_WithAllParameters_WritesCorrectEntry(string category,LogLevel level,string message,string source)
        {
            LogManager.Log(category, level, message, null, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(level, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
        }

        [TestMethod]
        public void Log_WithoutExceptionAndSource_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            LogLevel level = LogLevel.Info;
            string message = "Log without exception and source";

            LogManager.Log(category, level, message);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(level, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.IsNull(writtenEntry.Source);
        }

        [TestMethod]
        public void Log_WithException_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            LogLevel level = LogLevel.Error;
            string message = "Log with exception";
            var exception = new InvalidOperationException("Test exception");

            LogManager.Log(category, level, message, exception);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(level, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.IsNotNull(writtenEntry.Exception);
        }

        [TestMethod]
        public void Log_WithExceptionSource_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            LogLevel level = LogLevel.Error;
            string message = "Log with exception";
            var exception = new InvalidOperationException("Test exception");
            var source = "UnitTest";

            LogManager.Log(category, level, message, exception, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(level, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.IsNotNull(writtenEntry.Exception);
        }

        [TestMethod]
        public void Info_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            string message = "Info log message";
            string source = "UnitTest";

            LogManager.Info(category, message, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(LogLevel.Info, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
        }

        [TestMethod]
        public void Debug_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            string message = "Debug log message";
            string source = "UnitTest";

            LogManager.Debug(category, message, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(LogLevel.Debug, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
        }

        [TestMethod]
        public void Warning_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            string message = "Warning log message";
            string source = "UnitTest";

            LogManager.Warning(category, message, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(LogLevel.Warning, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
        }

        [TestMethod]
        public void Error_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            string message = "Error log message";
            string source = "UnitTest";
            var exception = new InvalidOperationException("Test error");

            LogManager.Error(category, message, exception, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(LogLevel.Error, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
            Assert.IsNotNull(writtenEntry.Exception);
        }

        [TestMethod]
        public void Critical_WritesCorrectEntry()
        {
            string category = MandatoryKeys.Application.ToString();
            string message = "Critical log message";
            string source = "UnitTest";
            var exception = new InvalidOperationException("Test critical error");

            LogManager.Critical(category, message, exception, source);
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenEntry = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);
            Assert.AreEqual(LogLevel.Critical, writtenEntry.Level);
            Assert.AreEqual(message, writtenEntry.Message);
            Assert.AreEqual(source, writtenEntry.Source);
            Assert.IsNotNull(writtenEntry.Exception);
        }

        #region Test Data

        public static IEnumerable<object[]> LogEntryTestData()
        {
            yield return new object[]
            {
                MandatoryKeys.Application.ToString(),
                LogLevel.Info,
                "Application log message",
                "UnitTest"
            };

            yield return new object[]
            {
                MandatoryKeys.Application.ToString(),
                LogLevel.Info,
                "Debug log message",
                "UnitTest"
            };

            yield return new object[]
            {
                MandatoryKeys.Application.ToString(),
                LogLevel.Info,
                "Audit log message",
                "UnitTest"
            };
        }

        #endregion
    }
}
