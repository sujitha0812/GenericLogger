using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CoreLogger.Infrastructure;

namespace CoreLogger.Core
{
    /// <summary>
    /// Provides the common workflow and shared functionality for backup strategies,
    /// including backup execution, checksum verification, and cleanup of partial archives.
    /// </summary>
    public abstract class BackupStrategyBase : IBackupStrategy
    {
        /// <summary>
        /// Specifies the buffer size used when copying backup data.
        /// </summary>
        protected const int CopyBufferSize = 1024 * 1024; // 1 MB

        /// <summary>
        /// Executes the backup operation and verifies the resulting archive checksum.
        /// </summary>
        /// <param name="settings">The settings that define the backup operation.</param>
        /// <param name="cancellationToken">The token used to cancel the backup operation. </param>
        /// <returns>
        /// A <see cref="BackupResult"/> containing the outcome and details of the backup.
        /// </returns>
        public async Task<BackupResult> BackupAsync(BackupJobSettings settings, CancellationToken cancellationToken)
        {
            var result = await ExecuteCore(settings, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            if (result.Success && !string.IsNullOrWhiteSpace(result.ArchivePath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var checksumValid = VerifyChecksum(result.ArchivePath, result.Checksum);
                cancellationToken.ThrowIfCancellationRequested();

                if (!checksumValid)
                {
                    return new BackupResult
                    {
                        Success = false,
                        ArchivePath = result.ArchivePath,
                        Checksum = result.Checksum,
                        Message = "Checksum verification failed after backup."
                    };
                }
            }

            return result;
        }

        /// <summary>
        /// Performs the strategy-specific backup operation.
        /// </summary>
        /// <param name="settings">The settings that define the backup operation.</param>
        /// <param name="cancellationToken">
        /// The token used to cancel the backup operation.
        /// </param>
        /// <returns>The result of the backup operation.</returns>
        protected abstract Task<BackupResult> ExecuteCore(BackupJobSettings settings, CancellationToken cancellationToken);

        /// <summary>
        /// Verifies the checksum of the specified backup archive.
        /// </summary>
        /// <param name="archivePath">The path of the backup archive.</param>
        /// <param name="expectedChecksum">The expected SHA-256 checksum.</param>
        /// <returns>
        /// <see langword="true"/> if the calculated checksum matches the expected checksum;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        protected virtual bool VerifyChecksum(string archivePath, string expectedChecksum)
        {
            if (!File.Exists(archivePath)) return false;
            var recomputed = ComputeChecksum(archivePath);
            return string.Equals(recomputed, expectedChecksum, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Calculates the SHA-256 checksum of the specified file.
        /// </summary>
        /// <param name="filePath">The path of the file.</param>
        /// <returns>The SHA-256 checksum as a hexadecimal string.</returns>
        protected static string ComputeChecksum(string filePath)
        {
            using (var sha256 = SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                var hash = sha256.ComputeHash(stream);
                var sb = new System.Text.StringBuilder(hash.Length * 2);
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>
        /// Deletes a partially created backup archive, if it exists.
        /// </summary>
        /// <param name="archivePath">The path of the partial archive.</param>
        protected static void DeletePartialArchive(string archivePath)
        {
            if (string.IsNullOrWhiteSpace(archivePath))
                return;

            try
            {
                if (File.Exists(archivePath))
                    File.Delete(archivePath);
            }
            catch(Exception ex)
            {
                InternalDiagnostics.Report(nameof(BackupStrategyBase), ex.ToString());
            }
        }

    }
}
