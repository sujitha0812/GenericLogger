using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using Wpf.Ui.Input;

namespace CoreLogger.UI.TestApp
{
    public sealed class PerformanceTestViewModel : ViewModelBase
    {
        private readonly PerfTestRunner _runner;
        private readonly DispatcherTimer _elapsedTimer;
        private DateTime _runStartedAt;
        private CancellationTokenSource _cts;

        // ---- Run settings ----
        private int _threadCount = 4;
        private int _entriesPerThread = 1000;
        private PerfTestMode _mode = PerfTestMode.FixedCount;
        private LogEntryTypeSelection _entryType = LogEntryTypeSelection.Standard;
        private string _categoryKey = "Debug";

        // ---- Common entry template fields (LogEntryBase / shared) ----
        private string _appVersion = "1.0.0";
        private string _station = Environment.MachineName;
        private string _correlationId = "";

        // ---- Standard-only fields (StandardLogEntryBase) ----
        private string _source = "PerfTestWindow";
        private LogLevel _level = LogLevel.Info;
        private string _message = "Perf test entry";
        private bool _includeException;
        private string _exceptionMessage = "Simulated exception for load testing.";

        // ---- Audit-only fields ----
        private string _auditUserId = "loadtest.user";
        private string _auditUserFullName = "Load Test User";
        private string _auditApplicationName = "CoreLogger.UI";
        private string _auditApplicationVersion = "1.0.0";
        private string _auditComputerName = Environment.MachineName;
        private string _auditAction = "Modify";
        private string _auditEntityType = "PerfTest";
        private string _auditEntityId = "PERF";
        private string _auditFieldName = "Value";
        private string _auditOldValue = "0";
        private string _auditNewValue = "1";
        private string _auditReason = "Load test run";

        // ---- State / results ----
        private bool _isRunning;
        private string _statusMessage;
        private TimeSpan _elapsed;
        private int _totalRecords;
        private int _totalErrors;
        private double _throughputPerSecond;
        private double _averageLatencyMs;
        private double _minLatencyMs;
        private double _maxLatencyMs;

        public PerformanceTestViewModel() : this(new PerfTestRunner(new LogManagerWriteTarget()))
        {
        }

        public PerformanceTestViewModel(PerfTestRunner runner)
        {
            _runner = runner;
            ThreadResults = new ObservableCollection<ThreadResult>();

            StartCommand = new AsyncRelayCommand(_ => StartAsync(), _ => !IsRunning);
            StopCommand = new RelayCommand(_ => Stop(), _ => IsRunning);

            _elapsedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _elapsedTimer.Tick += (s, e) => UpdateLiveElapsed();
        }

        // ---- Bindable run settings ----

        public int ThreadCount { get => _threadCount; set => SetProperty(ref _threadCount, value); }
        public int EntriesPerThread { get => _entriesPerThread; set => SetProperty(ref _entriesPerThread, value); }

        public PerfTestMode Mode
        {
            get => _mode;
            set
            {
                if (SetProperty(ref _mode, value))
                    OnPropertyChanged(nameof(CanEditEntriesPerThread));
            }
        }

        public LogEntryTypeSelection EntryType
        {
            get => _entryType;
            set
            {
                if (SetProperty(ref _entryType, value))
                    CategoryKey = value == LogEntryTypeSelection.Audit ? "Audit" : "Debug";
            }
        }

        public string CategoryKey { get => _categoryKey; set => SetProperty(ref _categoryKey, value); }

        // ---- Bindable template fields ----

        public string AppVersion { get => _appVersion; set => SetProperty(ref _appVersion, value); }
        public string Station { get => _station; set => SetProperty(ref _station, value); }
        public string CorrelationId { get => _correlationId; set => SetProperty(ref _correlationId, value); }

        public string Source { get => _source; set => SetProperty(ref _source, value); }
        public LogLevel Level { get => _level; set => SetProperty(ref _level, value); }
        public string Message { get => _message; set => SetProperty(ref _message, value); }
        public bool IncludeException { get => _includeException; set => SetProperty(ref _includeException, value); }
        public string ExceptionMessage { get => _exceptionMessage; set => SetProperty(ref _exceptionMessage, value); }

        public string AuditUserId { get => _auditUserId; set => SetProperty(ref _auditUserId, value); }
        public string AuditUserFullName { get => _auditUserFullName; set => SetProperty(ref _auditUserFullName, value); }
        public string AuditApplicationName { get => _auditApplicationName; set => SetProperty(ref _auditApplicationName, value); }
        public string AuditApplicationVersion { get => _auditApplicationVersion; set => SetProperty(ref _auditApplicationVersion, value); }
        public string AuditComputerName { get => _auditComputerName; set => SetProperty(ref _auditComputerName, value); }
        public string AuditAction { get => _auditAction; set => SetProperty(ref _auditAction, value); }
        public string AuditEntityType { get => _auditEntityType; set => SetProperty(ref _auditEntityType, value); }
        public string AuditEntityId { get => _auditEntityId; set => SetProperty(ref _auditEntityId, value); }
        public string AuditFieldName { get => _auditFieldName; set => SetProperty(ref _auditFieldName, value); }
        public string AuditOldValue { get => _auditOldValue; set => SetProperty(ref _auditOldValue, value); }
        public string AuditNewValue { get => _auditNewValue; set => SetProperty(ref _auditNewValue, value); }
        public string AuditReason { get => _auditReason; set => SetProperty(ref _auditReason, value); }

        // ---- State / results ----

        public bool IsRunning
        {
            get => _isRunning;
            private set
            {
                if (SetProperty(ref _isRunning, value))
                {
                    RelayCommand.RaiseCanExecuteChanged();
                    OnPropertyChanged(nameof(CanEditEntriesPerThread));
                    OnPropertyChanged(nameof(IsNotRunning));
                }
            }
        }

        /// <summary>Plain inverse of IsRunning, for IsEnabled bindings on the
        /// settings panel - avoids needing a converter for a simple negation.</summary>
        public bool IsNotRunning => !IsRunning;

        /// <summary>EntriesPerThread only means anything in FixedCount mode.</summary>
        public bool CanEditEntriesPerThread => !IsRunning && Mode == PerfTestMode.FixedCount;

        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public TimeSpan Elapsed { get => _elapsed; private set => SetProperty(ref _elapsed, value); }
        public int TotalRecords { get => _totalRecords; private set => SetProperty(ref _totalRecords, value); }
        public int TotalErrors { get => _totalErrors; private set => SetProperty(ref _totalErrors, value); }
        public double ThroughputPerSecond { get => _throughputPerSecond; private set => SetProperty(ref _throughputPerSecond, value); }
        public double AverageLatencyMs { get => _averageLatencyMs; private set => SetProperty(ref _averageLatencyMs, value); }
        public double MinLatencyMs { get => _minLatencyMs; private set => SetProperty(ref _minLatencyMs, value); }
        public double MaxLatencyMs { get => _maxLatencyMs; private set => SetProperty(ref _maxLatencyMs, value); }

        public ObservableCollection<ThreadResult> ThreadResults { get; }

        public AsyncRelayCommand StartCommand { get; }
        public RelayCommand StopCommand { get; }

        // ---- Run lifecycle ----

        private async Task StartAsync()
        {
            if (IsRunning) return;

            IsRunning = true;
            StatusMessage = $"Running ({Mode})...";
            ThreadResults.Clear();
            TotalRecords = 0;
            TotalErrors = 0;
            ThroughputPerSecond = 0;
            AverageLatencyMs = 0;
            MinLatencyMs = 0;
            MaxLatencyMs = 0;

            for (int i = 0; i < ThreadCount; i++)
                ThreadResults.Add(new ThreadResult { ThreadIndex = i });

            _cts = new CancellationTokenSource();
            _runStartedAt = DateTime.Now;
            _elapsedTimer.Start();

            var progress = new Progress<PerfProgress>(OnProgress);
            var settings = new PerfTestSettings
            {
                ThreadCount = ThreadCount,
                EntriesPerThread = EntriesPerThread,
                Mode = Mode,
                CategoryKey = CategoryKey
            };

            try
            {
                var result = await _runner.RunAsync(settings, BuildEntry, progress, _cts.Token);
                ApplyFinalResult(result);
                StatusMessage = $"Completed at {DateTime.Now:T}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Run failed: {ex.Message}";
            }
            finally
            {
                _elapsedTimer.Stop();
                IsRunning = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        private void Stop()
        {
            _cts?.Cancel();
            StatusMessage = "Stopping...";
        }

        private void UpdateLiveElapsed()
        {
            Elapsed = DateTime.Now - _runStartedAt;
            if (Elapsed.TotalSeconds > 0)
                ThroughputPerSecond = TotalRecords / Elapsed.TotalSeconds;
        }

        private void OnProgress(PerfProgress progress)
        {
            if (progress.ThreadIndex < 0 || progress.ThreadIndex >= ThreadResults.Count) return;

            var row = ThreadResults[progress.ThreadIndex];
            row.EntriesWritten = progress.EntriesWritten;
            row.Errors = progress.Errors;

            // ThreadResult has no INotifyPropertyChanged - refresh the row so the
            // DataGrid shows the update. Cheap enough at a once-per-100-writes rate.
            ThreadResults[progress.ThreadIndex] = row;

            TotalRecords = 0;
            TotalErrors = 0;
            foreach (var r in ThreadResults)
            {
                TotalRecords += r.EntriesWritten;
                TotalErrors += r.Errors;
            }
        }

        private void ApplyFinalResult(PerfTestResult result)
        {
            Elapsed = result.Elapsed;
            TotalRecords = result.TotalRecords;
            TotalErrors = result.TotalErrors;
            ThroughputPerSecond = result.ThroughputPerSecond;
            AverageLatencyMs = result.AverageLatencyMs;
            MinLatencyMs = result.MinLatencyMs;
            MaxLatencyMs = result.MaxLatencyMs;

            ThreadResults.Clear();
            foreach (var threadResult in result.ThreadResults)
                ThreadResults.Add(threadResult);
        }

        // ---- Entry construction ----

        private LogEntryBase BuildEntry(int sequence)
        {
            if (EntryType == LogEntryTypeSelection.Audit)
            {
                return new AuditLogEntry
                {
                    AppVersion = AppVersion,
                    Station = Station,
                    CorrelationId = CorrelationId,
                    Source = Source,
                    Level = Level,
                    Message = $"{Message} #{sequence}",
                    UserId = AuditUserId,
                    UserFullName = AuditUserFullName,
                    ApplicationName = AuditApplicationName,
                    ApplicationVersion = AuditApplicationVersion,
                    ComputerName = AuditComputerName,
                    Action = AuditAction,
                    EntityType = AuditEntityType,
                    EntityId = $"{AuditEntityId}#{sequence}",
                    FieldName = AuditFieldName,
                    OldValue = AuditOldValue,
                    NewValue = AuditNewValue,
                    Reason = AuditReason
                };
            }

            return new StandardLogEntryBase
            {
                AppVersion = AppVersion,
                Station = Station,
                CorrelationId = CorrelationId,
                Source = Source,
                Level = Level,
                Message = $"{Message} #{sequence}",
                Exception = IncludeException ? new InvalidOperationException(ExceptionMessage) : null
            };
        }
    }

    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected bool SetProperty<T>(
            ref T storage,
            T value,
            [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(storage, value))
                return false;

            storage = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged(
            [CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    public sealed class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(
            Action<object> execute,
            Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        public void Execute(object parameter)
        {
            _execute(parameter);
        }

        public event EventHandler CanExecuteChanged
        {
            add => StaticCanExecuteChanged += value;
            remove => StaticCanExecuteChanged -= value;
        }

        private static event EventHandler StaticCanExecuteChanged;

        public static void RaiseCanExecuteChanged()
        {
            StaticCanExecuteChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<object, Task> _execute;
        private readonly Func<object, bool> _canExecute;

        private bool _isExecuting;

        public AsyncRelayCommand(
            Func<object, Task> execute,
            Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            return !_isExecuting &&
                   (_canExecute == null || _canExecute(parameter));
        }

        public async void Execute(object parameter)
        {
            if (!CanExecute(parameter))
                return;

            try
            {
                _isExecuting = true;
                RaiseCanExecuteChanged();

                await _execute(parameter);
            }
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged();
            }
        }

        public event EventHandler CanExecuteChanged;

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
