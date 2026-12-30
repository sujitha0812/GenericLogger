using CoreLogger.Core;
using CoreLogger.Formatters;
using CoreLogger.Infrastructure;
using CoreLogger.Manager;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Tests
{
    internal static class LoggerTestHelper
    {
        internal static T GetLastLogEntry<T>(LogCategory categoryConfig, TestContext context = null) where T : LogEntryBase, new()
        {
            Thread.Sleep(1);


            string logPath = GetLastSequenceFileName(categoryConfig);
            if (context != null) context.WriteLine(logPath);

            if (!File.Exists(logPath))
                return null;

            using (var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            { 
                string lastLine = null;

                if (categoryConfig.FileFormat == FileFormat.Csv)
                {
                    lastLine = ReadLastCsvRecord(reader, context);
                    if (lastLine == null)
                        return null;
                }
                else
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            lastLine = line;
                    }
                }

                Assert.IsNotNull(lastLine);

                switch (categoryConfig.FileFormat)
                {
                    case FileFormat.Csv:
                        return string.IsNullOrWhiteSpace(categoryConfig.Template)
                            ? CsvLogFormatter.ParseCsvLogEntry<T>(lastLine)
                            : CsvLogFormatter.ParseCsvLogEntry<T>(
                                lastLine,
                                categoryConfig.Template);

                    case FileFormat.Json:
                        return string.IsNullOrWhiteSpace(categoryConfig.Template)
                            ? JsonLogFormatter.ParseLogEntry<T>(lastLine)
                            : JsonLogFormatter.ParseLogEntry<T>(lastLine, categoryConfig.Template);

                    case FileFormat.PlainText:
                    default:
                        return string.IsNullOrWhiteSpace(categoryConfig.Template)
                            ? PlainTextLogFormatter.ParseLogEntry<T>(lastLine)
                            : PlainTextLogFormatter.ParseLogEntry<T>(lastLine, categoryConfig.Template);
                }
            }
        }

        private static string ReadLastCsvRecord(StreamReader reader, TestContext context= null)
        {
            string lastRecord = null;
            var record = new StringBuilder();
            bool insideQuotes = false;
            int lineCount = 0;
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                if (context != null) Debug.WriteLine(line);
                lineCount++;
                if (record.Length > 0)
                    record.Append(Environment.NewLine);

                record.Append(line);

                for (int i = 0; i < line.Length; i++)
                {
                    if (line[i] != '"')
                        continue;

                    // Escaped CSV quote: ""
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        i++;
                        continue;
                    }

                    insideQuotes = !insideQuotes;
                }

                // Complete CSV record
                if (!insideQuotes)
                {
                    if (!string.IsNullOrWhiteSpace(record.ToString()))
                        lastRecord = record.ToString();

                    record.Clear();
                }
            }

            return lineCount == 1 ? null : lastRecord;
        }


        internal static int GetLogFileSequence(string filePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(filePath);

            int underscoreIndex = fileName.LastIndexOf('_');

            // Main/current file: Application.csv
            if (underscoreIndex < 0)
                return 1;

            string suffix = fileName.Substring(underscoreIndex + 1);

            // Rolled file: Application_002.csv
            if (int.TryParse(suffix, out int sequence))
                return sequence;

            return 1;
        }

        internal static string GetLastSequenceFileName(LogCategory settings)
        {
            string currentFolder = LogPathManager.GetCategoryDirectoryName(settings);

            if (string.IsNullOrEmpty(currentFolder) || !Directory.Exists(currentFolder))
                return null;

            string extension = LogPathManager.GetLogExtension(settings.FileFormat);
            string searchPattern = string.Format(
                CultureInfo.InvariantCulture,
                "{0}_*{1}",
                settings.LogName,
                extension);

            string prefix = settings.LogName + "_";

            string lastFile = null;
            int maxSequence = 0;

            foreach (string filePath in Directory.GetFiles(currentFolder, searchPattern))
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);

                if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                string sequenceText = fileName.Substring(prefix.Length);

                int sequence;
                if (!int.TryParse(
                    sequenceText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out sequence))
                {
                    continue;
                }

                if (sequence > maxSequence)
                {
                    maxSequence = sequence;
                    lastFile = Path.GetFileName(filePath);
                }
            }

            // If no sequence file exists, check the base file.
            if (lastFile == null)
            {
                return Path.Combine(currentFolder, $"{settings.LogName}{extension}");
            }

            return Path.Combine(currentFolder, lastFile);
        }
    }
}
