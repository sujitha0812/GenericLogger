using CoreLogger.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoreLogger.Manager
{
    /// <summary>
    /// RollingPeriodHandler monitors a configured RollingPeriod and automatically detects when the current period rolls over.
    /// </summary>
    public sealed class RollingPeriodHandler : IDisposable
    {
        private readonly RollingPeriod RollingPeriod;

        private Timer rollingCheckTimer;
        private DateTime currentPeriodStart;
        private bool IsInitialized;
        private bool IsDisposed;

        public RollingPeriodHandler(RollingPeriod rollingPeriod)
        {
            RollingPeriod = rollingPeriod;
        }

        /// <summary>
        /// Raised when the current rolling period changes.
        /// </summary>
        public event EventHandler PeriodRolled;

        /// <summary>
        /// Gets the current rolling period start time.
        /// </summary>
        public DateTime CurrentPeriodStart
        {
            get
            {
                return currentPeriodStart;
            }
        }

        public void Initialize()
        {
            if (IsInitialized)
                return;

            currentPeriodStart = GetPeriodStart(LogManager.DateTimeProvider.Now);
            IsInitialized = true;

            ScheduleNextCheck();
        }

        private void ScheduleNextCheck()
        {
            if (IsDisposed) return;

            DateTime now = LogManager.DateTimeProvider.Now;
            DateTime nextPeriodStart = GetNextPeriodStart(now);

            TimeSpan dueTime = nextPeriodStart.AddSeconds(1) - now;

            if (dueTime < TimeSpan.Zero)
                dueTime = TimeSpan.Zero;

            rollingCheckTimer?.Dispose();
            rollingCheckTimer = new Timer(OnTimerElapsed, null, dueTime, Timeout.InfiniteTimeSpan);
        }

        private void OnTimerElapsed(object state)
        {
            if (IsDisposed || !IsInitialized)
                return;

            DateTime currentPeriodStart = GetPeriodStart(LogManager.DateTimeProvider.Now);

            if (currentPeriodStart != this.currentPeriodStart)
            {
                this.currentPeriodStart = currentPeriodStart;
            }

            ScheduleNextCheck();
            PeriodRolled?.Invoke(this, EventArgs.Empty);
        }

        private DateTime GetPeriodStart(DateTime now)
        {
            if (RollingPeriod == RollingPeriod.Weekly)
            {
                int daysFromMonday = ((int)now.DayOfWeek + 6) % 7;

                return now.Date.AddDays(-daysFromMonday);
            }

            return now.Date;
        }

        private DateTime GetNextPeriodStart(DateTime now)
        {
            DateTime currentStart = GetPeriodStart(now);
            return RollingPeriod == RollingPeriod.Weekly ? currentStart.AddDays(7) : currentStart.AddDays(1);
        }

        public void Dispose()
        {
            if (IsDisposed) return;

            IsDisposed = true;

            rollingCheckTimer?.Dispose();
            rollingCheckTimer = null;
        }
    }
}
