using CoreLogger.Constants;
using CoreLogger.Core;
using CoreLogger.Manager;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;

namespace CoreLogger.Infrastructure
{
    public sealed class XmlConfigLoader : IConfigLoader
    {
        public string LastFilePath { get; private set; }

        public LogSettingsConfig Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                InternalDiagnostics.Report(nameof(XmlConfigLoader), "Configuration path cannot be null or empty.");
                return BuildAndSaveDefault(path);
            }

            if (!File.Exists(path))
            {
                return BuildAndSaveDefault(path);
            }
            try
            {
                var serializer = new XmlSerializer(typeof(LogSettingsConfig));

                using (var stream = File.OpenRead(path))
                {
                    var config = serializer.Deserialize(stream) as LogSettingsConfig;

                    if (config == null)
                    {
                        InternalDiagnostics.Report(nameof(XmlConfigLoader), "LogSettings.xml could not be deserialized.");
                        return BuildAndSaveDefault(path);
                    }

                    Normalize(config);
                    if (SelfHeal(config)) Save(config, path); // Is Mandatory Settings changed

                    LastFilePath = path;
                    return config;
                }
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(nameof(XmlConfigLoader), ex.ToString());
                return BuildAndSaveDefault(path);
            }
        }

        public void Save(LogSettingsConfig config, string path)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            try
            {
                string directory = Path.GetDirectoryName(path);

                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                var serializer = new XmlSerializer(typeof(LogSettingsConfig));
                var namespaces = new XmlSerializerNamespaces();

                namespaces.Add(string.Empty, string.Empty);

                using (var writer = new StreamWriter(path))
                {
                    serializer.Serialize(writer,config,namespaces);
                }
            }
            catch (Exception ex)
            {
                InternalDiagnostics.Report(nameof(XmlConfigLoader), ex.ToString());
            }
        }

        public bool SelfHeal(LogSettingsConfig config)
        {
            bool isModified = false;
            var existingKeys = new HashSet<string>(config.LogContainers?.Where(c => !string.IsNullOrWhiteSpace(c.LogName))
                .Select(c => c.LogName) ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            foreach (string mandatoryKey in Enum.GetNames(typeof(MandatoryKeys)))
            {
                if (existingKeys.Contains(mandatoryKey)) continue;

                config.LogContainers.Add(BuildMandatoryDefault(mandatoryKey));
                isModified = true;
            }

            return isModified;
        }

        private void Normalize(LogSettingsConfig config)
        {
            config.Application = string.IsNullOrWhiteSpace(config.Application) ? LoggerConstants.Unknown : config.Application;

            if (config.LogContainers == null) config.LogContainers = new List<LogCategory>();
            if (config.BackupJob == null) config.BackupJob = new BackupJobSettings();

            foreach (var category in config.LogContainers)
            {
                if (category == null)
                    continue; 

                if (category.BufferSizeInBytes <= 4096)
                    category.BufferSizeInBytes = 4096;
            }
        }

        private LogSettingsConfig BuildAndSaveDefault(string path)
        {
            var config = new LogSettingsConfig
            {
                Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? LoggerConstants.Unknown,
                Application = LoggerConstants.Unknown,
                DefaultLogPath = LogPathManager.DefaultLogPath,
                BackupJob = new BackupJobSettings
                {
                    BackupType = BackupType.Incremental,
                    SourceRoot = LogPathManager.DefaultLogPath,
                }
            };

            foreach (string key in Enum.GetNames(typeof(MandatoryKeys)))
            {
                config.LogContainers.Add(BuildMandatoryDefault(key));
            }

            if (!string.IsNullOrWhiteSpace(path))
                Save(config, path);

            LastFilePath = path;
            return config;
        }

        private static LogCategory BuildMandatoryDefault(string key)
        {
            var attrs = new LogCategory
            {
                LogName = key,
                Enabled = true,
                FileFormat = FileFormat.PlainText,
                MinLevel = LogLevel.Info,
                FlushMode = FlushMode.Immediate,
                WorkerMode = WorkerMode.Common
            };

            return attrs;
        }
    }
}
