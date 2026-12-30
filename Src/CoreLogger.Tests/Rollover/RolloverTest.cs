using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreLogger.Tests.Rollover
{
    [TestClass]
    public class FileRotationTest
    {
        private static LogSettingsConfig SettingsConfig;
        private static LogCategory JsonCategoryConfig, PlainTextCategoryConfig, CsvCategoryConfig;
        private static bool IsLoggerInitialized;

        [TestInitialize]
        public void LoggerSetup()
        {
            IsLoggerInitialized = LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);

            CreateAndSaveDefaultConfig();
            CsvCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.FileFormat == FileFormat.Csv);
            JsonCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.FileFormat == FileFormat.Json);
            PlainTextCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.FileFormat == FileFormat.PlainText);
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

        [TestMethod]
        public void WritePlainText_WhenFileSizeExceeded_ShouldRotateFile()
        {
            TestFileRotation(PlainTextCategoryConfig);
        }

        [TestMethod]
        public void WriteCsv_WhenFileSizeExceeded_ShouldRotateFile()
        {
            TestFileRotation(CsvCategoryConfig);
        }

        [TestMethod]
        public void WriteJson_WhenFileSizeExceeded_ShouldRotateFile()
        {
            TestFileRotation(JsonCategoryConfig);
        }

        [TestMethod]
        public void WritePlainText_WhenFileRolled_ShouldMaintainEntryOrderAcrossAllFiles()
        {
            TestFileEntryOrder(PlainTextCategoryConfig);
        }

        [TestMethod]
        public void WriteCsv_WhenFileRolled_ShouldMaintainEntryOrderAcrossAllFiles()
        {
            TestFileEntryOrder(CsvCategoryConfig);
        }

        [TestMethod]
        public void WriteJson_WhenFileRolled_ShouldMaintainEntryOrderAcrossAllFiles()
        {
            TestFileEntryOrder(JsonCategoryConfig);
        }

        [TestMethod]
        public void WriteMultipleFile_ShouldMaintainEntryOrderAcrossAllFiles()
        {
            TestMultipleCategoryFileEntryOrder(new List<LogCategory>() { JsonCategoryConfig, CsvCategoryConfig, PlainTextCategoryConfig });
        }

        private void TestFileEntryOrder(LogCategory CategoryConfig)
        {
            const int totalEntries = 1000;

            // Act
            for (int i = 0; i < totalEntries; i++)
            {
                LogManager.Log(CategoryConfig.LogName, LogLevel.Info, $"This is a long log message used to exceed the configured file size limit. Entry {i}", null, "CoreLogger");
            }

            //Thread.Sleep(1000);
            // Assert

            LogManager.ReleaseHandles();
            string categoryDirectory = LogPathManager.GetCategoryDirectoryName(CategoryConfig);
            string extension = LogPathManager.GetLogExtension(CategoryConfig.FileFormat);
            string searchPattern = $"{CategoryConfig.LogName}*{extension}";
            string[] files = Directory.GetFiles(categoryDirectory, searchPattern).OrderBy(LoggerTestHelper.GetLogFileSequence).ToArray();

            Assert.IsTrue(files.Length > 1, $"Expected multiple rolled files, but found {files.Length}.");

            int expectedEntry = 0;
            int actualEntryCount = 0;

            foreach (string file in files)
            {
                List<StandardLogEntryBase> entries = LogEntryReader.GetLogEntries<StandardLogEntryBase>(CategoryConfig, file);

                foreach (var entry in entries)
                {
                    int actualEntry = ExtractEntryNumber(entry.Message);
                    Assert.AreEqual(expectedEntry, actualEntry, $"Log order is incorrect in file '{Path.GetFileName(file)}'. Expected Entry {expectedEntry}, but found Entry {actualEntry}.");
                    expectedEntry++;
                    actualEntryCount++;
                }
            }

            Assert.AreEqual(totalEntries, actualEntryCount, $"Expected {totalEntries} log entries across all rolled files, but found {actualEntryCount}.");
        }

        private void TestMultipleCategoryFileEntryOrder(List<LogCategory> categoryConfigs)
        {
            const int totalEntries = 1000;

            // Act
            for (int i = 0; i < totalEntries; i++)
            {
                foreach (LogCategory categoryConfig in categoryConfigs)
                {
                    LogManager.Log(
                        categoryConfig.LogName,
                        LogLevel.Info,
                        $"This is a long log message used to exceed the configured file size limit. Entry {i}",
                        null,
                        "CoreLogger");
                }
            }

            LogManager.ReleaseHandles();
            // Assert - verify each category independently
            foreach (LogCategory categoryConfig in categoryConfigs)
            {
                string categoryDirectory =
                    LogPathManager.GetCategoryDirectoryName(categoryConfig);

                string extension = LogPathManager.GetLogExtension(categoryConfig.FileFormat);

                string searchPattern =
                    $"{categoryConfig.LogName}*{extension}";

                string[] files = Directory
                    .GetFiles(categoryDirectory, searchPattern)
                    .OrderBy(LoggerTestHelper.GetLogFileSequence)
                    .ToArray();

                Assert.IsTrue(files.Length > 1, $"Expected multiple rolled files for category '{categoryConfig.LogName}', but found {files.Length}.");

                int expectedEntry = 0;
                int actualEntryCount = 0;

                foreach (string file in files)
                {
                    List<StandardLogEntryBase> entries = LogEntryReader.GetLogEntries<StandardLogEntryBase>(categoryConfig, file);

                    foreach (StandardLogEntryBase entry in entries)
                    {
                        int actualEntry = ExtractEntryNumber(entry.Message);

                        Assert.AreEqual(
                            expectedEntry,
                            actualEntry,
                            $"Log order is incorrect for category '{categoryConfig.LogName}' " +
                            $"in file '{Path.GetFileName(file)}'. " +
                            $"Expected Entry {expectedEntry}, but found Entry {actualEntry}.");

                        expectedEntry++;
                        actualEntryCount++;
                    }
                }

                Assert.AreEqual(
                    totalEntries,
                    actualEntryCount,
                    $"Expected {totalEntries} log entries for category '{categoryConfig.LogName}' " +
                    $"across all rolled files, but found {actualEntryCount}.");
            }
        }

        private void TestFileRotation(LogCategory CategoryConfig)
        {
            string categoryDirectory = LogPathManager.GetCategoryDirectoryName(CategoryConfig);

            string extension = LogPathManager.GetLogExtension(CategoryConfig.FileFormat);

            string firstFile = Path.Combine(categoryDirectory, $"{CategoryConfig.LogName}{extension}");
            string secondFile = Path.Combine(categoryDirectory, $"{CategoryConfig.LogName}_001{extension}");
            string thirdFile = Path.Combine(categoryDirectory, $"{CategoryConfig.LogName}_002{extension}");
            string fourthFile = Path.Combine(categoryDirectory, $"{CategoryConfig.LogName}_003{extension}");


            for (int i = 0; i < 1000; i++)
            {
                LogManager.Log(CategoryConfig.LogName, LogLevel.Info, $"This is a long log message used to exceed the configured file size limit. Entry {i}", null, "CoreLogger");
            }

            LogManager.ReleaseHandles();
            // Assert
            Assert.IsTrue(File.Exists(firstFile), $"Expected first log file to exist: {firstFile}");
            Assert.IsTrue(File.Exists(secondFile), $"Expected rotated log file to exist: {secondFile}");
            Assert.IsTrue(File.Exists(thirdFile), $"Expected rotated log file to exist: {thirdFile}");
            Assert.IsTrue(File.Exists(fourthFile), $"Expected rotated log file to exist: {fourthFile}");

            long firstFileSize = new FileInfo(firstFile).Length;
            long secondFileSize = new FileInfo(secondFile).Length;
            long thirdFileSize = new FileInfo(thirdFile).Length;
            long fourthFileSize = new FileInfo(fourthFile).Length;

            Assert.IsTrue(firstFileSize >= CategoryConfig.MaxFileSizeBytes && secondFileSize > 0, $"Expected file rotation. First file size: {firstFileSize}, Second file size: {secondFileSize}");
        }


        [TestCleanup]
        public void TestClean()
        {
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

        private static int ExtractEntryNumber(string line)
        {
            const string marker = "Entry ";

            int index = line.LastIndexOf(
                marker,
                StringComparison.OrdinalIgnoreCase);

            Assert.IsTrue(
                index >= 0,
                $"Could not find entry number in log line: {line}");

            string numberText = line
                .Substring(index + marker.Length)
                .Trim();

            // Remove possible JSON characters / quotes / commas.
            numberText = new string(
                numberText
                    .TakeWhile(char.IsDigit)
                    .ToArray());

            Assert.IsTrue(
                int.TryParse(numberText, out int entryNumber),
                $"Could not parse entry number from log line: {line}");

            return entryNumber;
        }
    }
}
