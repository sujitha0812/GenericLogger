
using CoreLogger.Core;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using Wpf.Ui.Controls;

namespace CoreLogger.UI.TestApp
{
    /// <summary>
    /// Interaction logic for LoggerSimulator.xaml
    /// </summary>
    public partial class LoggerSimulator : FluentWindow
    {
        public LoggerSimulator()
        {
            isInternal = true;
            InitializeComponent();

            DataContext = this;

            ConfigFolderPath = "SimulationLogConfig.xml";
            LogManager.Initialize(ConfigFolderPath, "");

            LogSettingsConfig = LogManager.GetLogSettingsConfig();
            OldLogSettings = LogManager.GetLogSettingsConfig();

            CreateCategoryItems();
            ShowCategorySettings(MandatoryKeys.Application.ToString());
            isInternal = false;
        }

        private bool isInternal;
        private string ConfigFolderPath;

        private LogSettingsConfig LogSettingsConfig;
        private LogSettingsConfig OldLogSettings;

        public ObservableCollection<string> CategoryItems { get; } = new ObservableCollection<string>();

        private void CreateCategoryItems()
        {
            CategoryItems.Clear();

            if (LogSettingsConfig.LogContainers == null)
                return;

            foreach (var category in LogSettingsConfig.LogContainers)
            {
                if (category == null)
                    continue;

                CategoryItems.Add(category.LogName);
            }
        }

        private void OnImportClicked(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Import Backup History",
                Filter = "XML Files (*.xml)|*.xml",
                DefaultExt = ".xml",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                LogSettingsConfig = LogManager.ConfigLoader.Load(dialog.FileName);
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
                FileName = "BackupHistory.xml"
            };

            if (dialog.ShowDialog() == true)
            {
                LogManager.SaveConfig(LogSettingsConfig, dialog.FileName);
                var filePath = dialog.FileName;
            }
        }

        private void OnSaveClicked(object sender, RoutedEventArgs e)
        {
            if (isInternal) return;
            LogSettingsConfig.DefaultLogPath = SettingsViewerControl.DefaultLogPath;
            LogSettingsConfig.CorrelationMode = SettingsViewerControl.CorrelationMode;
            LogSettingsConfig.RollingPeriod = SettingsViewerControl.RollingPeriod;

            LogSettingsConfig.BackupJob.BackupType = SettingsViewerControl.BackupType;
            LogSettingsConfig.BackupJob.Destination = SettingsViewerControl.BackupDestinationPath;

            var category = LogSettingsConfig.LogContainers.Find(log => log.LogName == SettingsViewerControl.CategoryAttributes?.LogName);
            if (category != null)
            {
                category = SettingsViewerControl.CategoryAttributes;
                LogManager.SaveConfig(LogSettingsConfig);
                OldLogSettings = LogManager.GetLogSettingsConfig();
            }

        }

        private void OnResetClicked(object sender, RoutedEventArgs e)
        {
            LogSettingsConfig = LogManager.GetLogSettingsConfig();
            OldLogSettings = LogManager.GetLogSettingsConfig();
            CreateCategoryItems();
        }


        private void OnTreeViewSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (isInternal) return;

            if (e.NewValue is System.Windows.Controls.TreeViewItem item)
            {
                switch (item.Tag?.ToString())
                {
                    case "Settings":
                        ShowCategorySettings(MandatoryKeys.Application.ToString());
                        break;

                    case "Simulate":
                        ShowSimulator();
                        break;
                }

                return;
            }

            if (e.NewValue is string categoryName)
                ShowCategorySettings(categoryName);
        }

        private void ShowCategorySettings(string categoryName)
        {
            OnSaveClicked(null, new RoutedEventArgs());
            SettingsViewerControl.DefaultLogPath = LogSettingsConfig.DefaultLogPath;
            SettingsViewerControl.CorrelationMode = LogSettingsConfig.CorrelationMode;
            SettingsViewerControl.RollingPeriod = LogSettingsConfig.RollingPeriod;

            SettingsViewerControl.BackupType = LogSettingsConfig.BackupJob.BackupType;
            SettingsViewerControl.BackupDestinationPath = LogSettingsConfig.BackupJob.Destination;

            SettingsViewerControl.CategoryAttributes = LogSettingsConfig.LogContainers.Find(category => category.LogName == categoryName);


            SettingsViewerControl.Visibility = Visibility.Visible;
            LogEntryControl.Visibility = Visibility.Collapsed;
        }

        private void ShowSimulator()
        {
            OnSaveClicked(null, new RoutedEventArgs());
            SettingsViewerControl.Visibility = Visibility.Collapsed;
            LogEntryControl.Visibility = Visibility.Visible;
            LogEntryControl.CategoryItems = CategoryItems;
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (LogManager.IsHashVerifying)
            {
                e.Cancel = true;
                System.Windows.MessageBox.Show("Hash verification is currently in progress. Please wait for it to complete.", "Verification in Progress", System.Windows.MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

    }
}
