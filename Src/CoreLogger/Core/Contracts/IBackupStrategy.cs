using CoreLogger.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for creating and validating backups of log files.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="IncrementalBackupStrategy"/>,  <see cref="DifferentialBackupStrategy"/> and
    /// <see cref="FullBackupStrategy"/> through <see cref="BackupStrategyBase"/>.
    /// </remarks>
    public interface IBackupStrategy
    {
        Task<BackupResult> BackupAsync(BackupJobSettings settings, CancellationToken cancellationToken);
    }
}
