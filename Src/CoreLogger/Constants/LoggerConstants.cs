using CoreLogger.Manager;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Constants
{
    internal static class LoggerConstants
    {
        internal const string Unknown = "UnknownApplication";
        internal const string TemplateTokenPattern = @"\{([^{}]+)\}";
        internal const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
        internal static string DiffBackupFileName = $"Differential_{LogManager.DateTimeProvider.Now:yyyyMMdd_HHmmss}.zip";
        internal static string FullBackupFileName = $"Full_{LogManager.DateTimeProvider.Now:yyyyMMdd_HHmmss}.zip";
        internal static string IncreBackupFileName = $"Incremental_{LogManager.DateTimeProvider.Now:yyyyMMdd_HHmmss}.zip";
        internal static string DateTimeString = LogManager.DateTimeProvider.Now.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
    }
}
