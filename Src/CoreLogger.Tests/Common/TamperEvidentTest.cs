using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using CoreLogger.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CoreLogger.Tests.Common
{
    [TestClass]
    public class TamperEvidentTest
    {
        private IChainService ChainService;
        private static LogSettingsConfig SettingsConfig;
        private static LogCategory AuditCategoryConfig;
        private TamperVerificationSummary VerificationSummary = new TamperVerificationSummary();


        [TestInitialize]
        public void LoggerSetup()
        {
            LogManager.Initialize(TestConstants.LoggerFilename, TestConstants.Station);
            ChainService = new Sha256ChainService();
            CreateAndSaveDefaultConfig();
            AuditCategoryConfig = SettingsConfig.LogContainers.First(logger => logger.LogName == MandatoryKeys.Audit.ToString());

            VerificationSummary.Reset();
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
                    EnableAuditChain = true,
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
        public void Assign_ShouldGenerateRecordHash()
        {
            var entry = new AuditLogEntry
            {
                Message = "Test audit entry"
            };

            string hash = ChainService.Assign(entry);

            Assert.IsFalse(string.IsNullOrWhiteSpace(hash), "Assign should generate a record hash.");
            Assert.AreEqual(hash, entry.RecordHash, "Generated hash should be assigned to RecordHash.");
        }

        [TestMethod]
        public void Assign_FirstEntry_ShouldHaveNoPreviousRecordHash()
        {
            var entry = new AuditLogEntry
            {
                Message = "First audit entry"
            };

            ChainService.Assign(entry);

            Assert.AreEqual(new string('0', 64), entry.PreviousRecordHash);
        }

        [TestMethod]
        public void Assign_SecondEntry_ShouldReferencePreviousRecord()
        {
            var firstEntry = new AuditLogEntry
            {
                Message = "First audit entry"
            };

            var secondEntry = new AuditLogEntry
            {
                Message = "Second audit entry"
            };

            ChainService.Assign(firstEntry);
            ChainService.Assign(secondEntry);

            Assert.AreEqual(firstEntry.RecordHash, secondEntry.PreviousRecordHash,
                "Second entry should reference the first entry's record hash.");
        }

        [TestMethod]
        public void VerifyChain_ValidEntries_ShouldReturnSuccess()
        {
            var entries = new List<AuditLogEntry>
            {
                new AuditLogEntry { Message = "Entry 1" },
                new AuditLogEntry { Message = "Entry 2" },
                new AuditLogEntry { Message = "Entry 3" }
            };

            foreach (var entry in entries)
            {
                ChainService.Assign(entry);
            }

            LogVerificationReport result = ChainService.VerifyChain(entries);

            Assert.IsTrue(result.Status, "A valid chain should pass verification.");

            Assert.AreEqual(entries.Count, result.TotalRecords);
        }

        [TestMethod]
        public void VerifyChain_TamperedEntry_ShouldFail()
        {
            var entries = new List<AuditLogEntry>
            {
                new AuditLogEntry { Message = "Entry 1" },
                new AuditLogEntry { Message = "Entry 2" },
                new AuditLogEntry { Message = "Entry 3" }
            };

            foreach (var entry in entries)
            {
                ChainService.Assign(entry);
            }

            // Tamper with an entry after the hash was created.
            entries[1].Message = "Modified Entry";
            LogVerificationReport result = ChainService.VerifyChain(entries);
            Assert.IsFalse(result.Status, "A tampered entry should fail chain verification.");
        }

        [DataTestMethod]
        [DataRow(FileFormat.Csv)]
        [DataRow(FileFormat.Json)]
        [DataRow(FileFormat.PlainText)]
        public void LogAudit_WriteAndVerify_ShouldPass(FileFormat format)
        {
            AuditCategoryConfig.Enabled = true;
            AuditCategoryConfig.MinLevel = LogLevel.Trace;
            AuditCategoryConfig.FileFormat = format;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = false;

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "First message",
                Exception = new Exception("")
            });

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "Second message"
            });

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "Third message"
            });

            // Wait for the logger worker to write the entries.
            Thread.Sleep(1000);

            string logFolderPath = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);

            bool eventTriggered = false;
            ProcessStatus verificationStatus = ProcessStatus.Success;

            using (var waitHandle = new ManualResetEventSlim(false))
            {
                EventHandler<ProcessStatus> CompletedHandler = delegate (object sender, ProcessStatus status)
                {
                    eventTriggered = true;
                    VerificationSummary.EndTime = LogManager.DateTimeProvider.Now;
                    VerificationSummary.OverallStatus = (VerificationSummary.InvalidFiles ?? 0) == 0 && (VerificationSummary.BrokenRecords ?? 0) == 0 && (VerificationSummary.TotalRecords ?? 0) != 0;
                    VerificationSummary.IsVerifying = false;
                    verificationStatus = status;
                    waitHandle.Set();
                };
                EventHandler<LogVerificationReport> UpdateHandler = delegate (object sender, LogVerificationReport result)
                {
                    VerificationSummary.Add(result);
                };

                LogManager.HashChainVerifyComplete += CompletedHandler;
                LogManager.HashChainVerifyUpdate += UpdateHandler;

                try
                {
                    LogManager.StartHashVerification(logFolderPath);

                    bool completed = waitHandle.Wait(TimeSpan.FromSeconds(15));

                    Assert.IsTrue(eventTriggered, "Hash verification completion event should be triggered.");
                    Assert.AreEqual(ProcessStatus.Success, verificationStatus, "Audit log hash chain verification should pass.");
                    Assert.AreEqual(3, VerificationSummary.TotalRecords);
                    Assert.AreEqual(1, VerificationSummary.TotalFiles);
                    Assert.AreEqual(3, VerificationSummary.VerifiedRecords);
                    Assert.AreEqual(0, VerificationSummary.BrokenRecords);
                }
                finally
                {
                    LogManager.HashChainVerifyComplete -= CompletedHandler;
                    LogManager.HashChainVerifyUpdate -= UpdateHandler;

                    if (LogManager.IsHashVerifying)
                    {
                        LogManager.StopHashVerification();
                    }
                }
            }
        }

        [TestMethod]
        public void LogAudit_MultipleFilesWithBrokenRecords_ShouldFailVerification()
        {
            AuditCategoryConfig.Enabled = true;
            AuditCategoryConfig.MinLevel = LogLevel.Trace;
            AuditCategoryConfig.FileFormat = FileFormat.Csv;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = true;
            AuditCategoryConfig.MaxFileSizeBytes = 1000;

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            for (int i = 1; i <= 20; i++)
            {
                LogManager.LogAudit(new AuditLogEntry
                {
                    Message = "Audit test message " + i
                });
            }
            LogManager.ReleaseHandles();

            Thread.Sleep(1000);

             string logFolderPath =
                LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);

            string[] logFiles = Directory.GetFiles(logFolderPath,AuditCategoryConfig.LogName + "*.csv",SearchOption.TopDirectoryOnly);

            Assert.IsTrue(logFiles.Length > 1,"Expected multiple audit log files due to file-size rotation.");

            string fileToTamper = logFiles[1];

            List<string> lines = File.ReadAllLines(fileToTamper).ToList();

            Assert.IsTrue(lines.Count > 2,"Expected audit log file to contain multiple records.");

            lines[2] = lines[2].Replace("Audit test message","Tampered audit message");
            lines[3] = lines[3].Replace("Audit test message","Tampered audit message");

            File.WriteAllLines(fileToTamper, lines);

            bool eventTriggered = false;
            ProcessStatus verificationStatus = ProcessStatus.Success;

            using (var waitHandle = new ManualResetEventSlim(false))
            {
                EventHandler<ProcessStatus> CompletedHandler = delegate (object sender, ProcessStatus status)
                {
                    eventTriggered = true;
                    VerificationSummary.EndTime = LogManager.DateTimeProvider.Now;
                    VerificationSummary.OverallStatus = (VerificationSummary.InvalidFiles ?? 0) == 0 && (VerificationSummary.BrokenRecords ?? 0) == 0 && (VerificationSummary.TotalRecords ?? 0) != 0;
                    VerificationSummary.IsVerifying = false;
                    verificationStatus = status;
                    waitHandle.Set();
                };
                EventHandler<LogVerificationReport> UpdateHandler = delegate (object sender, LogVerificationReport result)
                {
                    VerificationSummary.Add(result);
                };

                LogManager.HashChainVerifyComplete += CompletedHandler;
                LogManager.HashChainVerifyUpdate += UpdateHandler;

                try
                {
                    LogManager.StartHashVerification(logFolderPath);

                    bool completed =
                        waitHandle.Wait(TimeSpan.FromSeconds(500));

                    Assert.IsTrue(completed);
                    Assert.IsTrue(eventTriggered);
                    Assert.AreEqual(ProcessStatus.Success, verificationStatus);

                    Assert.IsTrue(VerificationSummary.TotalFiles > 1);
                    Assert.IsTrue(VerificationSummary.TotalRecords == 20);
                    Assert.IsTrue(VerificationSummary.BrokenRecords == 2);
                    Assert.IsTrue(VerificationSummary.InvalidFiles == 1);
                    Assert.IsTrue(VerificationSummary.VerifiedRecords < VerificationSummary.TotalRecords);
                }
                finally
                {
                    LogManager.HashChainVerifyComplete -= CompletedHandler;
                    LogManager.HashChainVerifyUpdate -= UpdateHandler;

                    if (LogManager.IsHashVerifying)
                    {
                        LogManager.StopHashVerification();
                    }
                }
            }
        }

        [TestMethod]
        public void LogAudit_AfterApplicationRestart_ShouldContinueHashChain()
        {
            AuditCategoryConfig.Enabled = true;
            AuditCategoryConfig.MinLevel = LogLevel.Trace;
            AuditCategoryConfig.IsPerformanceLog = false;
            AuditCategoryConfig.EnableFileSizeRotation = false;

            LogManager.SaveConfig(SettingsConfig.DeepClone());

            // ---------------------------------------------------------
            // Application instance 1
            // ---------------------------------------------------------

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "First message"
            });

            LogManager.LogAudit(new AuditLogEntry
            {
                Message = "Second message"
            });

            Thread.Sleep(1000);

            string logFolderPath = LogPathManager.GetCategoryDirectoryName(AuditCategoryConfig);

            string logFilePath = LoggerTestHelper.GetLastSequenceFileName(AuditCategoryConfig);

            List<AuditLogEntry> entries = LogEntryReader.GetLogEntries<AuditLogEntry>(AuditCategoryConfig,logFilePath);

            Assert.AreEqual(2, entries.Count);

            string lastHashBeforeRestart = LogManager.MetadataHandler.GetCategoryLastHashKey(AuditCategoryConfig.LogName);

            Assert.IsFalse(string.IsNullOrEmpty(lastHashBeforeRestart), "Last record hash should be generated before application restart.");

            // ---------------------------------------------------------
            // Application closes
            // ---------------------------------------------------------

            // Simulate application shutdown by creating a new chain service.
            Sha256ChainService chainServiceAfterRestart = new Sha256ChainService(lastHashBeforeRestart);

            // ---------------------------------------------------------
            // Application instance 2
            // ---------------------------------------------------------

            AuditLogEntry thirdEntry = new AuditLogEntry
            {
                Message = "Third message"
            };

            string thirdHash = chainServiceAfterRestart.Assign(thirdEntry);

            Assert.AreEqual(lastHashBeforeRestart, thirdEntry.PreviousRecordHash,
                "New application instance should continue from the previous last hash.");

            Assert.IsFalse(string.IsNullOrEmpty(thirdHash), "A new record hash should be generated.");

            // ---------------------------------------------------------
            // Verify the chain
            // ---------------------------------------------------------

            entries.Add(thirdEntry);

            LogVerificationReport result = chainServiceAfterRestart.VerifyChain(entries);

            Assert.IsTrue(result.Status, "Hash chain should remain valid after application restart.");

            Assert.AreEqual(3, result.TotalRecords);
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
