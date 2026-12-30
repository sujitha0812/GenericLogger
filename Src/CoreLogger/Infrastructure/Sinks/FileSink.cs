using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

namespace CoreLogger.Infrastructure
{
    public sealed class FileSink : LogSinkBase<string>
    {
        private readonly Mutex CrossProcessMutex;

        private FileStream FileStream;
        private StreamWriter StreamWriter;

        private string currentFilePath;

        public string HeaderLine { get; set; }

        public FileSink(LogCategory settings) : base(settings)
        {
            Directory.CreateDirectory(Settings.LogPath);

            var mutexName = "Global\\CoreLogger_" + SanitizeForMutexName(Path.Combine(Settings.LogPath, Settings.LogName));
            CrossProcessMutex = new Mutex(false, mutexName);
        }


        protected override bool OpenTargetHandle(bool rollTarget)
        {
            CrossProcessMutex.WaitOne();

            try
            {
                currentFilePath = GetLogFilePath(rollTarget);
                string currentFolder = Path.GetDirectoryName(currentFilePath);
                if (!string.IsNullOrWhiteSpace(currentFolder)) Directory.CreateDirectory(currentFolder);

                bool isNewFile = !File.Exists(currentFilePath);

                // CSV: Roll file when the header has changed.
                if (!isNewFile && IsCsvHeaderChanged(currentFilePath))
                {
                    currentFilePath = GetNextLogFilePath();
                    isNewFile = true;
                }

                FileStream = new FileStream(currentFilePath,FileMode.Append,FileAccess.Write,FileShare.ReadWrite, Settings.BufferSizeInBytes);
                StreamWriter = new StreamWriter(FileStream, new UTF8Encoding(false), Settings.BufferSizeInBytes)
                {
                    AutoFlush = Settings.FlushMode == FlushMode.Immediate,
                };

                if (isNewFile && Settings.FileFormat == FileFormat.Csv && !string.IsNullOrWhiteSpace(HeaderLine))
                {
                    StreamWriter.WriteLine(HeaderLine);
                }

                return true;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());

                StreamWriter?.Dispose();
                FileStream?.Dispose();

                StreamWriter = null;
                FileStream = null;

                return false;
            }
            finally
            {
                CrossProcessMutex.ReleaseMutex();
            }
        }

        public override bool ReleaseHandle()
        {
            try
            {
                StreamWriter?.Flush();
                StreamWriter?.Dispose();
                FileStream?.Dispose();

                StreamWriter = null;
                FileStream = null;

                return true;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());

                StreamWriter = null;
                FileStream = null;

                return false;
            }
            finally
            {
                IsTargetOpen = false;
            }
        }

        protected override void FlushTarget()
        {
            try
            {
                StreamWriter?.Flush();
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
            }
        }

        protected override void WriteLogEntry(string logEntry)
        {
            if (StreamWriter == null)
                return;

            CrossProcessMutex.WaitOne();

            try
            {
                StreamWriter.WriteLine(logEntry);
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
            }
            finally
            {
                CrossProcessMutex.ReleaseMutex();
            }
        }

        protected override long GetCurrentTargetSizeBytes()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(currentFilePath) || !File.Exists(currentFilePath))
                    return 0;

                return new FileInfo(currentFilePath).Length;
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(Settings.LogName, ex.ToString());
                return 0;
            }
        }

        protected override void OnPeriodRolled()
        {
            currentFilePath = null;
        }

        private string GetLogFilePath(bool rollTarget)
        {
            int sequence = GetLogSequence(rollTarget);

            string fileName = sequence == 0 
                ? $"{Settings.LogName}{LogPathManager.GetLogExtension(Settings.FileFormat)}" 
                : string.Format(CultureInfo.InvariantCulture,"{0}_{1:000}{2}",Settings.LogName,sequence, LogPathManager.GetLogExtension(Settings.FileFormat));

            return Path.Combine(LogPathManager.GetCategoryDirectoryName(Settings),fileName);
        }

        private bool IsCsvHeaderChanged(string filePath)
        {
            if (string.IsNullOrWhiteSpace(HeaderLine))
                return false;

            using (var reader = new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true)) 
            {
                string existingHeader = reader.ReadLine();

                return !string.Equals(existingHeader, HeaderLine, StringComparison.Ordinal);
            }
        }

        private string GetNextLogFilePath()
        {
            int sequence = GetLogSequence(true);
            string fileName = string.Format(CultureInfo.InvariantCulture,"{0}_{1:000}{2}",
                Settings.LogName,sequence, LogPathManager.GetLogExtension(Settings.FileFormat));
            return Path.Combine(LogPathManager.GetCategoryDirectoryName(Settings),fileName);
        }

        //private int GetLogSequence(bool isNextSequence)
        //{
        //    int maxSequence = 0;
        //    string searchPattern = $"{Settings.LogName}_*{LogPathManager.GetLogExtension(Settings.FileFormat)}";
        //    string currentFolder = LogPathManager.GetCategoryDirectoryName(Settings);
        //    if (!string.IsNullOrWhiteSpace(currentFolder))
        //        Directory.CreateDirectory(currentFolder);

        //    foreach (string filePath in Directory.GetFiles(currentFolder, searchPattern))
        //    {
        //        string fileName = Path.GetFileNameWithoutExtension(filePath);

        //        string prefix = Settings.LogName + "_";

        //        if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        //        {
        //            continue;
        //        }

        //        string sequenceText = fileName.Substring(prefix.Length);

        //        if (int.TryParse(sequenceText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sequence))
        //        {
        //            if (sequence > maxSequence)
        //                maxSequence = sequence;
        //        }
        //    }

        //    if (isNextSequence)
        //    {
        //        if (maxSequence == 0 && Directory.GetFiles(currentFolder, Settings.LogName + ".*").Count() <= 1)
        //            return Directory.GetFiles(currentFolder, Settings.LogName + ".*").Count();
        //        else
        //            return maxSequence + 1;
        //    }
        //    else
        //        return maxSequence;
        //}

        private int GetLogSequence(bool getNextSequence)
        {
            string folder = LogPathManager.GetCategoryDirectoryName(Settings);

            if (!string.IsNullOrWhiteSpace(folder))
                Directory.CreateDirectory(folder);

            string searchPattern = $"{Settings.LogName}_*{LogPathManager.GetLogExtension(Settings.FileFormat)}";
            string prefix = Settings.LogName + "_";

            int maxSequence = 0;

            foreach (string filePath in Directory.GetFiles(folder, searchPattern))
            {
                string fileName = Path.GetFileNameWithoutExtension(filePath);

                if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string sequenceText = fileName.Substring(prefix.Length);

                if (int.TryParse(sequenceText,NumberStyles.Integer,CultureInfo.InvariantCulture,out int sequence))
                {
                    maxSequence = Math.Max(maxSequence, sequence);
                }
            }

            if (!getNextSequence)
            {
                return maxSequence;
            }

            if (maxSequence > 0)
            {
                return maxSequence + 1;
            }

            string[] baseFiles = Directory.GetFiles(folder,Settings.LogName + ".*");
            return baseFiles.Length <= 1 ? baseFiles.Length : 1;
        }

        private static string SanitizeForMutexName(string path)
        {
            var sb = new StringBuilder(path.Length);
            foreach (var c in path)
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        public override void Dispose()
        {
            try
            {
                base.Dispose();
            }
            finally
            {
                CrossProcessMutex.Dispose();
            }
        }

        protected override bool IsSettingsChanged(LogCategory newSettings)
        {
            return Settings.BufferSizeInBytes != newSettings.BufferSizeInBytes
                || Settings.FlushMode != newSettings.FlushMode
                || Settings.EnableFileSizeRotation != newSettings.EnableFileSizeRotation
                || Settings.MaxFileSizeBytes != newSettings.MaxFileSizeBytes
                || Settings.FileFormat != newSettings.FileFormat
                || Settings.Template != newSettings.Template;
        }
    }
}