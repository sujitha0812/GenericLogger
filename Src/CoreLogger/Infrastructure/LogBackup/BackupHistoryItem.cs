using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Represents the details and status of a log backup operation.
    /// </summary>
    public class BackupHistoryItem
    {
        public DateTime BackupTime { get; set; }
        public int FileCount { get; set; }
        public long Size { get; set; }
        public string FormattedSize
        {
            get
            {
                return LogManager.FormatFileSize(Size);
            }
        }
        public ProcessStatus Status { get; set; }
        public string Location { get; set; }
    }
}
