using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Represents a work item containing an action to execute and a signal
    /// used to coordinate completion or synchronization with the worker.
    /// </summary>
    internal sealed class WorkItem
    {
        /// <summary>
        /// Gets or sets the action to be executed by the worker.
        /// </summary>
        public Action LogAction;

        /// <summary>
        /// Gets or sets the signal used to synchronize the work item with
        /// the thread or caller waiting for its completion.
        /// </summary>
        public ManualResetEventSlim Signal;
    }
}
