using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.Win32;
using Microsoft.WindowsAPICodePack.Dialogs;
using ControlAppearance = Wpf.Ui.Controls.ControlAppearance;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace CoreLogger.UI
{
    public partial class TamperVerifyViewer : UserControl
    {
        public TamperVerifyViewer()
        {
            InitializeComponent();
            DataContext = this;

            LogManager.HashChainVerifyUpdate += OnHashChainVerifyUpdated;
            LogManager.HashChainVerifyComplete += OnHashChainVerifyCompletedStatus;

            durationTimer = new Timer()
            {
                Interval = 1000
            };
            durationTimer.Elapsed += OnTimerElapsed;
        }

        public delegate void SnackbarHandler(string title, string message, ControlAppearance appearance = ControlAppearance.Primary, SymbolRegular icon = SymbolRegular.Info20, TimeSpan? timeout = null);
        public event SnackbarHandler ShowSnack;

        private readonly Stopwatch verificationStopwatch = new Stopwatch();
        private readonly Timer durationTimer;

        #region Dependency Properties

        public static readonly DependencyProperty LogFolderProperty =
            DependencyProperty.Register(
                nameof(LogFolder),
                typeof(string),
                typeof(TamperVerifyViewer),
                new PropertyMetadata(string.Empty));

        public string LogFolder
        {
            get => (string)GetValue(LogFolderProperty);
            set => SetValue(LogFolderProperty, value);
        }


        public static readonly DependencyProperty VerificationSummaryProperty =
            DependencyProperty.Register(
                nameof(VerificationSummary),
                typeof(TamperVerificationSummary),
                typeof(TamperVerifyViewer),
                new PropertyMetadata(null));

        public TamperVerificationSummary VerificationSummary
        {
            get => (TamperVerificationSummary)GetValue(VerificationSummaryProperty);
            set => SetValue(VerificationSummaryProperty, value);
        }

        #endregion


        #region Events

        private void BrowseLogFolderClick(object sender, RoutedEventArgs e)
        {
            var dialog = new CommonOpenFileDialog
            {
                Title = "Select log folder to verify",
                IsFolderPicker = true
            };

            if (dialog.ShowDialog() == CommonFileDialogResult.Ok)
            {
                LogFolder = dialog.FileName;
            }
        }

        private void ExportReportClick(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Export Verification Report",
                Filter = "CSV files (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true,
                FileName = "VerificationReport.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                ExportToCsv(dialog.FileName);
            }
            catch (Exception ex)
            {
            }
        }

        private void ExportToCsv(string filePath)
        {
            var sb = new StringBuilder();

            // Header
            sb.AppendLine("File Name,Size,Total Records,Verified Records,Hash (Start),Hash (End),Status,Details");

            foreach (LogVerificationReport result in VerificationSummary.LogFileResultContainer)
            {
                sb.Append(result.FileName).Append(",");
                sb.Append(result.Size).Append(",");
                sb.Append(result.TotalRecords).Append(",");
                sb.Append(result.VerifiedRecords).Append(",");
                sb.Append(result.HashStart).Append(",");
                sb.Append(result.HashEnd).Append(",");
                sb.Append(result.Status ? "Success" : "Failed").Append(",");
                sb.Append(result.Details);
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private void StartVerificationClick(object sender, RoutedEventArgs e)
        {
            if (VerificationSummary.IsVerifying == null || VerificationSummary.IsVerifying == false)
            {
                if (LogManager.IsBackupRunning)
                {
                    ShowSnack?.Invoke("Warning", "Cannot Verify now. Backup is in process", ControlAppearance.Primary);
                    return;
                }

                if (!Directory.Exists(LogFolder)) return;
                VerificationSummary.IsVerifying = true;

                verificationStopwatch.Restart();
                durationTimer.Start();

                VerificationSummary.Reset();
                LogManager.StartHashVerification(LogFolder);
            }
            else
            {
                VerificationSummary.IsVerifying = false;
                LogManager.StopHashVerification();
            }
        }

        private void OnHashChainVerifyCompletedStatus(object sender, ProcessStatus status)
        {
            LogManager.StopHashVerification();
            Dispatcher.Invoke(() =>
            {
                verificationStopwatch.Stop();
                durationTimer.Stop();

                VerificationSummary.Duration = verificationStopwatch.Elapsed;
                VerificationSummary.EndTime = LogManager.DateTimeProvider.Now;
                VerificationSummary.OverallStatus = (VerificationSummary.InvalidFiles ?? 0) == 0 && (VerificationSummary.BrokenRecords ?? 0) == 0 && (VerificationSummary.TotalRecords ?? 0) != 0;
                VerificationSummary.IsVerifying = false;

                if (status == ProcessStatus.Success)
                {
                    ShowSnack?.Invoke("Verification Completed", "Hash chain verification completed successfully.", ControlAppearance.Success);
                }
                else if (status == ProcessStatus.Fail)
                {
                    ShowSnack?.Invoke("Verification Failed", "Hash chain verification failed.", ControlAppearance.Danger, SymbolRegular.Warning20);
                }
                else
                {
                    ShowSnack?.Invoke("Verification Cancelled", "Hash chain verification Cancelled.", ControlAppearance.Primary);
                }
            });
        }

        private void OnHashChainVerifyUpdated(object sender, LogVerificationReport result)
        {
            Dispatcher.Invoke(() =>
            {
                VerificationSummary.Add(result);
            });
        }

        private void OnTimerElapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                VerificationSummary.Duration = verificationStopwatch.Elapsed;
            });
        }



        private void AddVerificationResultToSummary(LogVerificationReport result)
        {
           
        }

        

        #endregion
    }

}
