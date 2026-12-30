using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreLogger.Tests.Format
{
    [TestClass]
    public class JsonFormatTest
    {

        private static LogSettingsConfig SettingsConfig;
        private static LogCategory CategoryConfig;
        private static bool IsLoggerInitialized;

        [TestInitialize]
        public void LoggerSetup()
        {
            IsLoggerInitialized = LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);

            CreateAndSaveDefaultConfig();
            CategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Application.ToString());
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
                    MaxFileSizeBytes = 10 * 1024 * 1024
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
                FileFormat = FileFormat.Csv,
                MinLevel = LogLevel.Trace,
                WorkerMode = WorkerMode.Common,
                BufferSizeInBytes = 4096,
                SinkMode = SinkMode.File,
                EnableFileSizeRotation = true
            });

            SettingsConfig = config;

            LogManager.SaveConfig(config.DeepClone(), TestConstants.LoggerFilename);
        }

        [TestMethod]
        public void WriteJson_WithoutTemplate_ShouldWriteAllProperties()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template = "";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(CategoryConfig.LogName, LogLevel.Info, "Application started", null, "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Info, writtenValue.Level);
            Assert.AreEqual("Application started", writtenValue.Message);
            Assert.AreEqual("CoreLogger", writtenValue.Source);
        }


        [TestMethod]
        public void WriteJson_WithTemplate_ShouldWriteFormattedValue()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template =
                "{Timestamp},{Level},{Message},{Exception}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            var exception =
                new InvalidOperationException("Test exception");

            // Act
            LogManager.Log(CategoryConfig.LogName, LogLevel.Info, "Application started", exception, "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Info, writtenValue.Level);
            Assert.AreEqual("Application started", writtenValue.Message);
            Assert.IsNotNull(writtenValue.Exception);
            Assert.AreEqual(exception.ToString(), writtenValue.Exception.Message);
        }


        [TestMethod]
        public void WriteJson_WithEmptyException_ShouldWriteFormattedValue()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template =
                "{Timestamp},{Level},{Message},{Exception}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            var exception = new Exception("");

            // Act
            LogManager.Log(CategoryConfig.LogName, LogLevel.Info, "Application started", exception, "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue = LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Info, writtenValue.Level);
            Assert.AreEqual("Application started", writtenValue.Message);
            Assert.IsNull(writtenValue.Exception);
        }


        [TestMethod]
        public void WriteJson_WithTemplate_ShouldWriteOnlySpecifiedProperties()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template = "{Level},{Message}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Warning,
                "Temperature is high",
                null,
                "Sensor");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Warning, writtenValue.Level);
            Assert.AreEqual("Temperature is high", writtenValue.Message);
        }


        [TestMethod]
        public void WriteJson_WithRepeatedToken_ShouldReplaceAllOccurrences()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template =
                "{Level},{Message},{Level}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Error,
                "Something failed",
                null,
                "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Error, writtenValue.Level);
            Assert.AreEqual("Something failed", writtenValue.Message);
        }


        [TestMethod]
        public void WriteJson_WithEmptyTemplate_ShouldWriteAllProperties()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template = "";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            var exception =
                new InvalidOperationException("Test exception");

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Info,
                "Test message",
                exception,
                "UnitTest");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(LogLevel.Info, writtenValue.Level);
            Assert.AreEqual("Test message", writtenValue.Message);
            Assert.AreEqual("UnitTest", writtenValue.Source);
            Assert.IsNotNull(writtenValue.Exception);
            Assert.AreEqual(
                exception.ToString(),
                writtenValue.Exception.Message);
        }


        [TestMethod]
        public void WriteJson_WithCommaInMessage_ShouldWriteValidJson()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template = "{Level},{Message},{Source}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Info,
                "Application started, initialization completed",
                null,
                "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(
                "Application started, initialization completed",
                writtenValue.Message);

            Assert.AreEqual(LogLevel.Info, writtenValue.Level);
            Assert.AreEqual("CoreLogger", writtenValue.Source);
        }


        [TestMethod]
        public void WriteJson_WithQuotesInMessage_ShouldWriteValidJson()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template =
                "{Level},{Message},{Source}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Warning,
                "Temperature is \"High\"",
                null,
                "Sensor");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(
                "Temperature is \"High\"",
                writtenValue.Message);
        }


        [TestMethod]
        public void WriteJson_WithNewLineInMessage_ShouldWriteValidJson()
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template =
                "{Level},{Message},{Source}";

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Error,
                "Line1\r\nLine2",
                null,
                "CoreLogger");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(
                "Line1\r\nLine2",
                writtenValue.Message);
        }


        [DataTestMethod]
        [DynamicData(nameof(GetTemplates), DynamicDataSourceType.Method)]
        public void WriteJson_WithTemplate_ShouldWriteAndParseCorrectly(string template)
        {
            // Arrange
            CategoryConfig.FileFormat = FileFormat.Json;
            CategoryConfig.Template = template;

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // Act
            LogManager.Log(
                CategoryConfig.LogName,
                LogLevel.Error,
                "Database connection failed",
                null,
                "DatabaseService");
            LogManager.ReleaseHandles();

            StandardLogEntryBase writtenValue =
                LoggerTestHelper.GetLastLogEntry<StandardLogEntryBase>(
                    CategoryConfig);

            // Assert
            Assert.IsNotNull(writtenValue);

            Assert.AreEqual(
                LogLevel.Error,
                writtenValue.Level);

            Assert.AreEqual(
                "Database connection failed",
                writtenValue.Message);

            Assert.AreEqual(
                "DatabaseService",
                writtenValue.Source);
        }

        private static IEnumerable<object[]> GetTemplates()
        {
            yield return new object[]
            {
        "{Timestamp},{Level},{Message},{Source}"
            };

            yield return new object[]
            {
        "{Level},{Message},{Source}"
            };

            yield return new object[]
            {
        "{Timestamp},{Level},{Message},{Source}"
            };

            yield return new object[]
            {
        "{Level},{Message},{Source},{Timestamp}"
            };

            yield return new object[]
            {
        "{Level},{Message},{Source},{Timestamp},{Exception}"
            };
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
