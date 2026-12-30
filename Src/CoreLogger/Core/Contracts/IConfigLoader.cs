using CoreLogger.Infrastructure;
using System.Collections.Generic;

namespace CoreLogger.Core
{
    /// <summary>
    /// Defines the contract for loading logging configuration from a configuration source.
    /// </summary>
    /// <remarks>
    /// Implemented by <see cref="XmlConfigLoader"/>.
    /// </remarks>
    public interface IConfigLoader
    {
        LogSettingsConfig Load(string path);
        void Save(LogSettingsConfig config, string path);
        bool SelfHeal(LogSettingsConfig config);
    }
}
