using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CoreLogger.UI.TestApp
{
    public partial class LogEntryControl : UserControl
    {
        public LogEntryControl()
        {
            InitializeComponent();
            DataContext = this;
        }

        public bool IsAuditSelected
        {
            get { return (bool)GetValue(IsAuditSelectedProperty); }
            set { SetValue(IsAuditSelectedProperty, value); }
        }

        // Using a DependencyProperty as the backing store for IsAuditSelected.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty IsAuditSelectedProperty =
            DependencyProperty.Register(nameof(IsAuditSelected), typeof(bool), typeof(LogEntryControl), new PropertyMetadata(false));


        public ObservableCollection<string> CategoryItems
        {
            get { return (ObservableCollection<string>)GetValue(CategoryItemsProperty); }
            set { SetValue(CategoryItemsProperty, value); }
        }

        public static readonly DependencyProperty CategoryItemsProperty =
            DependencyProperty.Register(
                "CategoryItems",
                typeof(ObservableCollection<string>),
                typeof(LogEntryControl),
                new PropertyMetadata(null));

        private CancellationTokenSource _simulationCancellationTokenSource;
        private Task _simulationTask;
        private string category;

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            GenerateAndRaise();

            StandardLogEntryBase standardEntry = null;
            AuditLogEntry auditEntry = null;
            bool isAuditSelected = IsAuditSelected;
            category = CategoryComboBox.SelectedItem.ToString();
            if (isAuditSelected)
            {
                auditEntry = BuildAuditEntry();
            }
            else
            {
                standardEntry = BuildStandardEntry();
            }

            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;
            CategoryComboBox.IsEnabled = false;

            _simulationCancellationTokenSource = new CancellationTokenSource();

            _simulationTask = Task.Run(() => GenerateLogs(auditEntry, standardEntry, isAuditSelected, _simulationCancellationTokenSource.Token), _simulationCancellationTokenSource.Token);
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if (_simulationCancellationTokenSource != null)
            {
                _simulationCancellationTokenSource.Cancel();
            }

            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
            CategoryComboBox.IsEnabled = true;
            OutputListBox.Items.Clear();
        }

        private void CategorySelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            IsAuditSelected = CategoryComboBox.SelectedItem != null && CategoryComboBox.SelectedItem.ToString() == MandatoryKeys.Audit.ToString();
        }

        private void GenerateLogs(AuditLogEntry auditEntry, StandardLogEntryBase standardEntry, bool isAuditSelected, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (isAuditSelected)
                {
                    LogManager.LogAudit(auditEntry);
                }
                else
                {
                    LogManager.Log(category, LogLevel.Error, standardEntry.Message, standardEntry.Exception);
                }
                // Prevent 100% CPU usage and control logging rate.
                if (cancellationToken.WaitHandle.WaitOne(100))
                {
                    break;
                }
            }

            LogManager.ReleaseHandles();
        }

        private void GenerateAndRaise()
        {
            LogEntryBase entry = IsAuditSelected ? BuildAuditEntry() : BuildStandardEntry();

            OutputListBox.Items.Insert(0, $"{entry.Timestamp:HH:mm:ss} [{entry.GetType().Name}] {Describe(entry)}");
        }

        private StandardLogEntryBase BuildStandardEntry()
        {
            return new StandardLogEntryBase
            {
                AppVersion = Std_AppVersion.Text,
                Station = Std_Station.Text,
                CorrelationId = string.IsNullOrWhiteSpace(Std_CorrelationId.Text)
                    ? Guid.NewGuid().ToString("N")
                    : Std_CorrelationId.Text,
                Source = Std_Source.Text,
                Level = (LogLevel)Std_Level.SelectedItem,
                Message = Std_Message.Text,
                Exception = string.IsNullOrWhiteSpace(Std_ExceptionMessage.Text) ? null : new Exception(Std_ExceptionMessage.Text)
            };
        }

        private AuditLogEntry BuildAuditEntry()
        {
            return new AuditLogEntry
            {
                AppVersion = Aud_AppVersion.Text,
                Station = Aud_Station.Text,
                CorrelationId = string.IsNullOrWhiteSpace(Aud_CorrelationId.Text)
                    ? Guid.NewGuid().ToString("N")
                    : Aud_CorrelationId.Text,
                Source = Aud_Source.Text,
                Level = (LogLevel)Aud_Level.SelectedItem,
                Message = Aud_Message.Text,
                UserId = Aud_UserId.Text,
                UserFullName = Aud_UserFullName.Text,
                ApplicationName = Aud_ApplicationName.Text,
                ApplicationVersion = Aud_ApplicationVersion.Text,
                ComputerName = Aud_ComputerName.Text,
                Action = Aud_Action.Text,
                EntityType = Aud_EntityType.Text,
                EntityId = Aud_EntityId.Text,
                FieldName = Aud_FieldName.Text,
                OldValue = Aud_OldValue.Text,
                NewValue = Aud_NewValue.Text,
                Reason = Aud_Reason.Text
                // EventId, IsSigned, signature fields, RecordHash/PreviousRecordHash are
                // internal-set — populate those via your chain/signature service before persisting.
            };
        }

        private static string Describe(LogEntryBase entry)
        {
            AuditLogEntry auditEntry = entry as AuditLogEntry;
            if (auditEntry != null)
            {
                return string.Format(
                    "{0} on {1}/{2} by {3}",
                    auditEntry.Action,
                    auditEntry.EntityType,
                    auditEntry.EntityId,
                    auditEntry.UserId);
            }

            StandardLogEntryBase standardEntry = entry as StandardLogEntryBase;
            if (standardEntry != null)
            {
                return string.Format(
                    "{0} - {1}",
                    standardEntry.Level,
                    standardEntry.Message);
            }

            return entry.CorrelationId;
        }
    }
}