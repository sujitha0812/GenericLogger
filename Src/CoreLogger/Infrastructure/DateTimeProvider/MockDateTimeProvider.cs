using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Infrastructure
{
    /// <summary>
    /// Provides a mockable and automatically advancing date/time implementation for use 
    /// in testing scenarios where control over the current time is required.
    /// </summary>
    public class MockDateTimeProvider : IDateTimeProvider
    {
        public DateTime Now { get; private set; }

        private Timer timer;

        public void Start(DateTime dateTime)
        {
            Now = dateTime;

            timer = new Timer(OnTimerElapsed, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        }

        private void OnTimerElapsed(object state)
        {
            Now = Now.AddSeconds(1);
        }

        public void Dispose()
        {
            timer?.Dispose();
            timer = null;
        }
    }
}
