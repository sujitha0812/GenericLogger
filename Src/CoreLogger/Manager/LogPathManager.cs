using CoreLogger.Core;
using CoreLogger.Infrastructure;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Manager
{
    public static class LogPathManager
    {
        private static string rootPath;
        private static bool IsInitialized;
        public const string CsvExtension = ".csv";
        public const string LogExtension = ".log";
        public const string JsonExtension = ".json";
        internal const string DailyFolderFormat = "yyyy-MM-dd";
        internal const string WeeklyFolder = "yyyy-'W'ww";
        internal const string DefaultLogPath = @"D:\Lucid\Logs";

        internal static string RootPath
        {
            get
            {
                EnsureInitialized();
                return rootPath;
            }
        }

        internal static string CurrentPeriodFolder
        {
            get
            {
                DateTime periodStart = LogManager.RollingPeriodHandler.CurrentPeriodStart;

                if (LogManager.LogSettingsConfig.RollingPeriod == RollingPeriod.Weekly)
                {
                    int week = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(periodStart, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                    return string.Format(CultureInfo.InvariantCulture, "{0:yyyy}-W{1:00}", periodStart, week);
                }

                return periodStart.ToString(DailyFolderFormat, CultureInfo.InvariantCulture);
            }
        }

        internal static void Initialize(string path)
        {
            if (IsInitialized)
            {
                string fullPath = Path.GetFullPath(path);
                if (string.Equals(rootPath,fullPath,StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Log root path cannot be null or empty.",nameof(path));
            }

            rootPath = Path.GetFullPath(path);
            Directory.CreateDirectory(rootPath);

            IsInitialized = true;
        }

        internal static void RegisterCategoryPath(LogCategory settings)
        {
            EnsureInitialized();
            string path = GetCategoryDirectoryName(settings);
            var x = Path.GetPathRoot(path);
            Directory.CreateDirectory(path);
        }

        public static string GetCategoryDirectoryName(LogCategory settings)
        {
            EnsureInitialized();
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            string categoryRootPath = string.IsNullOrWhiteSpace(settings.LogPath) ? RootPath : settings.LogPath;
            return Path.Combine(categoryRootPath, CurrentPeriodFolder);
        }

        private static void EnsureInitialized()
        {
            if (!IsInitialized)
            {
                throw new InvalidOperationException("LogPathManager has not been initialized. Call LogPathManager.Initialize() during logger startup.");
            }
        }

        public static string GetLogExtension(FileFormat fileFormat)
        {
            switch(fileFormat)
            {
                case FileFormat.Csv:
                    return CsvExtension;

                case FileFormat.Json:
                    return JsonExtension;

                case FileFormat.PlainText:
                default:
                    return LogExtension;
            }
        }
    }
}