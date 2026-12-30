using CoreLogger.Constants;
using CoreLogger.Manager;
using System;
using System.Globalization;
using System.IO;

namespace CoreLogger.Infrastructure
{
    public static class InternalDiagnostics
    {
        private static readonly object Lock = new object();
        private static string filePath = string.Empty;
        private static string fileName = "CoreLogger.Internal.log";

        static InternalDiagnostics()
        {
            filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
        }

        public static void Configure(string logRootDirectory)
        {
            filePath = Path.Combine(logRootDirectory, filePath);
        }

        public static void Report(string categoryKey, string errorMessage)
        {
            try
            {
                lock (Lock)
                {
                    File.AppendAllText(fileName, $"{LoggerConstants.DateTimeString} [{categoryKey}] {errorMessage}{Environment.NewLine}");
                }
            }
            catch { }
        }
    }
}
