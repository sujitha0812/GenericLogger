using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Collections.Specialized.BitVector32;

namespace CoreLogger.Tests.LogEntry
{
    [TestClass]
    public class AuditLogEntryTest
    {
        private LogSettingsConfig SettingsConfig;
        private LogCategory CategoryConfig;
        private bool IsLoggerInitialized;

        [TestInitialize]
        public void LoggerSetup()
        {
            IsLoggerInitialized = LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);
            CreateAndSaveDefaultConfig();
            CategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Audit.ToString());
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
        [DynamicData(nameof(AuditLogEntryTestData), DynamicDataSourceType.Method)]
        public void LogAudit_WritesCorrectEntry(AuditLogEntry expectedEntry)
        {
            LogManager.LogAudit(expectedEntry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            AssertAuditEntry(expectedEntry, writtenEntry);
        }


        [TestMethod]
        public void LogAudit_WithBasicProperties_WritesCorrectEntry()
        {
            var entry = new AuditLogEntry
            {
                UserId = "USR001",
                UserFullName = "Test User",
                Action = "Login",
                EntityType = "User",
                EntityId = "USR001"
            };

            LogManager.LogAudit(entry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            Assert.AreEqual(entry.UserId, writtenEntry.UserId);
            Assert.AreEqual(entry.UserFullName, writtenEntry.UserFullName);
            Assert.AreEqual(entry.Action, writtenEntry.Action);
            Assert.AreEqual(entry.EntityType, writtenEntry.EntityType);
            Assert.AreEqual(entry.EntityId, writtenEntry.EntityId);
        }


        [TestMethod]
        public void LogAudit_WithModificationProperties_WritesCorrectEntry()
        {
            var entry = new AuditLogEntry
            {
                UserId = "USR001",
                UserFullName = "Test User",
                Action = "Modify",
                EntityType = "Recipe",
                EntityId = "Recipe001",
                FieldName = "Temperature",
                OldValue = "100",
                NewValue = "120",
                Reason = "Process optimization"
            };

            LogManager.LogAudit(entry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            Assert.AreEqual(entry.UserId, writtenEntry.UserId);
            Assert.AreEqual(entry.UserFullName, writtenEntry.UserFullName);
            Assert.AreEqual(entry.Action, writtenEntry.Action);
            Assert.AreEqual(entry.EntityType, writtenEntry.EntityType);
            Assert.AreEqual(entry.EntityId, writtenEntry.EntityId);
            Assert.AreEqual(entry.FieldName, writtenEntry.FieldName);
            Assert.AreEqual(entry.OldValue, writtenEntry.OldValue);
            Assert.AreEqual(entry.NewValue, writtenEntry.NewValue);
            Assert.AreEqual(entry.Reason, writtenEntry.Reason);
        }


        [TestMethod]
        public void LogAudit_WithSignatureProperties_WritesCorrectEntry()
        {
            var entry = new AuditLogEntry
            {
                UserId = "USR001",
                UserFullName = "Test User",
                Action = "Approve",
                EntityType = "Recipe",
                EntityId = "Recipe001"
            };

            entry.SetSignature("SIG001", "USR001", "Approval", LogManager.DateTimeProvider.Now);

            LogManager.LogAudit(entry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            Assert.AreEqual(entry.UserId, writtenEntry.UserId);
            Assert.AreEqual(entry.Action, writtenEntry.Action);
            Assert.AreEqual(entry.EntityType, writtenEntry.EntityType);
            Assert.AreEqual(entry.EntityId, writtenEntry.EntityId);

            Assert.IsTrue(writtenEntry.IsSigned);
            Assert.AreEqual(entry.SignatureId, writtenEntry.SignatureId);
            Assert.AreEqual(entry.SignedBy, writtenEntry.SignedBy);
            Assert.AreEqual(entry.SignatureMeaning, writtenEntry.SignatureMeaning);
        }


        [TestMethod]
        public void LogAudit_WithChainProperties_WritesCorrectEntry()
        {
            var entry = new AuditLogEntry
            {
                UserId = "USR001",
                UserFullName = "Test User",
                Action = "Modify",
                EntityType = "Configuration",
                EntityId = "Config001"
            };

            entry.SetChainFields("ABC123HASH","PREVIOUS456HASH");

            LogManager.LogAudit(entry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            Assert.AreEqual(entry.UserId, writtenEntry.UserId);
            Assert.AreEqual(entry.Action, writtenEntry.Action);
            Assert.AreEqual(entry.EntityType, writtenEntry.EntityType);
            Assert.AreEqual(entry.EntityId, writtenEntry.EntityId);

            Assert.AreEqual(entry.RecordHash, writtenEntry.RecordHash);
            Assert.AreEqual(entry.PreviousRecordHash, writtenEntry.PreviousRecordHash);
        }


        [TestMethod]
        public void LogAudit_WithPartiallyFilledProperties_WritesCorrectEntry()
        {
            var entry = new AuditLogEntry
            {
                UserId = "USR001",
                Action = "Delete",
                EntityType = "Job",
                EntityId = "JOB001",
                Reason = "User requested deletion"
            };

            LogManager.LogAudit(entry);
            LogManager.ReleaseHandles();

            AuditLogEntry writtenEntry = LoggerTestHelper.GetLastLogEntry<AuditLogEntry>(CategoryConfig);

            Assert.IsNotNull(writtenEntry);

            // Filled properties
            Assert.AreEqual(entry.UserId, writtenEntry.UserId);
            Assert.AreEqual(entry.Action, writtenEntry.Action);
            Assert.AreEqual(entry.EntityType, writtenEntry.EntityType);
            Assert.AreEqual(entry.EntityId, writtenEntry.EntityId);
            Assert.AreEqual(entry.Reason, writtenEntry.Reason);

            // Unfilled properties
            Assert.IsNull(writtenEntry.UserFullName);
            Assert.IsNull(writtenEntry.FieldName);
            Assert.IsNull(writtenEntry.OldValue);
            Assert.IsNull(writtenEntry.NewValue);
            Assert.IsNull(writtenEntry.SignatureId);
            Assert.IsNull(writtenEntry.RecordHash);
            Assert.IsNull(writtenEntry.PreviousRecordHash);
        }


        #region Test Data

        public static IEnumerable<object[]> AuditLogEntryTestData()
        {
            yield return new object[]
            {
                new AuditLogEntry
                {
                    UserId = "USR001",
                    UserFullName = "Test User",
                    Action = "Login"
                }
            };

            yield return new object[]
            {
                new AuditLogEntry
                {
                    UserId = "USR002",
                    Action = "Create",
                    EntityType = "Recipe",
                    EntityId = "Recipe001"
                }
            };

            yield return new object[]
            {
                new AuditLogEntry
                {
                    UserId = "USR003",
                    UserFullName = "Administrator",
                    Action = "Modify",
                    EntityType = "Configuration",
                    EntityId = "Config001",
                    FieldName = "MaxRetries",
                    OldValue = "3",
                    NewValue = "5",
                    Reason = "Configuration update"
                }
            };

            yield return new object[]
            {
                new AuditLogEntry
                {
                    UserId = "USR004",
                    Action = "Delete",
                    EntityType = "Job",
                    EntityId = "JOB001",
                    Reason = "Cleanup"
                }
            };
        }

        #endregion


        #region Assertions

        private static void AssertAuditEntry(AuditLogEntry expected, AuditLogEntry actual)
        {
            Assert.AreEqual(expected.UserId, actual.UserId);
            Assert.AreEqual(expected.UserFullName, actual.UserFullName);
            Assert.AreEqual(expected.ApplicationName, actual.ApplicationName);
            Assert.AreEqual(expected.ApplicationVersion, actual.ApplicationVersion);
            Assert.AreEqual(expected.ComputerName, actual.ComputerName);
            Assert.AreEqual(expected.CorrelationId, actual.CorrelationId);

            Assert.AreEqual(expected.Action, actual.Action);
            Assert.AreEqual(expected.EntityType, actual.EntityType);
            Assert.AreEqual(expected.EntityId, actual.EntityId);
            Assert.AreEqual(expected.FieldName, actual.FieldName);
            Assert.AreEqual(expected.OldValue, actual.OldValue);
            Assert.AreEqual(expected.NewValue, actual.NewValue);
            Assert.AreEqual(expected.Reason, actual.Reason);

            Assert.AreEqual(expected.IsSigned, actual.IsSigned);
            Assert.AreEqual(expected.SignatureMeaning, actual.SignatureMeaning);
            Assert.AreEqual(expected.SignedBy, actual.SignedBy);
            Assert.AreEqual(expected.SignatureId, actual.SignatureId);

            Assert.AreEqual(expected.RecordHash, actual.RecordHash);
            Assert.AreEqual(expected.PreviousRecordHash, actual.PreviousRecordHash);
        }

        #endregion
    }
}