using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using ControlAppearance = Wpf.Ui.Controls.ControlAppearance;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace CoreLogger.UI
{
    public partial class BackupLogsViewer : UserControl
    {
        public BackupLogsViewer()
        {
            InitializeComponent();
            DataContext = this;

            LogManager.BackupCompleted += OnBackupCompleted;
            backupTimer.Tick += BackupDurationTimerTick;
        }

        public delegate void SnackbarHandler(string title, string message, ControlAppearance appearance = ControlAppearance.Primary, SymbolRegular icon = SymbolRegular.Info20, TimeSpan? timeout = null);
        public event SnackbarHandler ShowSnack;

        private readonly Stopwatch backupStopwatch = new Stopwatch();
        private readonly DispatcherTimer backupTimer = new DispatcherTimer()
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        #region Dependency Properties

        public TimeSpan? Duration
        {
            get => (TimeSpan?)GetValue(DurationProperty);
            set => SetValue(DurationProperty, value);
        }
        public static readonly DependencyProperty DurationProperty =
            DependencyProperty.Register(nameof(Duration), typeof(TimeSpan?), typeof(BackupLogsViewer), new PropertyMetadata(null));

        public bool IsBackupRunning
        {
            get { return (bool)GetValue(IsBackupRunningProperty); }
            set { SetValue(IsBackupRunningProperty, value); }
        }
        public static readonly DependencyProperty IsBackupRunningProperty =
            DependencyProperty.Register(nameof(IsBackupRunning), typeof(bool), typeof(BackupLogsViewer), new PropertyMetadata(false));

        public string SourceLogPath
        {
            get { return (string)GetValue(SourceLogPathProperty); }
            set { SetValue(SourceLogPathProperty, value); }
        }
        public static readonly DependencyProperty SourceLogPathProperty =
            DependencyProperty.Register(nameof(SourceLogPath),typeof(string),typeof(BackupLogsViewer),new PropertyMetadata(string.Empty));

        public string BackupLocation
        {
            get { return (string)GetValue(BackupLocationProperty); }
            set { SetValue(BackupLocationProperty, value); }
        }
        public static readonly DependencyProperty BackupLocationProperty =
            DependencyProperty.Register(nameof(BackupLocation),typeof(string),typeof(BackupLogsViewer),new PropertyMetadata(string.Empty));

        public BackupType BackupType
        {
            get { return (BackupType)GetValue(BackupTypeProperty); }
            set { SetValue(BackupTypeProperty, value); }
        }
        public static readonly DependencyProperty BackupTypeProperty =
            DependencyProperty.Register(nameof(BackupType), typeof(BackupType), typeof(BackupLogsViewer), new PropertyMetadata(BackupType.Full));

        public string StartTime
        {
            get { return (string)GetValue(StartTimeProperty); }
            set { SetValue(StartTimeProperty, value); }
        }
        public static readonly DependencyProperty StartTimeProperty =
            DependencyProperty.Register(nameof(StartTime),typeof(string),typeof(BackupLogsViewer),new PropertyMetadata("02:00"));

        public ObservableCollection<BackupHistoryItem> BackupHistory
        {
            get { return (ObservableCollection<BackupHistoryItem>)GetValue(BackupHistoryProperty); }
            set { SetValue(BackupHistoryProperty, value); }
        }
        public static readonly DependencyProperty BackupHistoryProperty =
            DependencyProperty.Register(nameof(BackupHistory),typeof(ObservableCollection<BackupHistoryItem>),typeof(BackupLogsViewer),new PropertyMetadata(null));

        #endregion

        private void RunBackupClicked(object sender, RoutedEventArgs e)
        {
            if (!IsBackupRunning)
            {
                if (LogManager.IsHashVerifying)
                {
                    ShowSnack?.Invoke("Warning", "Cannot Backup now. Hash Verification is in process", ControlAppearance.Primary);
                    return;
                }

                IsBackupRunning = true;
                backupStopwatch.Restart();
                Duration = TimeSpan.Zero;
                backupTimer.Start();
                LogManager.StartBackup(false, (BackupType)Enum.Parse(typeof(BackupType), BackupModeComboBox.SelectedItem.ToString()));
            }
            else
            {
                LogManager.CancelBackup();
                StopBackupTimer();
                IsBackupRunning = false;
                RefreshBackupHistory();
            }
        }

        private void RefreshHistoryClicked(object sender, RoutedEventArgs e)
        {
            RefreshBackupHistory();
        }

        private void RefreshBackupHistory()
        {
            var history = LogManager.GetBackupHistory();
            BackupHistory = new ObservableCollection<BackupHistoryItem>(history);
        }

        private void BackupDurationTimerTick(object sender, EventArgs e)
        {
            Duration = backupStopwatch.Elapsed;
        }

        private void OnBackupCompleted(object sender, BackupResult result)
        {
            LogManager.CancelBackup();
            Dispatcher.Invoke(() =>
            {
                StopBackupTimer();
                IsBackupRunning = false;
                RefreshBackupHistory();

                if (result.Success)
                    ShowSnack?.Invoke("Backup Completed", result.Message,ControlAppearance.Success);
                else
                    ShowSnack?.Invoke("Backup Failed", result.Message, ControlAppearance.Danger, SymbolRegular.Warning20);
            });
        }

        private void StopBackupTimer()
        {
            backupTimer.Stop();
            backupStopwatch.Stop();

            Duration = backupStopwatch.Elapsed;
        }

        private void ViewBackupClicked(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is BackupHistoryItem backup)
            {
                var path = backup.Location;

                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    ShowSnack("Backup Location", $"Backup location does not exist:\n{path}");

                    return;
                }

                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{path}\"",
                        UseShellExecute = true
                    });
                }
                else
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"\"{path}\"",
                        UseShellExecute = true
                    });
                }
            }
        }
    }
}
