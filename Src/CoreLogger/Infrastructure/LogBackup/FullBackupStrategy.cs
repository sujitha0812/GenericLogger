using CoreLogger.Constants;
using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Implements the full backup strategy, backing up all files included in the configured backup source.
    /// </summary>
    public sealed class FullBackupStrategy : BackupStrategyBase
    {
        protected override async Task<BackupResult> ExecuteCore(BackupJobSettings settings, CancellationToken cancellationToken)
        {
            int fileCount = 0;
            string archivePath = null;
            try
            {
                Directory.CreateDirectory(settings.Destination);

                archivePath = Path.Combine(settings.Destination, LoggerConstants.FullBackupFileName);

                using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
                {
                    var files = Directory.GetFiles(settings.SourceRoot, "*", SearchOption.AllDirectories);

                    foreach (var file in files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var relativePath = file.Substring(settings.SourceRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        var entry = archive.CreateEntry(relativePath, CompressionLevel.Optimal);

                        using (var source = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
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
                    Message = "Full backup completed.",
                    FileCount = fileCount
                };
            }
            catch (OperationCanceledException)
            {
                DeletePartialArchive(archivePath);
                return new BackupResult
                {
                    Success = false,
                    Message = "Full backup cancelled.",
                    FileCount = fileCount,
                };
            }
            catch (Exception ex)
            {
                DeletePartialArchive(archivePath);
                return new BackupResult
                {
                    Success = false,
                    Message = ex.Message,
                    FileCount = fileCount,
                };
            }
        }
    }
}
