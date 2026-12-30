using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the outcome status of a process.
    /// </summary>
    public enum ProcessStatus
    {
        /// <summary>
        /// Indicates that the process completed successfully.
        /// </summary>
        Success,

        /// <summary>
        /// Indicates that the process failed.
        /// </summary>
        Fail,

        /// <summary>
        /// Indicates that the process was cancelled before completion.
        /// </summary>
        Cancelled
    }
}
