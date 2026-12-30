using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Provides the current system date and time through the IDateTimeProvider interface, 
    /// allowing application code to access the current time through an abstraction.
    /// </summary>
    public class SystemDateTimeProvider : IDateTimeProvider
    {
        public DateTime Now
        {
            get { return DateTime.Now; }
        }
    }
}
