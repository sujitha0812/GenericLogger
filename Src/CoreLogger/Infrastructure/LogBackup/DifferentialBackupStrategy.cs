using CoreLogger.Constants;
using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Implements the differential backup strategy, backing up files changed since the last full backup.
    /// </summary>
    public sealed class DifferentialBackupStrategy : BackupStrategyBase
    {
        protected override async Task<BackupResult> ExecuteCore(BackupJobSettings settings,CancellationToken cancellationToken)
        {
            int fileCount = 0;
            string archivePath = null;

            try
            {
                Directory.CreateDirectory(settings.Destination);

                var lastFullBackup =settings.LastFullBackup ?? LogManager.DateTimeProvider.Now.AddDays(-1);

                var changedFiles = Directory.EnumerateFiles(settings.SourceRoot, "*", SearchOption.AllDirectories)
                    .Where(f => File.GetLastWriteTime(f) >= lastFullBackup)
                    .ToList();

                cancellationToken.ThrowIfCancellationRequested();
                archivePath = Path.Combine(settings.Destination, LoggerConstants.DiffBackupFileName);

                using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
                {
                    foreach (var file in changedFiles)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var entryName = file.Substring(settings.SourceRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);

                        using (var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, true))
                        using (var destination = entry.Open())
                        {
                            await source.CopyToAsync(destination, CopyBufferSize, cancellationToken);
                        }

                        fileCount++;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                return new BackupResult
                {
                    Success = true,
                    ArchivePath = archivePath,
                    Checksum = ComputeChecksum(archivePath),
                    FileCount = fileCount,
                    Message = $"Differential backup completed ({changedFiles.Count} file(s) since {lastFullBackup:O})."
                };
            }
            catch (OperationCanceledException)
            {
                DeletePartialArchive(archivePath);

                return new BackupResult
                {
                    Success = false,
                    ArchivePath = archivePath,
                    Message = "Differential backup cancelled.",
                    FileCount = fileCount
                };
            }
            catch (Exception ex)
            {
                DeletePartialArchive(archivePath);

                return new BackupResult
                {
                    Success = false,
                    ArchivePath = archivePath,
                    Message = ex.Message,
                    FileCount = fileCount
                };
            }
        }
    }
}
