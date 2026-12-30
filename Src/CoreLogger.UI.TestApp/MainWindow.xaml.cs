using CoreLogger.Core;
using CoreLogger.Infrastructure;
using NLog;
using NLog.Config;
using NLog.Targets;
using NLog.Targets.Wrappers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CoreLogger.UI.TestApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            //viewer.DefaultCategoryAttributes = new CategoryAttributes
            //{
            //    LogName = "ApplicationLog",
            //    Enabled = true,
            //    IsPerformanceLog = false,
            //    LogPath = @"C:\Logs\CoreLogger",
            //    Format = LogFormat.Json,
            //    MinLevel = LogLevel.Info,
            //    WorkerMode = WorkerMode.Common,
            //    Template = "{Timestamp} [{Level}] {Message}",

            //    EnableAuditChain = true,
            //    ChainServiceType = ChainServiceType.Sha256,

            //    FlushMode = FlushMode.Immediate,
            //    BufferSizeInBytes = 300,

            //    SinkMode = SinkMode.File,
            //    ConnectionString = "",

            //    EnableFileSizeRotation = true,
            //    MaxFileSizeBytes = 10 * 1024 * 1024
            //};
            //viewer.DefaultLogPath = viewer.BackupDestinationPath = @"C:\Logs\CoreLogger";
            //viewer.CorrelationMode = CorrelationMode.AsyncLocal;
            //viewer.RollingPeriod = RollingPeriod.Weekly;
        }

        //private void Button_Click(object sender, RoutedEventArgs e)
        //{
        //    InitializeCoreLogger();
        //    InitializeNLogger();

        //    LoggerPerformance.RunByRecordCount(threadCount: 1, recordsPerThread: 1, csvPath: @"D:\LoggerPerformance\CoreLoggerPerformance.csv", logAction: () =>
        //    {
        //        CoreLogger.Manager.LogManager.Log("Application", CoreLogger.Core.LogLevel.Info, "Line1\r\nLine2");
        //    });

        //    LoggerPerformance.RunByRecordCount(threadCount: 1, recordsPerThread: 1, csvPath: @"D:\LoggerPerformance\NLoggerPerformance.csv", logAction: () =>
        //    {
        //        NLog.LogManager.GetCurrentClassLogger().Warn("Line1\r\nLine2");
        //    });
        //}

        private static void InitializeNLogger()
        {
            LoggingConfiguration logConfig = new LoggingConfiguration();
            SetupRule(logConfig, "SI-Warnings", NLog.LogLevel.Warn, NLog.LogLevel.Info);
            NLog.LogManager.Configuration = logConfig;
        }

        private static void SetupRule(LoggingConfiguration logConfig, string filePrefix, params NLog.LogLevel[] levels)
        {
            FileTarget fileTarget = new FileTarget();
            AsyncTargetWrapper asyncFileTarget = new AsyncTargetWrapper(fileTarget);
            fileTarget.FileName = $"D:\\Lucid\\Logs\\${{date:format=yyyy-MM-dd}}\\{filePrefix}.log";
            fileTarget.Layout = "${longdate}|${level:uppercase=true:padding=5}|${message}|${exception:format=tostring}";
            LoggingRule rule = new LoggingRule("*", NLog.LogLevel.Trace, fileTarget);
            if (levels.Length > 0)
                for (int i = 0; i < 6; i++)
                    rule.DisableLoggingForLevel(NLog.LogLevel.FromOrdinal(i));
            foreach (NLog.LogLevel logLevel in levels) rule.EnableLoggingForLevel(logLevel);
            logConfig.AddTarget("file", asyncFileTarget);
            logConfig.LoggingRules.Add(rule);
        }

        private static void InitializeCoreLogger()
        {
            CoreLogger.Manager.LogManager.Initialize(@"D:\LoggerConfig.xml", "");
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var config = new LogSettingsConfig
            {
                Application = "SurfaceInspection",
                Version = "1.0.0",
                DefaultLogPath = @"D:\Lucid\Logs",
                CorrelationMode = CorrelationMode.AsyncLocal,
                RollingPeriod = RollingPeriod.Daily,

                LogContainers = new List<LogCategory>
                    {
                        new LogCategory
                        {
                            LogName = "Application",
                            Enabled = true,
                            LogPath = @"D:\Lucid\Logs",
                            FileFormat = FileFormat.PlainText,
                            MinLevel = Core.LogLevel.Info,
                            SinkMode = SinkMode.File,
                            FlushMode = FlushMode.Immediate,
                            BufferSizeInBytes = 300,
                            WorkerMode = WorkerMode.Common,
                            EnableFileSizeRotation = true,
                            MaxFileSizeBytes = 10 * 1024 * 1024
                        },

                        new LogCategory
                        {
                            LogName = "Audit",
                            Enabled = true,
                            LogPath = @"D:\Lucid\Logs",
                            FileFormat = FileFormat.Csv,
                            MinLevel = Core.LogLevel.Info,
                            EnableAuditChain = true,
                            ChainServiceType = ChainServiceType.Sha256,
                            SinkMode = SinkMode.File,
                            FlushMode = FlushMode.Buffer,
                            BufferSizeInBytes = 300,
                            WorkerMode = WorkerMode.Dedicated,
                            EnableFileSizeRotation = true,
                            MaxFileSizeBytes = 10 * 1024 * 1024
                        },

                        new LogCategory
                        {
                            LogName = "Performance",
                            Enabled = true,
                            IsPerformanceLog = true,
                            LogPath = @"D:\Lucid\Logs",
                            FileFormat = FileFormat.PlainText,
                            MinLevel = Core.LogLevel.Info,
                            SinkMode = SinkMode.File,
                            FlushMode = FlushMode.Buffer,
                            BufferSizeInBytes = 1024,
                            WorkerMode = WorkerMode.Common,
                            EnableFileSizeRotation = true,
                            MaxFileSizeBytes = 20 * 1024 * 1024
                        },

                        new LogCategory
                        {
                            LogName = "Communication",
                            Enabled = false,
                            LogPath = @"D:\Lucid\Logs",
                            FileFormat = FileFormat.PlainText,
                            SinkMode = SinkMode.File,
                            FlushMode = FlushMode.Immediate,
                            BufferSizeInBytes = 300,
                            WorkerMode = WorkerMode.Common
                        }
                    },

                BackupJob = new BackupJobSettings
                {
                    BackupType = BackupType.Full,
                    Destination = @"D:\Lucid\Backup",
                }
            };

            CoreLoggerWindow viewer = new CoreLoggerWindow(@"D:\Lucid\SurfaceInspection\AppData\Settings\LoggerConfig.xml")
            {
                WindowState = WindowState.Maximized
            };
            viewer.ShowDialog();
        }
    }
}
