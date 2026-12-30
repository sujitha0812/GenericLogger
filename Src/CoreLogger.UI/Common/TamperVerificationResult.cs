using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.UI
{
    public class TamperVerificationSummary : INotifyPropertyChanged
    {
        private bool? _isVerifying;
        public bool? IsVerifying
        {
            get => _isVerifying;
            set
            {
                if (IsVerifying == value)
                    return;

                _isVerifying = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(IsVerifying)));
            }
        }

        private int? _totalFiles;
        public int? TotalFiles
        {
            get => _totalFiles;
            set
            {
                if (_totalFiles == value)
                    return;

                _totalFiles = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(TotalFiles)));
            }
        }

        private int? _validFiles;
        public int? ValidFiles
        {
            get => _validFiles;
            set
            {
                if (_validFiles == value)
                    return;

                _validFiles = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(ValidFiles)));
            }
        }

        private int? _invalidFiles;
        public int? InvalidFiles
        {
            get => _invalidFiles;
            set
            {
                if (_invalidFiles == value)
                    return;

                _invalidFiles = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(InvalidFiles)));
            }
        }

        private DateTime? _startTime;
        public DateTime? StartTime
        {
            get => _startTime;
            set
            {
                if (_startTime == value)
                    return;

                _startTime = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(StartTime)));
            }
        }

        private DateTime? _endTime;
        public DateTime? EndTime
        {
            get => _endTime;
            set
            {
                if (_endTime == value)
                    return;

                _endTime = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(EndTime)));
            }
        }

        private TimeSpan? _duration;
        public TimeSpan? Duration
        {
            get => _duration;
            set
            {
                if (_duration == value)
                    return;

                _duration = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(Duration)));
            }
        }

        private string _algorithm;
        public string Algorithm
        {
            get => _algorithm;
            set
            {
                if (_algorithm == value)
                    return;

                _algorithm = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(Algorithm)));
            }
        }

        private long? _totalRecords;
        public long? TotalRecords
        {
            get => _totalRecords;
            set
            {
                if (_totalRecords == value)
                    return;

                _totalRecords = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(TotalRecords)));
            }
        }

        private int? _verifiedRecords;
        public int? VerifiedRecords
        {
            get => _verifiedRecords;
            set
            {
                if (_verifiedRecords == value)
                    return;

                _verifiedRecords = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(VerifiedRecords)));
            }
        }

        private int? _brokenRecords;
        public int? BrokenRecords
        {
            get => _brokenRecords;
            set
            {
                if (_brokenRecords == value)
                    return;

                _brokenRecords = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(BrokenRecords)));
            }
        }

        private bool? _overallStatus;
        public bool? OverallStatus
        {
            get => _overallStatus;
            set
            {
                if (_overallStatus == value)
                    return;

                _overallStatus = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(OverallStatus)));
            }
        }

        public void Reset()
        {
            TotalFiles = 0;
            ValidFiles = 0;
            InvalidFiles = 0;

            StartTime = LogManager.DateTimeProvider.Now;
            EndTime = null;
            Duration = null;

            Algorithm = ChainServiceType.Sha256.ToString();

            TotalRecords = 0;
            VerifiedRecords = 0;
            BrokenRecords = 0;

            OverallStatus = null;

            LogFileResultContainer.Clear();
        }

        private ObservableCollection<LogVerificationReport> _logFileResultContainer = new ObservableCollection<LogVerificationReport>();

        public void Add(LogVerificationReport result)
        {
            if (result == null)
                return;

            LogFileResultContainer.Add(result);

            TotalFiles = (TotalFiles ?? 0) + 1;
            if (result.Status)
                ValidFiles = (ValidFiles ?? 0) + 1;
            else
                InvalidFiles = (InvalidFiles ?? 0) + 1;

            TotalRecords = (TotalRecords ?? 0) + result.TotalRecords;
            VerifiedRecords = (VerifiedRecords ?? 0) + result.VerifiedRecords;
            BrokenRecords = (BrokenRecords ?? 0) + result.TotalRecords - result.VerifiedRecords;

            OverallStatus = (InvalidFiles ?? 0) == 0 && (BrokenRecords ?? 0) == 0;
        }

        public ObservableCollection<LogVerificationReport> LogFileResultContainer
        {
            get => _logFileResultContainer;
            set
            {
                if (_logFileResultContainer == value)
                    return;

                _logFileResultContainer = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LogFileResultContainer)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
