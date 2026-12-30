using System;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for managing correlation information associated
    /// with the current logging operation or execution context.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="Infrastructure.AsyncLocalCorrelationContext"/>.
    /// </remarks>
    public interface ICorrelationContext
    {
        string CurrentId { get; }
        IDisposable Begin(string operationName);
    }
}
