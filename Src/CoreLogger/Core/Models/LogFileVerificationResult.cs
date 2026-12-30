using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Core
{
    /// <summary>
    /// Represents the verification report for a log file, including record counts,
    /// hash-chain information, file details, and the overall verification status.
    /// </summary>
    public class LogVerificationReport
    {
        /// <summary>
        /// Gets or sets the name of the log file that was verified.
        /// </summary>
        public string FileName { get; set; }

        /// <summary>
        /// Gets or sets the size of the log file.
        /// </summary>
        public string Size { get; set; }

        /// <summary>
        /// Gets or sets the total number of records found in the log file.
        /// </summary>
        public int TotalRecords { get; set; }

        /// <summary>
        /// Gets or sets the number of records that passed verification.
        /// </summary>
        public int VerifiedRecords { get; set; }

        /// <summary>
        /// Gets or sets the hash value at the beginning of the verified hash chain.
        /// </summary>
        public string HashStart { get; set; }

        /// <summary>
        /// Gets or sets the hash value at the end of the verified hash chain.
        /// </summary>
        public string HashEnd { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the log file passed verification.
        /// </summary>
        public bool Status { get; set; }

        /// <summary>
        /// Gets or sets additional details about the verification result,
        /// including validation errors or other relevant information.
        /// </summary>
        public string Details { get; set; }
    }
}
