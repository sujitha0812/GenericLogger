using System.Collections.Generic;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for calculating and verifying hash chains
    /// used to maintain the integrity of audit log entries.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="Infrastructure.Sha256ChainService"/>.
    /// </remarks>
    public interface IChainService
    {
        string Assign(AuditLogEntry entry);
        LogVerificationReport VerifyChain(List<AuditLogEntry> entries);
        void ResetChain();
    }
}
