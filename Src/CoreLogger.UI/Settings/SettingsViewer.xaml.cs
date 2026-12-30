using CoreLogger.Core;
using CoreLogger.Infrastructure;
using Microsoft.WindowsAPICodePack.Dialogs;
using System;
using System.Collections.Generic;
using System.IO;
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

namespace CoreLogger.UI
{
    /// <summary>
    /// Interaction logic for SettingsViewer.xaml
    /// </summary>
    public partial class SettingsViewer : UserControl
    {
        public SettingsViewer()
        {
            InitializeComponent();
        }

        public delegate void ValueChangedHandler();
        public event ValueChangedHandler ValueChanged;

        #region Dependency Properties

        public bool IsCoreSettingsChanged
        {
            get { return (bool)GetValue(IsCoreSettingsChangedProperty); }
            set { SetValue(IsCoreSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsCoreSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsCoreSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsBackupSettingsChanged
        {
            get { return (bool)GetValue(IsBackupSettingsChangedProperty); }
            set { SetValue(IsBackupSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsBackupSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsBackupSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsGeneralSettingsChanged
        {
            get { return (bool)GetValue(IsGeneralSettingsChangedProperty); }
            set { SetValue(IsGeneralSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsGeneralSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsGeneralSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsChainSettingsChanged
        {
            get { return (bool)GetValue(IsChainSettingsChangedProperty); }
            set { SetValue(IsChainSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsChainSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsChainSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsSinkSettingsChanged
        {
            get { return (bool)GetValue(IsSinkSettingsChangedProperty); }
            set { SetValue(IsSinkSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsSinkSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsSinkSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsBufferSettingsChanged
        {
            get { return (bool)GetValue(IsBufferSettingsChangedProperty); }
            set { SetValue(IsBufferSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsBufferSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsBufferSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));

        public bool IsLogRotationSettingsChanged
        {
            get { return (bool)GetValue(IsLogRotationSettingsChangedProperty); }
            set { SetValue(IsLogRotationSettingsChangedProperty, value); }
        }

        public static readonly DependencyProperty IsLogRotationSettingsChangedProperty =
            DependencyProperty.Register(nameof(IsLogRotationSettingsChanged), typeof(bool), typeof(SettingsViewer), new PropertyMetadata(false));


        public BackupType BackupType
        {
            get => (BackupType)GetValue(BackupTypeProperty);
            set => SetValue(BackupTypeProperty, value);
        }

        public static readonly DependencyProperty BackupTypeProperty =
            DependencyProperty.Register(
                nameof(BackupType),
                typeof(BackupType),
                typeof(SettingsViewer),
                new PropertyMetadata(default(BackupType)));


        public string BackupDestinationPath
        {
            get => (string)GetValue(BackupDestinationPathProperty);
            set => SetValue(BackupDestinationPathProperty, value);
        }

        public static readonly DependencyProperty BackupDestinationPathProperty =
            DependencyProperty.Register(
                nameof(BackupDestinationPath),
                typeof(string),
                typeof(SettingsViewer),
                new PropertyMetadata(string.Empty));


        public CorrelationMode CorrelationMode
        {
            get => (CorrelationMode)GetValue(CorrelationModeProperty);
            set => SetValue(CorrelationModeProperty, value);
        }

        public static readonly DependencyProperty CorrelationModeProperty =
            DependencyProperty.Register(
                nameof(CorrelationMode),
                typeof(CorrelationMode),
                typeof(SettingsViewer),
                new PropertyMetadata(default(CorrelationMode)));


        public RollingPeriod RollingPeriod
        {
            get => (RollingPeriod)GetValue(RollingPeriodProperty);
            set => SetValue(RollingPeriodProperty, value);
        }

        public static readonly DependencyProperty RollingPeriodProperty =
            DependencyProperty.Register(
                nameof(RollingPeriod),
                typeof(RollingPeriod),
                typeof(SettingsViewer),
                new PropertyMetadata(default(RollingPeriod)));


        public string DefaultLogPath
        {
            get => (string)GetValue(DefaultLogPathProperty);
            set => SetValue(DefaultLogPathProperty, value);
        }

        public static readonly DependencyProperty DefaultLogPathProperty =
            DependencyProperty.Register(
                nameof(DefaultLogPath),
                typeof(string),
                typeof(SettingsViewer),
                new PropertyMetadata(string.Empty));


        public LogCategory CategoryAttributes
        {
            get => (LogCategory)GetValue(CategoryAttributesProperty);
            set => SetValue(CategoryAttributesProperty, value);
        }

        public static readonly DependencyProperty CategoryAttributesProperty =
            DependencyProperty.Register(
                nameof(CategoryAttributes),
                typeof(LogCategory),
                typeof(SettingsViewer),
                new PropertyMetadata(null));

        #endregion

        private void BackupPathButtonClicked(object sender, RoutedEventArgs e)
        {
            BackupDestinationPath = SelectFolder("Select Backup Folder", BackupDestinationPath);
            ValueChanged?.Invoke();
        }

        private void CategoryLogPathButtonClicked(object sender, RoutedEventArgs e)
        {
            CategoryAttributes.LogPath = SelectFolder("Select Category Log Folder", CategoryAttributes.LogPath);
            ValueChanged?.Invoke();
        }

        private void DefaultLogPathButtonClicked(object sender, RoutedEventArgs e)
        {
            DefaultLogPath = SelectFolder("Select Default Log Folder", DefaultLogPath);
            ValueChanged?.Invoke();
        }

        private string SelectFolder(string title, string currentPath)
        {
            using (var dialog = new CommonOpenFileDialog())
            {
                dialog.Title = title;
                dialog.IsFolderPicker = true;
                dialog.Multiselect = false;

                if (!string.IsNullOrWhiteSpace(currentPath) && Directory.Exists(currentPath))
                {
                    dialog.InitialDirectory = currentPath;
                }

                return dialog.ShowDialog() == CommonFileDialogResult.Ok ? dialog.FileName : currentPath;
            }
        }

        private void OnComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ValueChanged?.Invoke();
        }

        private void OnTextboxFocusLost(object sender, RoutedEventArgs e)
        {
            if(sender == connectionStrTextbox)
            {
                CategoryAttributes.ConnectionString = connectionStrTextbox.Text;
            }
            if(sender == templateTextbox)
            {
                CategoryAttributes.Template = templateTextbox.Text;
            }

            ValueChanged?.Invoke();
        }

        private void OnSpinBoxValueChanged(object sender, string e)
        {
            ValueChanged?.Invoke();
        }

        private void OnCheckChanged(object sender, RoutedEventArgs e)
        {
            ValueChanged?.Invoke();
        }
    }
}

