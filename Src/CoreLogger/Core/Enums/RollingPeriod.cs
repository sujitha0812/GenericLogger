namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the time period used to roll log targets.
    /// </summary>
    public enum RollingPeriod
    {
        /// <summary>
        /// Rolls the log target once per day.
        /// </summary>
        Daily,

        /// <summary>
        /// Rolls the log target once per week.
        /// </summary>
        Weekly
    }
}
