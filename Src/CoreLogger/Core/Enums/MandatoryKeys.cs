namespace CoreLogger.Core
{
    /// <summary>
    /// Specifies the mandatory logging categories that are required by the application.
    /// </summary>
    public enum MandatoryKeys
    {
        /// <summary>
        /// Application-level logging category.
        /// </summary>
        Application,

        /// <summary>
        /// Debugging and diagnostic logging category.
        /// </summary>
        Debug,

        /// <summary>
        /// Audit logging category used for audit trail information.
        /// </summary>
        Audit,

        /// <summary>
        /// Security-related logging category.
        /// </summary>
        Security,

        /// <summary>
        /// Communication-related logging category.
        /// </summary>
        Communication
    }
}
