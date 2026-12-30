using CoreLogger.Core.Models;
using CoreLogger.Infrastructure;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace CoreLogger.Manager
{
    public class LogMetadataManager
    {
        private readonly string metadataFilename = "LogMetadata.ini";
        private readonly string metadataFilePath;

        private LogMetadata Metadata;

        public LogMetadataManager()
        {
            metadataFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, metadataFilename);
            Metadata = Load();
            Save();
        }

        private LogMetadata Load()
        {
            try
            {
                if (!File.Exists(metadataFilePath)) return new LogMetadata();
                string json = AESEncryption.DecryptFromFile(metadataFilePath);
                return JsonConvert.DeserializeObject<LogMetadata>(json)?? new LogMetadata();

            }
            catch
            {
                return new LogMetadata();
            }
        }

        public void Save()
        {
            string json = JsonConvert.SerializeObject(Metadata);
            AESEncryption.EncryptToFile(json, metadataFilePath);
        }

        public string GetCategoryLastHashKey(string category)
        {
            return Metadata.CategoryLastHashKey.TryGetValue(category, out var hashKey) ? hashKey : null;
        }

        public void UpdateCategoryLastHashKey(string category, string hashKey)
        {
            Metadata.CategoryLastHashKey[category] = hashKey;
            Save();
        }

        public void UpdateLastBackup(DateTime backupTime)
        {
            Metadata.LastBackupDateTime = backupTime;
            Save();
        }

        public void UpdateLastFullBackup(DateTime backupTime)
        {
            Metadata.LastFullBackupDateTime = backupTime;
            Save();
        }

        public void AddBackupHistory(BackupHistoryItem backupHistory)
        {
            Metadata.BackupHistoryData.Add(backupHistory);
            Save();
        }

        internal List<BackupHistoryItem> GetBackupHistory()
        {
            return Metadata.BackupHistoryData;
        }

        internal DateTime? GetLastBackup()
        {
            return Metadata.LastBackupDateTime;
        }

        internal DateTime? GetLastFullBackup()
        {
            return Metadata.LastFullBackupDateTime;
        }
    }
}
