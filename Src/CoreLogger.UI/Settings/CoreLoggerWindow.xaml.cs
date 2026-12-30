using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace CoreLogger.UI
{
    /// <summary>
    /// Interaction logic for CoreLoggerWindow.xaml
    /// </summary>
    public partial class CoreLoggerWindow : FluentWindow
    {
        public CoreLoggerWindow(string configFolderPath)
        {
            isInternal = true;
            InitializeComponent();
            isInternal = false;

            DataContext = this;

            ConfigFolderPath = configFolderPath;
            LogManager.Initialize(ConfigFolderPath, "");

            OldLogSettings = LogManager.GetLogSettingsConfig();

            SnackbarService.SetSnackbarPresenter(SnackbarPresenter);
            CreateCategoryItems();
            ShowCategorySettings(MandatoryKeys.Application.ToString());
        }

        public SnackbarService SnackbarService { get; set; } = new SnackbarService();
        private bool isInternal;
        private string ConfigFolderPath;

        private LogSettingsConfig OldLogSettings;
        private bool IsSettingsChanged;

        public ObservableCollection<string> CategoryItems { get; } = new ObservableCollection<string>();
        public TamperVerificationSummary TamperVerification { get; private set; }

        private void CreateCategoryItems()
        {
            CategoryItems.Clear();

            if (OldLogSettings.LogContainers == null)
                return;

            foreach (var category in OldLogSettings.LogContainers)
            {
                if (category == null)
                    continue;

                CategoryItems.Add(category.LogName);
            }
        }

        private void OnExportClicked(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Export Backup History",
                Filter = "XML Files (*.xml)|*.xml",
                DefaultExt = ".xml",
                AddExtension = true,
                FileName = "LogSettings.xml"
            };

            if (dialog.ShowDialog() == true)
            {
                LogManager.SaveConfig(OldLogSettings, dialog.FileName);
            }
        }

        private void OnSaveClicked(object sender, RoutedEventArgs e)
        {
            if (!IsSettingsChanged)
            {
                ShowSnackbar("Information", "No changes to save in settings");
                return;
            }

            OldLogSettings.DefaultLogPath = SettingsViewerControl.DefaultLogPath;
            OldLogSettings.CorrelationMode = SettingsViewerControl.CorrelationMode;
            OldLogSettings.RollingPeriod = SettingsViewerControl.RollingPeriod;

            OldLogSettings.BackupJob.BackupType = SettingsViewerControl.BackupType;
            OldLogSettings.BackupJob.Destination = SettingsViewerControl.BackupDestinationPath;

            int index = OldLogSettings.LogContainers.FindIndex(log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);

            if (index >= 0)
            {
                OldLogSettings.LogContainers[index] = SettingsViewerControl.CategoryAttributes.DeepClone();
            }

            LogManager.SaveConfig(OldLogSettings);
            ShowSnackbar("Information", "Settings Saved Successfully");
            OnValueChanged();
        }

        private void OnResetClicked(object sender, RoutedEventArgs e)
        {
            if (!IsSettingsChanged)
            {
                ShowSnackbar("Information", "No changes to reset in settings");
                return;
            }
            if (LoggerTreeView.SelectedItem is string categoryName)
                ShowCategorySettings(categoryName);
            OnValueChanged();

            ShowSnackbar("Information", "Settings Saved Successfully");
        }


        private async void OnTreeViewSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (isInternal) return;
            if(IsSettingsChanged && await ShowMessageBox("Do you want to save the changes?"))
            {
                OnSaveClicked(null, new RoutedEventArgs());
            }

            SettingsActionGrid.Visibility = Visibility.Collapsed;

            if (e.NewValue is System.Windows.Controls.TreeViewItem item)
            {
                switch (item.Tag?.ToString())
                {
                    case "Settings":
                        ShowCategorySettings(MandatoryKeys.Application.ToString());
                        break;

                    case "Backup":
                        ShowBackupSettings();
                        IsSettingsChanged = false;
                        break;

                    case "Tamper":
                        ShowTamperSettings();
                        IsSettingsChanged = false;
                        break;
                }

                return;
            }

            if (e.NewValue is string categoryName)
                ShowCategorySettings(categoryName);
        }

        private async Task<bool> ShowMessageBox(string message, string title = "Information")
        {
            Wpf.Ui.Controls.MessageBox messageBox = new Wpf.Ui.Controls.MessageBox
                {
                    PrimaryButtonText = "Yes",
                    CloseButtonText = "No",
                    MinWidth = 400,
                    MinHeight = 200,
                    Title = title,
                    Content = new System.Windows.Controls.TextBlock
                    {
                        Text = message,
                        FontSize = 18,
                        TextWrapping = TextWrapping.Wrap,
                        FontWeight = FontWeights.SemiBold
                    }
                };

            Wpf.Ui.Controls.MessageBoxResult result = await messageBox.ShowDialogAsync();
            return result == Wpf.Ui.Controls.MessageBoxResult.Primary;
        }

        private void ShowCategorySettings(string categoryName)
        {
            SettingsViewerControl.DefaultLogPath = OldLogSettings.DefaultLogPath;
            SettingsViewerControl.CorrelationMode = OldLogSettings.CorrelationMode;
            SettingsViewerControl.RollingPeriod = OldLogSettings.RollingPeriod;

            SettingsViewerControl.BackupType = OldLogSettings.BackupJob.BackupType;
            SettingsViewerControl.BackupDestinationPath = OldLogSettings.BackupJob.Destination;

            SettingsViewerControl.CategoryAttributes = OldLogSettings.LogContainers.Find(category => category.LogName == categoryName).DeepClone();

            SettingsActionGrid.Visibility = Visibility.Visible;

            SettingsViewerControl.Visibility = Visibility.Visible;
            BackupLogsViewerControl.Visibility = Visibility.Collapsed;
            TamperVerifyViewerControl.Visibility = Visibility.Collapsed;
        }

        private void ShowBackupSettings()
        {
            BackupLogsViewerControl.SourceLogPath = OldLogSettings.DefaultLogPath;
            BackupLogsViewerControl.BackupLocation = OldLogSettings.BackupJob.Destination;
            BackupLogsViewerControl.BackupType = OldLogSettings.BackupJob.BackupType;
            BackupLogsViewerControl.BackupHistory = new ObservableCollection<BackupHistoryItem>(LogManager.GetBackupHistory());

            SettingsViewerControl.Visibility = Visibility.Collapsed;
            BackupLogsViewerControl.Visibility = Visibility.Visible;
            TamperVerifyViewerControl.Visibility = Visibility.Collapsed;
        }

        private void ShowTamperSettings()
        {
            if (TamperVerification == null)
            {
                TamperVerification = new TamperVerificationSummary();
                TamperVerifyViewerControl.VerificationSummary = TamperVerification;
            }

            TamperVerifyViewerControl.LogFolder = OldLogSettings.DefaultLogPath;
            SettingsViewerControl.Visibility = Visibility.Collapsed;
            BackupLogsViewerControl.Visibility = Visibility.Collapsed;
            TamperVerifyViewerControl.Visibility = Visibility.Visible;
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (LogManager.IsHashVerifying)
            {
                e.Cancel = true;
                ShowSnackbar("Verification in Progress", "Hash verification is currently in progress. Please wait for it to complete.");
                return;
            }
            if (LogManager.IsBackupRunning)
            {
                e.Cancel = true;
                ShowSnackbar("Backup is currently in progress. Please wait for it to complete.", "Backup in Progress");
                return;
            }
        }

        private void OnValueChanged()
        {
            IsSettingsChanged = CheckCoreSettingsChanged() | CheckBackupSettingsChanged() | CheckGeneralSettingsChanged() | CheckSinkSettingsChanged()
                    | CheckChainServiceSettingsChanged() | CheckLogRotationSettingsChanged() | CheckBufferSettingsChanged();
        }
         
        private bool CheckCoreSettingsChanged()
        {
           return SettingsViewerControl.IsCoreSettingsChanged = !string.Equals(OldLogSettings.DefaultLogPath, SettingsViewerControl.DefaultLogPath, StringComparison.Ordinal)
                || OldLogSettings.CorrelationMode != SettingsViewerControl.CorrelationMode
                || OldLogSettings.RollingPeriod != SettingsViewerControl.RollingPeriod;
        }

        private bool CheckBackupSettingsChanged()
        {
            if (OldLogSettings.BackupJob == null)
            {
                return SettingsViewerControl.IsBackupSettingsChanged = SettingsViewerControl.BackupType != default(BackupType)
                    || !string.IsNullOrEmpty(SettingsViewerControl.BackupDestinationPath);
            }

            return SettingsViewerControl.IsBackupSettingsChanged = OldLogSettings.BackupJob.BackupType != SettingsViewerControl.BackupType
                || !string.Equals(OldLogSettings.BackupJob.Destination, SettingsViewerControl.BackupDestinationPath, StringComparison.Ordinal);
        }
        private bool CheckGeneralSettingsChanged()
        {
            LogCategory oldCategory = OldLogSettings.LogContainers.Find(
                log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);

            LogCategory currentCategory =
                SettingsViewerControl.CategoryAttributes;

            return SettingsViewerControl.IsGeneralSettingsChanged =
                oldCategory == null || currentCategory == null
                || oldCategory.Enabled != currentCategory.Enabled
                || oldCategory.IsPerformanceLog != currentCategory.IsPerformanceLog
                || !string.Equals(oldCategory.LogPath, currentCategory.LogPath, StringComparison.Ordinal)
                || oldCategory.FileFormat != currentCategory.FileFormat
                || oldCategory.MinLevel != currentCategory.MinLevel
                || oldCategory.WorkerMode != currentCategory.WorkerMode
                || !string.Equals(oldCategory.Template, currentCategory.Template, StringComparison.Ordinal);
        }

        private bool CheckSinkSettingsChanged()
        {
            LogCategory oldCategory = OldLogSettings.LogContainers.Find(log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);
            LogCategory currentCategory = SettingsViewerControl.CategoryAttributes;

            return SettingsViewerControl.IsSinkSettingsChanged = oldCategory == null || currentCategory == null 
                || oldCategory.SinkMode != currentCategory.SinkMode
                || !string.Equals(oldCategory.ConnectionString, currentCategory.ConnectionString, StringComparison.Ordinal);
        }

        private bool CheckChainServiceSettingsChanged()
        {
            LogCategory oldCategory = OldLogSettings.LogContainers.Find(log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);

            LogCategory currentCategory = SettingsViewerControl.CategoryAttributes;

            return SettingsViewerControl.IsChainSettingsChanged = oldCategory == null || currentCategory == null
                || oldCategory.EnableAuditChain != currentCategory.EnableAuditChain
                || oldCategory.ChainServiceType != currentCategory.ChainServiceType;
        }

        private bool CheckLogRotationSettingsChanged()
        {
            LogCategory oldCategory = OldLogSettings.LogContainers.Find(log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);

            LogCategory currentCategory = SettingsViewerControl.CategoryAttributes;

           return SettingsViewerControl.IsLogRotationSettingsChanged = oldCategory == null || currentCategory == null
                || oldCategory.EnableFileSizeRotation != currentCategory.EnableFileSizeRotation
                || oldCategory.MaxFileSizeBytes != currentCategory.MaxFileSizeBytes;
        }

        private bool CheckBufferSettingsChanged()
        {
            LogCategory oldCategory = OldLogSettings.LogContainers.Find(log => log.LogName == SettingsViewerControl.CategoryAttributes.LogName);

            LogCategory currentCategory = SettingsViewerControl.CategoryAttributes;

            return SettingsViewerControl.IsBufferSettingsChanged = oldCategory == null || currentCategory == null
                || oldCategory.FlushMode != currentCategory.FlushMode
                || oldCategory.BufferSizeInBytes != currentCategory.BufferSizeInBytes;
        }

        public void ShowSnackbar(string title, string message, ControlAppearance appearance = ControlAppearance.Primary, SymbolRegular icon = SymbolRegular.Info20, TimeSpan? timeout = null)
        {
            SnackbarService.Show(title, message, appearance, new SymbolIcon(icon), timeout ?? TimeSpan.FromSeconds(2));
        }

    }
}
