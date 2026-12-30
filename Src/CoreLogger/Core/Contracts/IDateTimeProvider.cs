using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for providing the current date and time used by the logging system.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="Infrastructure.SystemDateTimeProvider"/> and <see cref="Infrastructure.MockDateTimeProvider"/>.
    /// </remarks>
    public interface IDateTimeProvider
    {
        DateTime Now { get; }
    }
}
